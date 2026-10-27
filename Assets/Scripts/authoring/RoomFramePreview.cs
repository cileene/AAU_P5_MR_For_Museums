using alignment;
using Meta.XR.MRUtilityKit;
using rooms;
using UnityEngine;

namespace authoring
{
    /// <summary>
    /// Authoring helper for Play Mode in the editor with MRUK Data Source = Json (the captured scan).
    /// Moves itself onto the room's RoomFrame, so children placed under it have the same local transforms
    /// they need under the room scene's RoomContentRoot. Draws the station markers as gizmos.
    /// </summary>
    public class RoomFramePreview : MonoBehaviour
    {
        [Tooltip("Optional: draws this room's station markers.")]
        [SerializeField] RoomDefinition room;

        [SerializeField] Color markerColor = Color.cyan;
        [SerializeField] float markerSize = 0.07f;

        bool placed;

        void Update()
        {
            if (placed || MRUK.Instance == null) return;
            if (!RoomFrame.TryGet(MRUK.Instance.GetCurrentRoom(), out var frame)) return;

            transform.SetPositionAndRotation(frame.position, frame.rotation);
            placed = true;
            Debug.Log($"[Preview] Placed on room frame at {frame.position:F3}. Position content as children, then copy their local transforms into the room scene.");
            SpawnMarkers();
        }

        // Visible, selectable stand-ins for the station markers (Scene and Game view, no gizmos needed).
        void SpawnMarkers()
        {
            if (room == null)
            {
                Debug.LogWarning("[Preview] No RoomDefinition assigned, no markers to show");
                return;
            }

            foreach (var station in room.stations)
            {
                if (station == null) continue;
                var pose = station.MarkerPoseInRoom;
                var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                marker.name = $"Marker {station.artworkId}";
                Destroy(marker.GetComponent<Collider>());
                marker.transform.SetParent(transform, false);
                marker.transform.SetLocalPositionAndRotation(pose.position, pose.rotation);
                marker.transform.localScale = new Vector3(markerSize, markerSize, 0.01f);
                marker.GetComponent<Renderer>().material.color = markerColor;
                Debug.Log($"[Preview] Marker '{station.artworkId}' at world {marker.transform.position:F3}", marker);
            }
        }

        void OnDrawGizmos()
        {
            // Room frame axes.
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = Color.red; Gizmos.DrawLine(Vector3.zero, Vector3.right * 0.3f);
            Gizmos.color = Color.green; Gizmos.DrawLine(Vector3.zero, Vector3.up * 0.3f);
            Gizmos.color = Color.blue; Gizmos.DrawLine(Vector3.zero, Vector3.forward * 0.3f);

            if (room == null) return;
            foreach (var station in room.stations)
            {
                if (station == null) continue;
                var pose = station.MarkerPoseInRoom;
                Gizmos.matrix = transform.localToWorldMatrix * Matrix4x4.TRS(pose.position, pose.rotation, Vector3.one);
                Gizmos.color = markerColor;
                Gizmos.DrawWireCube(Vector3.zero, new Vector3(markerSize, markerSize, 0.005f));
                Gizmos.DrawLine(Vector3.zero, Vector3.forward * markerSize);
            }
            Gizmos.matrix = Matrix4x4.identity;
        }
    }
}
