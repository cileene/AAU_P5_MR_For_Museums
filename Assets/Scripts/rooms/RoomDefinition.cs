using UnityEngine;

namespace rooms
{
    [CreateAssetMenu(menuName = "Museum/Room Definition", fileName = "RoomDefinition")]
    public class RoomDefinition : ScriptableObject
    {
        [Tooltip("Namespaced id, e.g. test_r01. Must match the QR code ('test/r01' -> 'test_r01').")]
        public string roomId;

        [Tooltip("Scene loaded additively for this room. Must be in Build Settings. Defaults to roomId.")]
        public string sceneName;

        public ArtworkStation[] stations = new ArtworkStation[0];

        public string SceneName => string.IsNullOrEmpty(sceneName) ? roomId : sceneName;

        public ArtworkStation FindStation(string artworkId)
        {
            foreach (var station in stations)
            {
                if (station != null && station.artworkId == artworkId) return station;
            }
            return null;
        }
    }
}
