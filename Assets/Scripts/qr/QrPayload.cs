using System.Collections.Generic;

namespace qr
{
    /// <summary>
    /// Parsed QR payload: "&lt;namespace&gt;/&lt;room&gt;" or "&lt;namespace&gt;/&lt;room&gt;/&lt;artwork&gt;".
    /// RoomId is namespaced ("test_r01") and doubles as the room's scene name.
    /// </summary>
    public readonly struct QrPayload
    {
        public readonly string Raw;
        public readonly string Namespace;
        public readonly string RoomId;
        public readonly string ArtworkId; // null for a room code

        public bool IsArtworkCode => ArtworkId != null;

        QrPayload(string raw, string ns, string roomId, string artworkId)
        {
            Raw = raw;
            Namespace = ns;
            RoomId = roomId;
            ArtworkId = artworkId;
        }

        public static bool TryParse(string raw, IReadOnlyCollection<string> allowedNamespaces, out QrPayload payload)
        {
            payload = default;
            if (string.IsNullOrWhiteSpace(raw)) return false;

            var parts = raw.Trim().Split('/');
            if (parts.Length < 2 || parts.Length > 3) return false;
            foreach (var part in parts)
            {
                if (string.IsNullOrWhiteSpace(part)) return false;
            }

            var ns = parts[0];
            if (!Contains(allowedNamespaces, ns)) return false;

            payload = new QrPayload(raw, ns, $"{ns}_{parts[1]}", parts.Length == 3 ? parts[2] : null);
            return true;
        }

        static bool Contains(IReadOnlyCollection<string> list, string value)
        {
            foreach (var item in list)
            {
                if (item == value) return true;
            }
            return false;
        }

        public override string ToString() => Raw;
    }
}
