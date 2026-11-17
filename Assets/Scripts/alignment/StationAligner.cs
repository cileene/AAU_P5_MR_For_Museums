using System.Collections;
using Meta.XR.MRUtilityKit;
using rooms;
using UnityEngine;

namespace alignment
{
    /// <summary>
    /// Computes the room's world pose from a live marker: room = marker * inverse(markerPoseInRoom), yaw only.
    /// Only samples taken from a good view (close, roughly head-on) count, and they are averaged robustly
    /// (median, then mean of the samples near it), so a code glimpsed in the background or a frame where a small code
    /// jumps to a wrong pose can't pull the content. The first alignment of a room follows the running average live;
    /// a re-scan of an already aligned room collects silently and applies the result once, if it got enough samples.
    /// While the station's spatial anchor is tracking, re-scans of that same station are ignored entirely.
    /// </summary>
    public class StationAligner : MonoBehaviour
    {
        [Header("Re-scans")]
        [Tooltip("Ignore re-scans of the aligned station while its spatial anchor is tracking (the first scan counts). " +
                 "Scanning another station, or losing the anchor, still re-aligns.")]
        [SerializeField] bool lockWhileAnchored = true;

        [Header("Settling")]
        [Tooltip("Minimum seconds to collect samples before the station counts as aligned.")]
        [SerializeField] float settleSeconds = 2f;

        [Tooltip("Minimum number of good-view samples (frames) needed to align.")]
        [SerializeField] int minSamples = 30;

        [Tooltip("Give up on a scan that hasn't collected enough good samples after this many seconds.")]
        [SerializeField] float maxWaitSeconds = 8f;

        [Header("Good view")]
        [Tooltip("Ignore samples when the code is farther than this from the head (metres).")]
        [SerializeField] float maxDistance = 0.9f;

        [Tooltip("Ignore samples when the code is seen more than this far off head-on (degrees).")]
        [SerializeField] float maxViewAngle = 35f;

        [Tooltip("Axis of the marker transform that points out of the code (either sign works).")]
        [SerializeField] Vector3 markerNormalAxis = Vector3.forward;

        [Tooltip("Head the view is judged from. Leave empty to use the main camera.")]
        [SerializeField] Transform head;

        [Header("Outliers")]
        [Tooltip("Samples farther than this from the median marker position are dropped (metres).")]
        [SerializeField] float inlierDistance = 0.05f;

        [Tooltip("Samples whose yaw differs more than this from the median are dropped (degrees).")]
        [SerializeField] float inlierAngle = 4f;

        [Header("Offsets")]
        [Tooltip("Extra offset applied in the room frame (metres).")]
        [SerializeField] Vector3 positionOffset;

        [Tooltip("Extra rotation around world up (degrees).")]
        [SerializeField] float yawOffset;

        Coroutine following;
        string alignedRoomId; // room that already has a settled pose
        Pose alignedRoomPose; // latest pose of that room (also follows the anchor)
        string alignedArtworkId; // station that pose came from
        bool anchorTracking;     // its spatial anchor is currently tracking

        void OnEnable()
        {
            core.EventSystem.StationRequested += OnStationRequested;
            core.EventSystem.RoomAligned += OnRoomAligned;
            core.EventSystem.RoomUnloaded += OnRoomUnloaded;
            core.EventSystem.StationAnchorTracking += OnStationAnchorTracking;
        }

        void OnDisable()
        {
            core.EventSystem.StationRequested -= OnStationRequested;
            core.EventSystem.RoomAligned -= OnRoomAligned;
            core.EventSystem.RoomUnloaded -= OnRoomUnloaded;
            core.EventSystem.StationAnchorTracking -= OnStationAnchorTracking;
            following = null;
        }

        void OnRoomAligned(string roomId, Pose roomPose)
        {
            if (roomId == alignedRoomId) alignedRoomPose = roomPose;
        }

        void OnRoomUnloaded(string roomId)
        {
            if (roomId != alignedRoomId) return;
            alignedRoomId = alignedArtworkId = null;
            anchorTracking = false;
        }

        void OnStationAnchorTracking(string roomId, string artworkId, bool tracked)
        {
            if (roomId == alignedRoomId && artworkId == alignedArtworkId) anchorTracking = tracked;
        }

