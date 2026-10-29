using System.Collections;
using Meta.XR.MRUtilityKit;
using UnityEngine;

namespace authoring
{
    /// <summary>
    /// Authoring scene only. After MRUK has loaded the device scene, checks that the headset is standing inside one of
    /// the loaded rooms. If not (no scan, or only scans of other places), opens the system Space Setup once and reloads
    /// the scene from the device afterwards. Never use this in the visitor build: visitors must not scan rooms.
    /// </summary>
    public class SpaceSetupPrompt : MonoBehaviour
    {
        [Tooltip("Seconds to wait after the scene loaded before checking, so head tracking has settled.")]
        [SerializeField] float checkDelaySeconds = 3f;

        bool prompted;
        bool subscribed;

        void Start() => TrySubscribe();
        void OnEnable() => TrySubscribe(); // MRUK.Instance may not exist yet in OnEnable.

        void OnDisable()
        {
            if (subscribed && MRUK.Instance != null) MRUK.Instance.SceneLoadedEvent.RemoveListener(OnSceneLoaded);
            subscribed = false;
        }

        void TrySubscribe()
        {
            if (subscribed || MRUK.Instance == null) return;
            MRUK.Instance.RegisterSceneLoadedCallback(OnSceneLoaded);
            subscribed = true;
        }

        void OnSceneLoaded()
        {
            StopAllCoroutines();
            StartCoroutine(CheckAfterDelay());
        }

        IEnumerator CheckAfterDelay()
        {
            yield return new WaitForSeconds(checkDelaySeconds);

            if (IsInsideLoadedRoom())
            {
                Debug.Log("[SpaceSetup] Headset is inside a scanned room, ready to capture");
                yield break;
            }
            if (prompted)
            {
                Debug.LogWarning("[SpaceSetup] Still not inside a scanned room. Run Space Setup from Quest settings and restart the app.");
                yield break;
            }

            prompted = true;
            Debug.Log("[SpaceSetup] Headset is not inside any scanned room, opening Space Setup");
            RunSpaceSetup();
        }

        async void RunSpaceSetup()
        {
            await OVRScene.RequestSpaceSetup();
            if (MRUK.Instance == null) return;
            var result = await MRUK.Instance.LoadSceneFromDevice(requestSceneCaptureIfNoDataFound: false);
            Debug.Log($"[SpaceSetup] Reloaded scene from device: {result}");
        }

        public static bool IsInsideLoadedRoom()
        {
            var head = Camera.main;
            if (!head || MRUK.Instance == null) return false;
            foreach (var room in MRUK.Instance.Rooms)
            {
                if (room && room.IsPositionInRoom(head.transform.position, false)) return true;
            }
            return false;
        }
    }
}
