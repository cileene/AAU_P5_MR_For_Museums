using UnityEngine;

namespace rooms
{
    [CreateAssetMenu(menuName = "Museum/Room Catalog", fileName = "RoomCatalog")]
    public class RoomCatalog : ScriptableObject
    {
        public RoomDefinition[] rooms = new RoomDefinition[0];

        public RoomDefinition FindRoom(string roomId)
        {
            foreach (var room in rooms)
            {
                if (room != null && room.roomId == roomId) return room;
            }
            return null;
        }
    }
}
