using rooms;
using UnityEngine;

namespace authoring
{
    /// <summary>
    /// Edit-mode preview of a baked room scan and its station markers, drawn as gizmos.
    /// Put it on a child of the room scene's RoomContentRoot (at the origin) and tag that child EditorOnly,
    /// so neither the component nor the mesh reference ends up in builds.
    /// </summary>
    public class RoomScanPreview : MonoBehaviour
    {
        [SerializeField] Mesh bakedRoom;
        [SerializeField] RoomDefinition room;

        [SerializeField] bool showRoom = true;
        [SerializeField] Color roomColor = new(1f, 1f, 1f, 0.12f);
        [SerializeField] Color roomWireColor = new(1f, 1f, 1f, 0.35f);

        [SerializeField] bool showGlobalMesh = true;
        [SerializeField] Color globalMeshColor = new(1f, 0.85f, 0.4f, 0.15f);

        [SerializeField] bool showMarkers = true;
        [SerializeField] Color markerColor = Color.cyan;
        [SerializeField] float markerSize = 0.07f;

        [SerializeField] bool showLabels = true;
        [Tooltip("Label height above its marker, in metres.")]
        [SerializeField] float labelOffset = 0.08f;

#if UNITY_EDITOR
        GUIStyle labelStyle;
#endif

        void OnDrawGizmos()
        {
            Gizmos.matrix = transform.localToWorldMatrix;

            if (bakedRoom != null)
            {
                if (showRoom && bakedRoom.subMeshCount > 0)
                {
                    Gizmos.color = roomColor;
                    Gizmos.DrawMesh(bakedRoom, 0);
                    Gizmos.color = roomWireColor;
                    Gizmos.DrawWireMesh(bakedRoom, 0);
                }
                if (showGlobalMesh && bakedRoom.subMeshCount > 1)
                {
                    Gizmos.color = globalMeshColor;
                    Gizmos.DrawWireMesh(bakedRoom, 1);
                }
            }

            if (showMarkers && room != null)
            {
                Gizmos.color = markerColor;
                foreach (var station in room.stations)
                {
                    if (station == null) continue;
                    var pose = station.MarkerPoseInRoom;
                    Gizmos.matrix = transform.localToWorldMatrix * Matrix4x4.TRS(pose.position, pose.rotation, Vector3.one);
                    Gizmos.DrawCube(Vector3.zero, new Vector3(markerSize, markerSize, 0.01f));
#if UNITY_EDITOR
                    if (showLabels)
                    {
                        labelStyle ??= new GUIStyle(UnityEditor.EditorStyles.boldLabel);
                        labelStyle.normal.textColor = markerColor;
                        UnityEditor.Handles.Label(transform.TransformPoint(pose.position + Vector3.up * labelOffset), station.artworkId, labelStyle);
                    }
#endif
                }
            }

            Gizmos.matrix = Matrix4x4.identity;
        }
    }
}
