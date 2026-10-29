using System.Collections.Generic;
using Meta.XR.MRUtilityKit;
using UnityEngine;

namespace qr
{
    /// <summary>
    /// Listens to MRUK QR trackables and raises EventSystem.QrCodeScanned each time an allowed code comes into view,
    /// or EventSystem.UnknownQrCodeScanned for any other payload.
    /// Requires MRUK > Scene Settings > Tracker Configuration > QR Code Tracking.
    /// </summary>
    public class QrCodeDetector : MonoBehaviour
    {
        [Tooltip("First payload segment must be one of these; everything else is raised as an unknown code.")]
        [SerializeField] List<string> allowedNamespaces = new() { "dmd", "test" };

        [SerializeField] bool logDetections = true;

        // Trackable -> whether it has been raised during its current tracked stretch.
        readonly Dictionary<MRUKTrackable, bool> trackables = new();
        bool subscribed;

        void OnEnable() => Subscribe();
        void Start() => Subscribe(); // MRUK.Instance may not exist yet in OnEnable.

        void OnDisable()
        {
            if (subscribed && MRUK.Instance != null)
            {
                MRUK.Instance.SceneSettings.TrackableAdded.RemoveListener(OnTrackableAdded);
                MRUK.Instance.SceneSettings.TrackableRemoved.RemoveListener(OnTrackableRemoved);
            }
            subscribed = false;
            trackables.Clear();
        }

        void Subscribe()
        {
            if (subscribed || MRUK.Instance == null) return;
            MRUK.Instance.SceneSettings.TrackableAdded.AddListener(OnTrackableAdded);
            MRUK.Instance.SceneSettings.TrackableRemoved.AddListener(OnTrackableRemoved);
            subscribed = true;
            Debug.Log($"[QR] Detector ready. QRCodeTrackingSupported={MRUK.Instance.QRCodeTrackingSupported}");

            var existing = new List<MRUKTrackable>();
            MRUK.Instance.GetTrackables(existing);
            foreach (var t in existing) OnTrackableAdded(t);
        }

        void OnTrackableAdded(MRUKTrackable trackable)
        {
            if (logDetections)
                Debug.Log($"[QR] Trackable added: type={trackable.TrackableType} tracked={trackable.IsTracked} payload='{trackable.MarkerPayloadString}'");
            if (trackable.TrackableType != OVRAnchor.TrackableType.QRCode) return;
            trackables.TryAdd(trackable, false);
        }

        void OnTrackableRemoved(MRUKTrackable trackable)
        {
            if (logDetections) Debug.Log($"[QR] Trackable removed: payload='{trackable.MarkerPayloadString}'");
            trackables.Remove(trackable);
        }

        // Polled so that codes losing and regaining tracking count as a new scan,
        // and payloads that arrive after the trackable is added are still picked up.
        void Update()
        {
            if (trackables.Count == 0) return;

            List<MRUKTrackable> changed = null;
            foreach (var kv in trackables)
            {
                var trackable = kv.Key;
                var raised = kv.Value;
                if (!trackable) continue;
                if (!trackable.IsTracked)
                {
                    if (raised) (changed ??= new()).Add(trackable);
                    continue;
                }
                if (raised) continue;
                if (string.IsNullOrEmpty(trackable.MarkerPayloadString)) continue;

                (changed ??= new()).Add(trackable);
            }

            if (changed == null) return;
            foreach (var trackable in changed)
            {
                var raise = !trackables[trackable];
                trackables[trackable] = raise;
                if (!raise) continue;

                if (QrPayload.TryParse(trackable.MarkerPayloadString, allowedNamespaces, out var payload))
                {
                    if (logDetections) Debug.Log($"[QR] Scanned '{payload}' (room {payload.RoomId}, artwork {payload.ArtworkId ?? "-"})");
                    core.EventSystem.RaiseQrCodeScanned(payload, trackable.transform);
                }
                else
                {
                    if (logDetections) Debug.Log($"[QR] Unknown payload '{trackable.MarkerPayloadString}'");
                    core.EventSystem.RaiseUnknownQrCodeScanned(trackable.MarkerPayloadString, trackable.transform);
                }
            }
        }
    }
}
