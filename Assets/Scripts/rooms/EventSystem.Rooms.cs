using System;
using qr;
using rooms;
using UnityEngine;

namespace core
{
    public static partial class EventSystem
    {
        /// <summary>A scanned code has no matching room or station in the catalog.</summary>
        public static event Action<QrPayload> CodeNotFound;
        public static void RaiseCodeNotFound(QrPayload payload) => CodeNotFound?.Invoke(payload);

        /// <summary>A room scene finished loading (roomId).</summary>
        public static event Action<string> RoomLoaded;
        public static void RaiseRoomLoaded(string roomId) => RoomLoaded?.Invoke(roomId);

        /// <summary>A room scene was unloaded (roomId).</summary>
        public static event Action<string> RoomUnloaded;
        public static void RaiseRoomUnloaded(string roomId) => RoomUnloaded?.Invoke(roomId);

        /// <summary>The room is loaded and a station should be aligned to the live marker (roomId, station, marker).</summary>
        public static event Action<string, ArtworkStation, Transform> StationRequested;
        public static void RaiseStationRequested(string roomId, ArtworkStation station, Transform marker) =>
            StationRequested?.Invoke(roomId, station, marker);
    }
}
