using System;
using UnityEngine;

namespace rooms
{
    /// <summary>
    /// One artwork in a room. The marker pose is relative to the room's RoomFrame (from the authoring capture).
    /// </summary>
    [Serializable]
    public class ArtworkStation
    {
        public string artworkId;

        [Tooltip("QR payload captured for this marker (from the authoring capture). Re-imports match on it.")]
        public string qrPayload;

        [Tooltip("Marker position relative to the room frame (from the authoring capture).")]
        public Vector3 markerPositionInRoom;

        [Tooltip("Marker rotation (euler) relative to the room frame (from the authoring capture).")]
        public Vector3 markerEulerInRoom;

        public Pose MarkerPoseInRoom => new(markerPositionInRoom, Quaternion.Euler(markerEulerInRoom));
    }
}
