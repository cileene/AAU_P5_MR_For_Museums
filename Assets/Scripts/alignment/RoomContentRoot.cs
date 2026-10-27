using UnityEngine;

namespace alignment
{
    /// <summary>
    /// Root of a room scene's content. Its local origin is the room's RoomFrame; it moves to the aligned room pose.
    /// </summary>
    public class RoomContentRoot : MonoBehaviour
    {
        [Tooltip("Namespaced room id, e.g. test_r01.")]
        public string roomId;

        void OnEnable() => core.EventSystem.RoomAligned += OnRoomAligned;
        void OnDisable() => core.EventSystem.RoomAligned -= OnRoomAligned;

        void OnRoomAligned(string alignedRoomId, Pose roomPose)
        {
            if (alignedRoomId != roomId) return;
            transform.SetPositionAndRotation(roomPose.position, roomPose.rotation);
        }
    }
}
