using System.Collections;
using qr;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace rooms
{
    /// <summary>
    /// Reacts to scanned codes: looks them up in the catalog, loads the room scene additively if needed,
    /// then requests alignment of the scanned station.
    /// </summary>
    public class RoomManager : MonoBehaviour
    {
        [SerializeField] RoomCatalog catalog;

        string currentRoomId;
        string currentSceneName;
        bool isLoading;

        void OnEnable() => core.EventSystem.QrCodeScanned += OnQrCodeScanned;
        void OnDisable() => core.EventSystem.QrCodeScanned -= OnQrCodeScanned;

        void OnQrCodeScanned(QrPayload payload, Transform marker)
        {
            if (isLoading)
            {
                Debug.Log($"[Rooms] Ignoring '{payload}' while a room is loading");
                return;
            }

            var room = catalog != null ? catalog.FindRoom(payload.RoomId) : null;
            var station = room != null && payload.IsArtworkCode ? room.FindStation(payload.ArtworkId) : null;
            if (room == null || (payload.IsArtworkCode && station == null))
            {
                Debug.Log($"[Rooms] No catalog entry for '{payload}'");
                core.EventSystem.RaiseCodeNotFound(payload);
                return;
            }

            if (room.roomId == currentRoomId)
            {
                if (station != null) core.EventSystem.RaiseStationRequested(room.roomId, station, marker);
                return;
            }

            StartCoroutine(SwitchRoom(room, station, marker));
        }

        IEnumerator SwitchRoom(RoomDefinition room, ArtworkStation station, Transform marker)
        {
            isLoading = true;

            if (currentSceneName != null)
            {
                var unloadedRoomId = currentRoomId;
                yield return SceneManager.UnloadSceneAsync(currentSceneName);
                currentRoomId = currentSceneName = null;
                core.EventSystem.RaiseRoomUnloaded(unloadedRoomId);
            }

            if (!Application.CanStreamedLevelBeLoaded(room.SceneName))
            {
                Debug.LogError($"[Rooms] Scene '{room.SceneName}' for room '{room.roomId}' is not in Build Settings");
                isLoading = false;
                yield break;
            }

            yield return SceneManager.LoadSceneAsync(room.SceneName, LoadSceneMode.Additive);
            currentRoomId = room.roomId;
            currentSceneName = room.SceneName;
            isLoading = false;

            Debug.Log($"[Rooms] Loaded room '{room.roomId}'");
            core.EventSystem.RaiseRoomLoaded(room.roomId);

            if (station != null && marker) core.EventSystem.RaiseStationRequested(room.roomId, station, marker);
        }
    }
}
