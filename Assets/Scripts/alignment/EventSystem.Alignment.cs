using System;
using UnityEngine;

namespace core
{
    public static partial class EventSystem
    {
        /// <summary>World pose of a room's frame was (re)computed (roomId, roomPose). Raised every frame while settling.</summary>
        public static event Action<string, Pose> RoomAligned;
        public static void RaiseRoomAligned(string roomId, Pose roomPose) => RoomAligned?.Invoke(roomId, roomPose);

        /// <summary>A station's alignment has settled (roomId, artworkId).</summary>
        public static event Action<string, string> StationAligned;
        public static void RaiseStationAligned(string roomId, string artworkId) => StationAligned?.Invoke(roomId, artworkId);
    }
}
