using System;
using qr;
using rooms;
using UnityEngine;

namespace core
{
    public static class EventSystem
    {
        // ---------------------------------------------------------------- QR

        /// <summary>
        /// A valid QR code came into view. The marker Transform is the live tracked pose and keeps updating while tracked.
        /// </summary>
        public static event Action<QrPayload, Transform> QrCodeScanned;
        public static void RaiseQrCodeScanned(QrPayload payload, Transform marker) => QrCodeScanned?.Invoke(payload, marker);

        /// <summary>
        /// A QR code that isn't in our payload format came into view (e.g. a museum label URL). Raw payload and live marker.
        /// </summary>
        public static event Action<string, Transform> UnknownQrCodeScanned;
        public static void RaiseUnknownQrCodeScanned(string raw, Transform marker) => UnknownQrCodeScanned?.Invoke(raw, marker);

        // ---------------------------------------------------------------- Rooms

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

        // ---------------------------------------------------------------- Alignment

        /// <summary>World pose of a room's frame was (re)computed (roomId, roomPose). Raised every frame while settling.</summary>
        public static event Action<string, Pose> RoomAligned;
        public static void RaiseRoomAligned(string roomId, Pose roomPose) => RoomAligned?.Invoke(roomId, roomPose);

        /// <summary>A station's alignment has settled (roomId, artworkId).</summary>
        public static event Action<string, string> StationAligned;
        public static void RaiseStationAligned(string roomId, string artworkId) => StationAligned?.Invoke(roomId, artworkId);

        /// <summary>
        /// The spatial anchor holding an aligned station started or stopped tracking (roomId, artworkId, tracked).
        /// Also raised with false when that anchor is removed.
        /// </summary>
        public static event Action<string, string, bool> StationAnchorTracking;
        public static void RaiseStationAnchorTracking(string roomId, string artworkId, bool tracked) =>
            StationAnchorTracking?.Invoke(roomId, artworkId, tracked);
    }
}
