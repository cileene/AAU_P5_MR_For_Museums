using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using alignment;
using Meta.XR.MRUtilityKit;
using qr;
using UnityEngine;

namespace authoring
{
    /// <summary>
    /// One-off authoring tool (Authoring scene, on device). When a QR code is scanned and stays tracked for a moment,
    /// writes the room scan JSON and the marker pose relative to the RoomFrame to persistentDataPath.
    /// Artwork codes in our format and unknown codes (e.g. existing museum label URLs) are captured; each code is
    /// timed on its own, so several codes in view at once are all saved.
    /// Pull with: adb pull /sdcard/Android/data/&lt;package&gt;/files/
    /// </summary>
    public class StationCapture : MonoBehaviour
    {
        [Tooltip("Seconds the marker must stay tracked before capturing, so the QR pose has refined.")]
        [SerializeField] float settleSeconds = 2f;

        [SerializeField] bool includeGlobalMesh = true;

        [Tooltip("Room id used for file names of codes that aren't in our payload format.")]
        [SerializeField] string unknownCodeRoomId = "dmd_r01";

        [Tooltip("Optional sound played when a code was detected and the capture countdown starts.")]
        [SerializeField] AudioSource scannedSound;

        [Tooltip("Optional sound played when a capture was saved.")]
        [SerializeField] AudioSource savedSound;

        readonly Dictionary<Transform, Coroutine> capturing = new();

        [Serializable]
        class MarkerCapture
        {
            public string payload;
            public string roomId;
            public string artworkId;
            public Vector3 markerPositionInRoom;
            public Vector3 markerEulerInRoom;
            public string capturedAt;
        }

        void OnEnable()
        {
            core.EventSystem.QrCodeScanned += OnQrCodeScanned;
            core.EventSystem.UnknownQrCodeScanned += OnUnknownQrCodeScanned;
        }

        void OnDisable()
        {
            core.EventSystem.QrCodeScanned -= OnQrCodeScanned;
            core.EventSystem.UnknownQrCodeScanned -= OnUnknownQrCodeScanned;
            capturing.Clear();
        }

        void OnQrCodeScanned(QrPayload payload, Transform marker)
        {
            if (!payload.IsArtworkCode)
            {
                Debug.Log($"[Capture] '{payload}' is a room code, scan an artwork code to capture a station");
                return;
            }
            StartCapture(payload.Raw, payload.RoomId, payload.ArtworkId,
                $"{payload.RoomId}_{payload.ArtworkId}_marker.json", marker);
        }

        void OnUnknownQrCodeScanned(string raw, Transform marker)
        {
            StartCapture(raw, unknownCodeRoomId, "",
                $"{unknownCodeRoomId}_code_{FileSafe(raw)}_marker.json", marker);
        }

        void StartCapture(string raw, string roomId, string artworkId, string markerFile, Transform marker)
        {
            if (capturing.TryGetValue(marker, out var running) && running != null) StopCoroutine(running);
            capturing[marker] = StartCoroutine(Capture(raw, roomId, artworkId, markerFile, marker));
            if (scannedSound) scannedSound.Play();
        }

        IEnumerator Capture(string raw, string roomId, string artworkId, string markerFile, Transform marker)
        {
            Debug.Log($"[Capture] Hold still on '{raw}' for {settleSeconds:0.#}s");
            yield return new WaitForSeconds(settleSeconds);
            capturing.Remove(marker);

            if (!marker)
            {
                Debug.LogWarning($"[Capture] Marker '{raw}' lost, scan again");
                yield break;
            }

            // GetCurrentRoom falls back to the first stored room when the headset is in none, which could be a scan of another place.
            if (!SpaceSetupPrompt.IsInsideLoadedRoom())
            {
                Debug.LogError("[Capture] Headset is not inside any scanned room. Run Space Setup here and restart the app.");
                yield break;
            }

            var room = MRUK.Instance.GetCurrentRoom();
            if (!RoomFrame.TryGet(room, out var frame))
            {
                Debug.LogError("[Capture] No room with a floor loaded. Run Space Setup and check MRUK Data Source = Device.");
                yield break;
            }

            var markerInRoom = RoomFrame.ToLocal(frame, new Pose(marker.position, marker.rotation));
            var capture = new MarkerCapture
            {
                payload = raw,
                roomId = roomId,
                artworkId = artworkId,
                markerPositionInRoom = markerInRoom.position,
                markerEulerInRoom = markerInRoom.rotation.eulerAngles,
                capturedAt = DateTime.Now.ToString("s"),
            };

            var dir = Application.persistentDataPath;
            var scanPath = Path.Combine(dir, $"{roomId}_scan.json");
            var markerPath = Path.Combine(dir, markerFile);
            File.WriteAllText(scanPath, MRUK.Instance.SaveSceneToJsonString(includeGlobalMesh, new List<MRUKRoom> { room }));
            File.WriteAllText(markerPath, JsonUtility.ToJson(capture, true));

            Debug.Log($"[Capture] Saved {scanPath} and {markerPath}\n" +
                      $"markerPositionInRoom={capture.markerPositionInRoom:F4} markerEulerInRoom={capture.markerEulerInRoom:F2}");
            if (savedSound) savedSound.Play();
        }

        // "https://museum.dk/art/123?x=1" -> "museum_dk_art_123_x_1_<hash>", readable part capped to the last 60 characters.
        // The hash of the full payload keeps names unique: headset storage ignores case, so "…r…" and "…R…" would collide.
        static string FileSafe(string raw)
        {
            var s = Regex.Replace(raw, "^[a-zA-Z]+://", "");
            s = Regex.Replace(s, "[^A-Za-z0-9]+", "_").Trim('_');
            if (s.Length > 60) s = s.Substring(s.Length - 60);
            return $"{(s.Length > 0 ? s : "empty")}_{StableHash(raw):x8}";
        }

        // FNV-1a, stable across runs and platforms (string.GetHashCode isn't).
        static uint StableHash(string text)
        {
            var hash = 2166136261u;
            foreach (var c in text) hash = (hash ^ c) * 16777619u;
            return hash;
        }
    }
}
