using System.Collections.Generic;
using qr;
using UnityEngine;

namespace rooms
{
    /// <summary>
    /// Maps QR codes that aren't in our payload format (e.g. the museum's own label URLs) to the station
    /// they were captured for, via ArtworkStation.qrPayload, and re-raises them as a normal scan
    /// ("dmd/r01/&lt;artworkId&gt;") so the regular room loading and alignment take over.
    /// </summary>
    public class CapturedCodeResolver : MonoBehaviour
    {
        [SerializeField] RoomCatalog catalog;

        void OnEnable() => core.EventSystem.UnknownQrCodeScanned += OnUnknownQrCodeScanned;
        void OnDisable() => core.EventSystem.UnknownQrCodeScanned -= OnUnknownQrCodeScanned;

        void OnUnknownQrCodeScanned(string raw, Transform marker)
        {
            if (catalog == null || string.IsNullOrWhiteSpace(raw)) return;
            raw = raw.Trim();

            foreach (var room in catalog.rooms)
            {
                if (room == null) continue;
                foreach (var station in room.stations)
                {
                    if (station == null || station.qrPayload != raw) continue;

                    // roomId is "<namespace>_<roomId>", e.g. "dmd_r01" -> "dmd/r01/<artworkId>".
                    var split = room.roomId.IndexOf('_');
                    if (split <= 0)
                    {
                        Debug.LogWarning($"[Rooms] Room id '{room.roomId}' has no namespace; can't resolve '{raw}'");
                        return;
                    }
                    var ns = room.roomId.Substring(0, split);
                    var canonical = $"{ns}/{room.roomId.Substring(split + 1)}/{station.artworkId}";

                    if (QrPayload.TryParse(canonical, new List<string> { ns }, out var payload))
                    {
                        Debug.Log($"[Rooms] Resolved captured code '{raw}' -> '{canonical}'");
                        core.EventSystem.RaiseQrCodeScanned(payload, marker);
                    }
                    return;
                }
            }
        }
    }
}
