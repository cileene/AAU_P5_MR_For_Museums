using rooms;
using UnityEngine;

namespace alignment
{
    /// <summary>
    /// After a station is aligned, drops a local (session-only) spatial anchor at its QR label and keeps the room
    /// hanging off it: corrects drift right at the artwork and recovers after tracking loss without a rescan.
    /// A re-scan replaces the anchor only once it has aligned (a rejected glimpse leaves it alone);
    /// unloading the room removes it. Nothing is saved or shared.
    /// Raises StationAnchorTracking whenever the anchor starts or stops tracking, so the aligner can ignore re-scans.
    /// </summary>
    public class StationAnchorer : MonoBehaviour
    {
        [Tooltip("Give up on an anchor that hasn't localized after this many seconds; content stays where the aligner put it.")]
        [SerializeField] float localizeTimeoutSeconds = 5f;

        [Tooltip("Only re-raise the room pose when it moved more than this (metres).")]
        [SerializeField] float minPositionDelta = 0.002f;

        [Tooltip("Only re-raise the room pose when it turned more than this (degrees).")]
        [SerializeField] float minAngleDelta = 0.2f;

        [SerializeField] bool logAnchors = true;

        string roomId;           // room the current anchor belongs to
        string artworkId;        // station the current anchor belongs to
        Pose markerInRoom;       // its station's marker pose
        string pendingRoomId;    // requested station, adopted once it has aligned
        Pose pendingMarkerInRoom;
        string lastRoomPoseId;   // room that lastRoomPose belongs to
        Pose lastRoomPose;

        OVRSpatialAnchor anchor;
        float anchorCreatedAt;
        bool localized;
        bool wasTracked;
        bool everTracked;
        bool raising; // set while we raise RoomAligned ourselves, so we don't cache our own pose

        void OnEnable()
        {
            core.EventSystem.StationRequested += OnStationRequested;
            core.EventSystem.RoomAligned += OnRoomAligned;
            core.EventSystem.StationAligned += OnStationAligned;
            core.EventSystem.RoomUnloaded += OnRoomUnloaded;
        }

        void OnDisable()
        {
            core.EventSystem.StationRequested -= OnStationRequested;
            core.EventSystem.RoomAligned -= OnRoomAligned;
            core.EventSystem.StationAligned -= OnStationAligned;
            core.EventSystem.RoomUnloaded -= OnRoomUnloaded;
            DestroyAnchor();
        }

        void OnStationRequested(string requestedRoomId, ArtworkStation station, Transform marker)
        {
            // Keep the current anchor until the aligner reports this station as aligned; it may reject the scan.
            pendingRoomId = requestedRoomId;
            pendingMarkerInRoom = station.MarkerPoseInRoom;
        }

        void OnRoomAligned(string alignedRoomId, Pose roomPose)
        {
            if (raising) return;
            lastRoomPose = roomPose;
            lastRoomPoseId = alignedRoomId;
        }

        void OnStationAligned(string alignedRoomId, string alignedArtworkId)
        {
            if (alignedRoomId != pendingRoomId || lastRoomPoseId != alignedRoomId) return;

            DestroyAnchor();
            roomId = pendingRoomId;
            artworkId = alignedArtworkId;
            markerInRoom = pendingMarkerInRoom;
            var markerWorld = RoomFrame.ToWorld(lastRoomPose, markerInRoom);
            var go = new GameObject($"StationAnchor {roomId}/{artworkId}");
            go.transform.SetPositionAndRotation(markerWorld.position, markerWorld.rotation);
            anchor = go.AddComponent<OVRSpatialAnchor>();
            anchorCreatedAt = Time.time;
            localized = false;
            wasTracked = false;
            everTracked = false;

            if (logAnchors) Debug.Log($"[Anchor] Placed at label {roomId}/{artworkId} {markerWorld.position:F3}");
        }

        void OnRoomUnloaded(string unloadedRoomId)
        {
            if (unloadedRoomId == pendingRoomId) pendingRoomId = null;
            if (unloadedRoomId == lastRoomPoseId) lastRoomPoseId = null;
            if (unloadedRoomId != roomId) return;
            DestroyAnchor();
            roomId = null;
        }

        void Update()
        {
            if (anchor == null) return;

            if (!localized)
            {
                if (anchor.Localized)
                {
                    localized = true;
                    if (logAnchors) Debug.Log("[Anchor] Localized");
                }
                else if (Time.time - anchorCreatedAt > localizeTimeoutSeconds)
                {
                    Debug.LogWarning($"[Anchor] Failed to create/localize within {localizeTimeoutSeconds:0.#}s, keeping the aligned pose");
                    DestroyAnchor();
                    return;
                }
                else return;
            }

            if (anchor.IsTracked != wasTracked)
            {
                wasTracked = anchor.IsTracked;
                if (logAnchors) Debug.Log(!wasTracked ? "[Anchor] Tracking lost" : everTracked ? "[Anchor] Tracking regained" : "[Anchor] Tracking started");
                everTracked |= wasTracked;
                core.EventSystem.RaiseStationAnchorTracking(roomId, artworkId, wasTracked);
            }
            if (!anchor.IsTracked) return;

            var anchorPose = new Pose(anchor.transform.position, anchor.transform.rotation);
            var roomPose = RoomFrame.FromMarker(anchorPose, markerInRoom);
            if (Vector3.Distance(roomPose.position, lastRoomPose.position) < minPositionDelta &&
                Quaternion.Angle(roomPose.rotation, lastRoomPose.rotation) < minAngleDelta) return;

            lastRoomPose = roomPose;
            lastRoomPoseId = roomId;
            raising = true;
            try { core.EventSystem.RaiseRoomAligned(roomId, roomPose); }
            finally { raising = false; }
        }

        void DestroyAnchor()
        {
            if (anchor != null) Destroy(anchor.gameObject);
            if (wasTracked) core.EventSystem.RaiseStationAnchorTracking(roomId, artworkId, false);
            wasTracked = false;
            anchor = null;
            localized = false;
        }
    }
}
