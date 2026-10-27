using System.Collections.Generic;
using alignment;
using Meta.XR.MRUtilityKit;
using rooms;
using UnityEngine;
using UnityEngine.Rendering;

namespace authoring
{
    /// <summary>
    /// Authoring helper (Authoring scene, editor Play Mode, MRUK Data Source = Json).
    /// Bakes the room MRUK loaded into one mesh in RoomFrame coordinates, saved next to the RoomDefinition,
    /// so RoomScanPreview can show it in the room scene in edit mode.
    /// Submesh 0: walls, floor and furniture. Submesh 1: global mesh.
    /// </summary>
    public class RoomPreviewBaker : MonoBehaviour
    {
        [Tooltip("Names the asset <roomId>_preview and saves it next to this RoomDefinition.")]
        [SerializeField] RoomDefinition room;

        [SerializeField] bool includeCeiling;
        [SerializeField] bool includeGlobalMesh = true;

#if UNITY_EDITOR
        public void Bake()
        {
            if (!Application.isPlaying)
            {
                Debug.LogError("[Bake] Enter Play Mode first (MRUK Data Source = Json) so MRUK loads the scan.");
                return;
            }
            if (room == null)
            {
                Debug.LogError("[Bake] Assign the RoomDefinition.");
                return;
            }

            var mrukRoom = MRUK.Instance != null ? MRUK.Instance.GetCurrentRoom() : null;
            if (!RoomFrame.TryGet(mrukRoom, out var frame))
            {
                Debug.LogError("[Bake] No room with a floor loaded yet.");
                return;
            }

            var toFrame = Matrix4x4.TRS(frame.position, frame.rotation, Vector3.one).inverse;
            var vertices = new List<Vector3>();
            var sceneTriangles = new List<int>();
            var globalTriangles = new List<int>();

            foreach (var anchor in mrukRoom.Anchors)
            {
                if (anchor == mrukRoom.GlobalMeshAnchor) continue;
                if (!includeCeiling && anchor.HasAnyLabel(MRUKAnchor.SceneLabels.CEILING)) continue;

                var toRoom = toFrame * anchor.transform.localToWorldMatrix;
                if (anchor.VolumeBounds is Bounds bounds) AddBox(bounds, toRoom, vertices, sceneTriangles);
                else if (anchor.PlaneRect is Rect rect) AddQuad(rect, toRoom, vertices, sceneTriangles);
            }

            if (includeGlobalMesh && mrukRoom.GlobalMeshAnchor != null && mrukRoom.GlobalMeshAnchor.GlobalMesh != null)
            {
                var anchor = mrukRoom.GlobalMeshAnchor;
                var mesh = anchor.GlobalMesh;
                var toRoom = toFrame * anchor.transform.localToWorldMatrix;
                var offset = vertices.Count;
                foreach (var v in mesh.vertices) vertices.Add(toRoom.MultiplyPoint3x4(v));
                foreach (var i in mesh.triangles) globalTriangles.Add(offset + i);
            }

            var baked = new Mesh { name = $"{room.roomId}_preview", indexFormat = IndexFormat.UInt32 };
            baked.SetVertices(vertices);
            baked.subMeshCount = 2;
            baked.SetTriangles(sceneTriangles, 0);
            baked.SetTriangles(globalTriangles, 1);
            baked.RecalculateNormals();
            baked.RecalculateBounds();

            Save(baked);
        }

        void Save(Mesh baked)
        {
            var roomPath = UnityEditor.AssetDatabase.GetAssetPath(room);
            var dir = string.IsNullOrEmpty(roomPath) ? "Assets" : System.IO.Path.GetDirectoryName(roomPath);
            var path = $"{dir}/{room.roomId}_preview.asset";

            // Overwrite in place so references from room scenes survive a re-bake.
            var existing = UnityEditor.AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) UnityEditor.EditorUtility.CopySerialized(baked, existing);
            else UnityEditor.AssetDatabase.CreateAsset(baked, path);
            UnityEditor.AssetDatabase.SaveAssets();

            Debug.Log($"[Bake] Saved {path} ({baked.vertexCount} vertices)");
        }

        static void AddQuad(Rect rect, Matrix4x4 m, List<Vector3> vertices, List<int> triangles)
        {
            var o = vertices.Count;
            vertices.Add(m.MultiplyPoint3x4(new Vector3(rect.xMin, rect.yMin, 0f)));
            vertices.Add(m.MultiplyPoint3x4(new Vector3(rect.xMax, rect.yMin, 0f)));
            vertices.Add(m.MultiplyPoint3x4(new Vector3(rect.xMax, rect.yMax, 0f)));
            vertices.Add(m.MultiplyPoint3x4(new Vector3(rect.xMin, rect.yMax, 0f)));
            // Both sides, so walls show from inside and outside.
            triangles.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3, o, o + 2, o + 1, o, o + 3, o + 2 });
        }

        static void AddBox(Bounds b, Matrix4x4 m, List<Vector3> vertices, List<int> triangles)
        {
            var o = vertices.Count;
            var min = b.min;
            var max = b.max;
            for (var i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? min.x : max.x, (i & 2) == 0 ? min.y : max.y, (i & 4) == 0 ? min.z : max.z);
                vertices.Add(m.MultiplyPoint3x4(corner));
            }
            int[] faces = { 0, 2, 3, 1, 4, 5, 7, 6, 0, 1, 5, 4, 2, 6, 7, 3, 0, 4, 6, 2, 1, 3, 7, 5 };
            for (var f = 0; f < faces.Length; f += 4)
            {
                int a = o + faces[f], b1 = o + faces[f + 1], c = o + faces[f + 2], d = o + faces[f + 3];
                triangles.AddRange(new[] { a, b1, c, a, c, d, a, c, b1, a, d, c });
            }
        }
#endif
    }
}
