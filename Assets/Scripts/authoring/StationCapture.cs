using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using alignment;
using Meta.XR.MRUtilityKit;
using qr;
using UnityEngine;

namespace authoring
{
    /// <summary>
    /// One-off authoring tool (Authoring scene, on device). When an artwork code is scanned and stays tracked
    /// for a moment, writes the room scan JSON and the marker pose relative to the RoomFrame to persistentDataPath.
    /// Pull with: adb pull /sdcard/Android/data/&lt;package&gt;/files/
    /// </summary>
    public class StationCapture : MonoBehaviour
    {
        [Tooltip("Seconds the marker must stay tracked before capturing, so the QR pose has refined.")]
        [SerializeField] float settleSeconds = 2f;

        [SerializeField] bool includeGlobalMesh = true;

        [Tooltip("Optional sound played when a capture was saved.")]
        [SerializeField] AudioSource savedSound;

        Coroutine capturing;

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

        void OnEnable() => core.EventSystem.QrCodeScanned += OnQrCodeScanned;

        void OnDisable()
        {
            core.EventSystem.QrCodeScanned -= OnQrCodeScanned;
            capturing = null;
        }

        void OnQrCodeScanned(QrPayload payload, Transform marker)
        {
            if (!payload.IsArtworkCode)
            {
                Debug.Log($"[Capture] '{payload}' is a room code, scan an artwork code to capture a station");
                return;
            }
            if (capturing != null) StopCoroutine(capturing);
            capturing = StartCoroutine(Capture(payload, marker));
        }

        IEnumerator Capture(QrPayload payload, Transform marker)
        {
            Debug.Log($"[Capture] Hold still on '{payload}' for {settleSeconds:0.#}s");
            yield return new WaitForSeconds(settleSeconds);
            capturing = null;

            if (!marker)
            {
                Debug.LogWarning("[Capture] Marker lost, scan again");
                yield break;
            }

            var room = MRUK.Instance != null ? MRUK.Instance.GetCurrentRoom() : null;
            if (!RoomFrame.TryGet(room, out var frame))
            {
                Debug.LogError("[Capture] No room with a floor loaded. Run Space Setup and check MRUK Data Source = Device.");
                yield break;
            }

            var markerInRoom = RoomFrame.ToLocal(frame, new Pose(marker.position, marker.rotation));
            var capture = new MarkerCapture
            {
                payload = payload.Raw,
                roomId = payload.RoomId,
                artworkId = payload.ArtworkId,
                markerPositionInRoom = markerInRoom.position,
                markerEulerInRoom = markerInRoom.rotation.eulerAngles,
                capturedAt = DateTime.Now.ToString("s"),
            };

            var dir = Application.persistentDataPath;
            var scanPath = Path.Combine(dir, $"{payload.RoomId}_scan.json");
            var markerPath = Path.Combine(dir, $"{payload.RoomId}_{payload.ArtworkId}_marker.json");
            File.WriteAllText(scanPath, MRUK.Instance.SaveSceneToJsonString(includeGlobalMesh, new List<MRUKRoom> { room }));
            File.WriteAllText(markerPath, JsonUtility.ToJson(capture, true));

            Debug.Log($"[Capture] Saved {scanPath} and {markerPath}\n" +
                      $"markerPositionInRoom={capture.markerPositionInRoom:F4} markerEulerInRoom={capture.markerEulerInRoom:F2}");
            if (savedSound) savedSound.Play();
        }
    }
}
