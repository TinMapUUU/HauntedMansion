using UnityEngine;

namespace HauntedMansion.Items
{
    // Phân loại các nhóm vật phẩm có thể xuất hiện và sử dụng trong dinh thự
    public enum ItemType
    {
        // Vũ khí dạng súng dùng trong chiến đấu
        Gun,
        // Áo giáp giúp giảm sát thương nhận vào
        Armor,
        // Vật phẩm manh mối hoặc phục vụ cốt truyện
        Clue,
        // Vật phẩm y tế hỗ trợ hồi phục
        Medical,
        // Vật phẩm thông thường không thuộc nhóm chuyên biệt
        Generic,
        // Giày giúp tăng chỉ số tốc độ di chuyển
        Shoes
    }

    [System.Serializable] // Cho phép Unity tuần tự hóa lớp ItemData để chỉnh sửa trong Inspector
    public class ItemData // Lớp dữ liệu lưu toàn bộ thông tin và chỉ số của một vật phẩm
    {
        public string itemId = "item_id"; // Mã định danh duy nhất dùng để phân biệt và tra cứu vật phẩm
        public string itemName = "Item Name"; // Tên hiển thị của trang bị trên giao diện túi đồ và thông báo
        public ItemType itemType = ItemType.Generic; // Phân loại ô trang bị như súng, giáp, giày hay vật phẩm nghi lễ
        [TextArea(2, 3)] // Hiển thị ô nhập mô tả nhiều dòng tiện theo dõi trong Inspector
        public string description = ""; // Đoạn mô tả công dụng và cốt truyện của món đồ cho người chơi

        [Header("Gun & Weapon Stats")] // Tạo tiêu đề nhóm các chỉ số dành riêng cho súng và vũ khí
        public int ammo = 3; // Số lượng đạn hoặc chỉ số đạn cấu hình cho trang bị dạng súng
        public int bonusDice = 1; // Số viên xúc xắc cộng thêm khi nhân vật dùng vũ khí này chiến đấu

        [Header("Armor Stats")] // Tạo tiêu đề nhóm chỉ số phòng thủ dành cho trang bị áo giáp
        public int damageReduction = 1; // Lượng sát thương được giảm trừ trực tiếp mỗi khi người chơi bị đánh

        [Header("Shoes Stats")] // Tạo tiêu đề nhóm chỉ số di chuyển dành riêng cho trang bị giày
        public int speedBonus = 1; // Số điểm tốc độ cộng thêm khi người chơi sở hữu đôi giày này

        // Tạo một bản sao độc lập của ItemData để tránh sửa đè dữ liệu gốc
        public ItemData Clone()
        {
            // Khởi tạo đối tượng ItemData mới và sao chép toàn bộ từng trường dữ liệu
            return new ItemData
            {
                // Sao chép mã định danh vật phẩm
                itemId = this.itemId,
                // Sao chép tên hiển thị vật phẩm
                itemName = this.itemName,
                // Sao chép phân loại vật phẩm
                itemType = this.itemType,
                // Sao chép nội dung mô tả vật phẩm
                description = this.description,
                // Sao chép số lượng đạn mặc định
                ammo = this.ammo,
                // Sao chép số xúc xắc thưởng thêm
                bonusDice = this.bonusDice,
                // Sao chép mức giảm sát thương của giáp
                damageReduction = this.damageReduction,
                // Sao chép điểm cộng tốc độ của giày
                speedBonus = this.speedBonus
            };
        }
    }
}
