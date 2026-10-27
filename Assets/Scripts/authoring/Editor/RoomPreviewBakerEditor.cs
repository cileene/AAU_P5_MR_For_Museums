using UnityEditor;
using UnityEngine;

namespace authoring
{
    [CustomEditor(typeof(RoomPreviewBaker))]
    public class RoomPreviewBakerEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();

            using (new EditorGUI.DisabledScope(!Application.isPlaying))
            {
                if (GUILayout.Button("Bake Room Preview")) ((RoomPreviewBaker)target).Bake();
            }
            if (!Application.isPlaying)
                EditorGUILayout.HelpBox("Enter Play Mode with MRUK Data Source = Json, then bake.", MessageType.Info);
        }
    }
}
