using UnityEngine;

namespace HauntedMansion.Items
{
    public enum ItemType
    {
        Gun,
        Armor,
        Clue,
        Medical,
        Generic,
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

        [Header("Shoes Stats")]
        public int speedBonus = 1;

        public ItemData Clone()
        {
            return new ItemData
            {
                itemId = this.itemId,
                itemName = this.itemName,
                itemType = this.itemType,
                description = this.description,
                ammo = this.ammo,
                bonusDice = this.bonusDice,
                damageReduction = this.damageReduction,
                speedBonus = this.speedBonus
            };
        }
    }
}
