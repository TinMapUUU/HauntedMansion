#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace HauntedMansion.Editor
{
    public static class RoomPropSetupUtility
    {
        [MenuItem("Tools/Haunted Mansion/Setup Week 2 Room Props")]
        public static void SetupAllRoomProps()
        {
            Debug.Log("[RoomPropSetupUtility] Delegating to RoomGraphicsUpgradeUtility.UpgradeAllRoomGraphics() to preserve themed rooms & props...");
            RoomGraphicsUpgradeUtility.UpgradeAllRoomGraphics();
        }
    }
}
#endif
