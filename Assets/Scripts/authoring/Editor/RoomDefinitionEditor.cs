using System;
using System.Collections.Generic;
using System.IO;
using rooms;
using UnityEditor;
using UnityEngine;

namespace authoring
{
    /// <summary>
    /// Adds "Import Captured Markers" to a RoomDefinition: reads every &lt;roomId&gt;_*_marker.json next to the asset
    /// (written by StationCapture) and creates or updates one station per captured code.
    /// Existing stations are matched by QR payload (or artwork id for our own codes), so renamed ids are kept.
    /// </summary>
    [CustomEditor(typeof(RoomDefinition))]
    public class RoomDefinitionEditor : Editor
    {
        // Same fields as StationCapture's MarkerCapture JSON.
        [Serializable]
        class MarkerFile
        {
            public string payload;
            public string artworkId;
            public Vector3 markerPositionInRoom;
            public Vector3 markerEulerInRoom;
        }

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();

            var room = (RoomDefinition)target;
            using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(room.roomId)))
            {
                if (GUILayout.Button("Import Captured Markers")) Import(room);
            }
            EditorGUILayout.HelpBox($"Reads {room.roomId}_*_marker.json from this asset's folder.", MessageType.Info);
        }

        static void Import(RoomDefinition room)
        {
            var folder = Path.GetDirectoryName(AssetDatabase.GetAssetPath(room));
            var files = Directory.GetFiles(folder, $"{room.roomId}_*_marker.json");
            if (files.Length == 0)
            {
                Debug.LogWarning($"[Import] No {room.roomId}_*_marker.json in {folder}");
                return;
            }

            Undo.RecordObject(room, "Import Captured Markers");
            var stations = new List<ArtworkStation>(room.stations);
            int added = 0, updated = 0;

            foreach (var file in files)
            {
                var marker = JsonUtility.FromJson<MarkerFile>(File.ReadAllText(file));
                if (marker == null || string.IsNullOrEmpty(marker.payload))
                {
                    Debug.LogWarning($"[Import] Skipped {Path.GetFileName(file)}: no payload");
                    continue;
                }

                var station = Find(stations, marker);
                if (station == null)
                {
                    station = new ArtworkStation { artworkId = DefaultId(marker) };
                    stations.Add(station);
                    added++;
                }
                else updated++;

                station.qrPayload = marker.payload;
                station.markerPositionInRoom = marker.markerPositionInRoom;
                station.markerEulerInRoom = marker.markerEulerInRoom;
            }

            room.stations = stations.ToArray();
            EditorUtility.SetDirty(room);
            AssetDatabase.SaveAssetIfDirty(room);
            Debug.Log($"[Import] {room.roomId}: {added} added, {updated} updated from {files.Length} marker files");
        }

        static ArtworkStation Find(List<ArtworkStation> stations, MarkerFile marker)
        {
            foreach (var s in stations)
            {
                if (s != null && s.qrPayload == marker.payload) return s;
            }
            // Stations created before qrPayload existed: match our own codes by artwork id.
            if (string.IsNullOrEmpty(marker.artworkId)) return null;
            foreach (var s in stations)
            {
                if (s != null && string.IsNullOrEmpty(s.qrPayload) && s.artworkId == marker.artworkId) return s;
            }
            return null;
        }

        // Our codes keep their artwork id; other codes get the last URL segment, e.g. "fhsU1axvG".
        static string DefaultId(MarkerFile marker)
        {
            if (!string.IsNullOrEmpty(marker.artworkId)) return marker.artworkId;
            var trimmed = marker.payload.TrimEnd('/');
            return trimmed.Substring(trimmed.LastIndexOf('/') + 1);
        }
    }
}