        void OnStationRequested(string roomId, ArtworkStation station, Transform marker)
        {
            if (lockWhileAnchored && anchorTracking && roomId == alignedRoomId && station.artworkId == alignedArtworkId)
            {
                Debug.Log($"[Alignment] Re-scan of '{roomId}/{station.artworkId}' ignored: anchor is holding it");
                return;
            }

            if (following != null) StopCoroutine(following);
            following = StartCoroutine(Follow(roomId, station, marker));
        }

        IEnumerator Follow(string roomId, ArtworkStation station, Transform marker)
        {
            var label = $"{roomId}/{station.artworkId}";
            var markerInRoom = station.MarkerPoseInRoom;
            var trackable = marker ? marker.GetComponent<MRUKTrackable>() : null;
            var live = roomId != alignedRoomId; // first alignment of this room: show progress
            var startTime = Time.time;

            var samples = new MarkerSampleSet();
            int inliers = 0, seen = 0;
            var roomPose = default(Pose);

            while (inliers < minSamples || Time.time - startTime < settleSeconds)
            {
                if (!marker)
                {
                    Debug.LogWarning($"[Alignment] Marker for '{label}' lost before settling ({inliers} inliers)");
                    following = null;
                    yield break;
                }
                if (Time.time - startTime > maxWaitSeconds)
                {
                    Debug.Log($"[Alignment] '{label}' ignored: only {inliers}/{minSamples} inliers of {samples.Count} good " +
                              $"and {seen} seen samples in {maxWaitSeconds:0.#}s, head distance {samples.DistanceSummary()}");
                    following = null;
                    yield break;
                }

                if ((trackable == null || trackable.IsTracked) && IsGoodView(marker, out var headDistance))
                {
                    var markerWorld = new Pose(marker.position, marker.rotation);
                    var rotation = RoomFrame.YawOnly(RoomFrame.FromMarker(markerWorld, markerInRoom).rotation);
                    samples.Add(markerWorld.position, rotation.eulerAngles.y, headDistance);

                    inliers = samples.Estimate(inlierDistance, inlierAngle, out var markerPosition, out var roomYaw);
                    roomPose = ComputeRoomPose(markerPosition, roomYaw, markerInRoom);
                    if (live) core.EventSystem.RaiseRoomAligned(roomId, roomPose);
                }
                seen++;
                yield return null;
            }

            var summary = $"{inliers} inliers of {samples.Count} good / {seen} seen samples, head distance {samples.DistanceSummary()}";
            if (live)
            {
                Debug.Log($"[Alignment] Station '{label}' aligned from {summary}");
            }
            else
            {
                var dPos = Vector3.Distance(roomPose.position, alignedRoomPose.position);
                var dYaw = Quaternion.Angle(roomPose.rotation, alignedRoomPose.rotation);
                Debug.Log($"[Alignment] Station '{label}' re-aligned from {summary}: Δpos {dPos:F3} m, Δyaw {dYaw:F2}°");
            }

            following = null;
            core.EventSystem.RaiseRoomAligned(roomId, roomPose);
            if (alignedArtworkId != station.artworkId || alignedRoomId != roomId) anchorTracking = false;
            alignedRoomId = roomId;
            alignedArtworkId = station.artworkId;
            alignedRoomPose = roomPose;
            core.EventSystem.RaiseStationAligned(roomId, station.artworkId);
        }

        bool IsGoodView(Transform marker, out float distance)
        {
            distance = 0f;
            if (head == null && Camera.main != null) head = Camera.main.transform;
            if (head == null) return true;

            var toHead = head.position - marker.position;
            distance = toHead.magnitude;
            if (distance > maxDistance || distance < 1e-4f) return false;

            var normal = marker.TransformDirection(markerNormalAxis).normalized;
            var cos = Mathf.Abs(Vector3.Dot(normal, toHead / distance));
            return cos >= Mathf.Cos(maxViewAngle * Mathf.Deg2Rad);
        }

        Pose ComputeRoomPose(Vector3 markerPosition, float roomYaw, Pose markerInRoom)
        {
            // Yaw-only room rotation; then solve position so the (robust mean) marker position lands exactly.
            var rotation = Quaternion.Euler(0f, roomYaw + yawOffset, 0f);
            var position = markerPosition - rotation * markerInRoom.position + rotation * positionOffset;
            return new Pose(position, rotation);
        }
    }
}
