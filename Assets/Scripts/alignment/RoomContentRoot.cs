using UnityEngine;

namespace alignment
{
    /// <summary>
    /// Root of a room scene's content. Its local origin is the room's RoomFrame; it moves to the aligned room pose.
    /// The first pose is applied instantly; later corrections (re-scans, anchor updates) glide in so they aren't noticed.
    /// </summary>
    public class RoomContentRoot : MonoBehaviour
    {
        [Tooltip("Namespaced room id, e.g. test_r01.")]
        public string roomId;

        [Tooltip("Time constant of the glide toward a new pose (seconds). Roughly 95% done after 3x this. 0 = snap.")]
        [SerializeField] float smoothSeconds = 0.6f;

        Pose target;
        bool hasTarget;

        void OnEnable() => core.EventSystem.RoomAligned += OnRoomAligned;

        void OnDisable()
        {
            core.EventSystem.RoomAligned -= OnRoomAligned;
            hasTarget = false;
        }

        void OnRoomAligned(string alignedRoomId, Pose roomPose)
        {
            if (alignedRoomId != roomId) return;
            if (!hasTarget || smoothSeconds <= 0f) transform.SetPositionAndRotation(roomPose.position, roomPose.rotation);
            target = roomPose;
            hasTarget = true;
        }

        void Update()
        {
            if (!hasTarget || smoothSeconds <= 0f) return;
            var t = 1f - Mathf.Exp(-Time.deltaTime / smoothSeconds);
            transform.SetPositionAndRotation(
                Vector3.Lerp(transform.position, target.position, t),
                Quaternion.Slerp(transform.rotation, target.rotation, t));
        }
    }
}
