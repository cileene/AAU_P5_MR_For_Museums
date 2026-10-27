using System.Collections;
using rooms;
using UnityEngine;

namespace alignment
{
    /// <summary>
    /// Computes the room's world pose from a live marker: room = marker * inverse(markerPoseInRoom), yaw only.
    /// Follows the marker for a short while so the first, noisier QR poses get refined, then reports the station as aligned.
    /// </summary>
    public class StationAligner : MonoBehaviour
    {
        [Tooltip("Seconds to keep following the marker before the station counts as aligned.")]
        [SerializeField] float settleSeconds = 1.5f;

        [Tooltip("Extra offset applied in the room frame (metres).")]
        [SerializeField] Vector3 positionOffset;

        [Tooltip("Extra rotation around world up (degrees).")]
        [SerializeField] float yawOffset;

        Coroutine following;

        void OnEnable() => core.EventSystem.StationRequested += OnStationRequested;

        void OnDisable()
        {
            core.EventSystem.StationRequested -= OnStationRequested;
            following = null;
        }

        void OnStationRequested(string roomId, ArtworkStation station, Transform marker)
        {
            if (following != null) StopCoroutine(following);
            following = StartCoroutine(Follow(roomId, station, marker));
        }

        IEnumerator Follow(string roomId, ArtworkStation station, Transform marker)
        {
            var markerInRoom = station.MarkerPoseInRoom;
            var endTime = Time.time + settleSeconds;

            while (true)
            {
                if (!marker)
                {
                    Debug.LogWarning($"[Alignment] Marker for '{roomId}/{station.artworkId}' lost before settling");
                    following = null;
                    yield break;
                }

                core.EventSystem.RaiseRoomAligned(roomId, ComputeRoomPose(new Pose(marker.position, marker.rotation), markerInRoom));
                if (Time.time >= endTime) break;
                yield return null;
            }

            following = null;
            Debug.Log($"[Alignment] Station '{roomId}/{station.artworkId}' aligned");
            core.EventSystem.RaiseStationAligned(roomId, station.artworkId);
        }

        Pose ComputeRoomPose(Pose markerWorld, Pose markerInRoom)
        {
            // Flatten first, then solve position so the marker itself lands exactly; tilt noise doesn't swing distant content.
            var rotation = RoomFrame.YawOnly(RoomFrame.FromMarker(markerWorld, markerInRoom).rotation);
            rotation *= Quaternion.Euler(0f, yawOffset, 0f);
            var position = markerWorld.position - rotation * markerInRoom.position + rotation * positionOffset;
            return new Pose(position, rotation);
        }
    }
}
