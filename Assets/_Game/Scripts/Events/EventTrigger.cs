using UnityEngine;
using HauntedMansion.Scenario;

namespace HauntedMansion.Events
{
    // Thành phần gắn trên phòng Sự Kiện để báo cho ScenarioManager khi người chơi khám phá phòng đó
    public class EventTrigger : MonoBehaviour
    {
        // Kịch bản Boss gắn với sự kiện của căn phòng này (None, Ghost hoặc Maniac)
        [SerializeField] private ScenarioType scenarioAffinity = ScenarioType.None;
        // Vùng phòng (RoomZone) chứa trigger sự kiện này
        [SerializeField] private RoomZone parentZone;

        // Cờ đánh dấu sự kiện đã được kích hoạt hay chưa để tránh gọi lặp lại
        private bool triggered = false;

        // Cấu hình kịch bản ưu tiên và vùng phòng cha khi phòng được sinh động vào bản đồ
        public void Configure(ScenarioType affinity, RoomZone zone)
        {
            // Gán loại kịch bản Boss mà phòng này nghiêng về
            scenarioAffinity = affinity;
            // Chỉ ghi đè vùng phòng cha khi tham chiếu truyền vào hợp lệ
            if (zone != null)
            {
                parentZone = zone;
            }
        }

        // Tự động tìm RoomZone ở đối tượng cha hoặc chính nó nếu chưa được gán trong Inspector
        private void Awake()
        {
            // Khi chưa có tham chiếu parentZone thì dò ngược lên cây đối tượng cha, sau đó mới xét chính GameObject hiện tại
            if (parentZone == null)
            {
                parentZone = GetComponentInParent<RoomZone>() ?? GetComponent<RoomZone>();
            }
        }

        // Kích hoạt sự kiện khám phá phòng đúng một lần và báo về ScenarioManager
        public void TriggerEvent()
        {
            // Bỏ qua ngay nếu sự kiện của phòng này đã từng được kích hoạt trước đó
            if (triggered)
                return;

            // Đánh dấu đã kích hoạt để những lần đi qua sau không tính trùng
            triggered = true;
            // Ghi log thông tin tên phòng và loại kịch bản liên kết để dễ theo dõi khi debug
            Debug.Log($"[EventTrigger] Event Room Triggered: '{parentZone?.roomName}' (Affinity: {scenarioAffinity})");

            // Nếu ScenarioManager đang tồn tại và có thông tin phòng cha thì đăng ký phát hiện phòng sự kiện
            if (ScenarioManager.Instance != null && parentZone != null)
            {
                ScenarioManager.Instance.RegisterEventRoomDiscovery(parentZone, scenarioAffinity);
            }
        }
    }
}
