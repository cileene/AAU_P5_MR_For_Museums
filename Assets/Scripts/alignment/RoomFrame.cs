using Meta.XR.MRUtilityKit;
using UnityEngine;

namespace alignment
{
    /// <summary>
    /// The gravity-aligned reference frame of a scanned room: origin at the floor anchor, yaw from the
    /// floor anchor's in-plane X axis. Poses taken from a room scan are stored relative to this frame,
    /// so they don't depend on the world/tracking origin of the session they were captured in.
    /// </summary>
    public static class RoomFrame
    {
        public static bool TryGet(MRUKRoom room, out Pose frame)
        {
            frame = Pose.identity;
            if (room == null || room.FloorAnchors.Count == 0) return false;

            var floor = room.FloorAnchors[0].transform;
            var right = Vector3.ProjectOnPlane(floor.right, Vector3.up);
            if (right.sqrMagnitude < 1e-6f) right = Vector3.ProjectOnPlane(floor.up, Vector3.up);
            right.Normalize();

            var forward = Vector3.Cross(right, Vector3.up);
            frame = new Pose(floor.position, Quaternion.LookRotation(forward, Vector3.up));
            return true;
        }

        /// <summary>World pose -> pose relative to the frame.</summary>
        public static Pose ToLocal(Pose frame, Pose world)
        {
            var inv = Quaternion.Inverse(frame.rotation);
            return new Pose(inv * (world.position - frame.position), inv * world.rotation);
        }

        /// <summary>Pose relative to the frame -> world pose.</summary>
        public static Pose ToWorld(Pose frame, Pose local)
        {
            return new Pose(frame.position + frame.rotation * local.position, frame.rotation * local.rotation);
        }

        /// <summary>
        /// The frame that puts a marker with pose <paramref name="markerInFrame"/> at <paramref name="markerWorld"/>,
        /// i.e. markerWorld * inverse(markerInFrame).
        /// </summary>
        public static Pose FromMarker(Pose markerWorld, Pose markerInFrame)
        {
            var rotation = markerWorld.rotation * Quaternion.Inverse(markerInFrame.rotation);
            var position = markerWorld.position - rotation * markerInFrame.position;
            return new Pose(position, rotation);
        }

        /// <summary>Keeps only the rotation around world up.</summary>
        public static Quaternion YawOnly(Quaternion rotation)
        {
            var forward = Vector3.ProjectOnPlane(rotation * Vector3.forward, Vector3.up);
            if (forward.sqrMagnitude < 1e-6f) forward = Vector3.ProjectOnPlane(rotation * Vector3.up, Vector3.up);
            return Quaternion.LookRotation(forward.normalized, Vector3.up);
        }
    }
}
