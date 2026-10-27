using UnityEngine;

namespace alignment
{
    /// <summary>
    /// Content for one artwork station. Its children stay hidden until the station is aligned.
    /// Place it under the room's RoomContentRoot.
    /// </summary>
    public class StationContent : MonoBehaviour
    {
        public string artworkId;

        RoomContentRoot room;

        void Awake()
        {
            room = GetComponentInParent<RoomContentRoot>();
            if (room == null) Debug.LogError($"[Alignment] StationContent '{artworkId}' is not under a RoomContentRoot", this);
            SetChildrenActive(false);
        }

        void OnEnable() => core.EventSystem.StationAligned += OnStationAligned;
        void OnDisable() => core.EventSystem.StationAligned -= OnStationAligned;

        void OnStationAligned(string roomId, string alignedArtworkId)
        {
            if (room == null || roomId != room.roomId || alignedArtworkId != artworkId) return;
            SetChildrenActive(true);
        }

        void SetChildrenActive(bool active)
        {
            foreach (Transform child in transform) child.gameObject.SetActive(active);
        }
    }
}
