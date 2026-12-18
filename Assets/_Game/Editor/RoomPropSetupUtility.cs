#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace HauntedMansion.Editor
{
    // Tiện ích Editor giữ lại điểm vào menu cũ để thiết lập đồ đạc (props) phòng Tuần 2.
    public static class RoomPropSetupUtility
    {
        // Chuyển hướng việc dựng đồ đạc phòng sang RoomGraphicsUpgradeUtility nhằm bảo toàn chủ đề từng phòng.
        [MenuItem("Tools/Haunted Mansion/Setup Week 2 Room Props")]
        public static void SetupAllRoomProps()
        {
            // Ghi log thông báo chuyển hướng để tránh ghi đè dữ liệu đồ họa mới.
            Debug.Log("[RoomPropSetupUtility] Delegating to RoomGraphicsUpgradeUtility.UpgradeAllRoomGraphics() to preserve themed rooms & props...");
            // Gọi tiện ích nâng cấp đồ họa tổng thể cho tất cả các phòng.
            RoomGraphicsUpgradeUtility.UpgradeAllRoomGraphics();
        }
    }
}
#endif
