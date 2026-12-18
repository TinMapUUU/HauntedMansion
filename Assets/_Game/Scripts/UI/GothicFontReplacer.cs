using UnityEngine;
using TMPro;

namespace HauntedMansion.UI
{
    // Tự động ép sử dụng font Pixel Gothic cho toàn bộ thành phần TMP_Text trong nhánh hierarchy này.
    // Thay thế font Arial/LiberationSans mặc định bằng font Gothic đã cấu hình.
    public class GothicFontReplacer : MonoBehaviour // Lớp tự động thay thế toàn bộ font chữ giao diện sang phong cách Gothic.
    {
        [SerializeField] private TMP_FontAsset gothicFontAsset; // Tài nguyên font TextMeshPro phong cách Gothic được gắn từ Inspector.

        private void Awake() // Hàm khởi tạo chạy ngay khi bật object để áp dụng font Gothic lập tức.
        {
            ApplyGothicFont(); // Gọi hàm thực thi việc đổi font chữ cho các thành phần văn bản.
        }

        public void ApplyGothicFont() // Tìm và áp dụng font Gothic cho toàn bộ văn bản TextMeshPro trên giao diện.
        {
            if (gothicFontAsset == null) // Kiểm tra xem font Gothic đã được gán sẵn trong Inspector hay chưa.
            {
                // Thử nạp font mặc định từ TMP_Settings hoặc thư mục Resources.
                gothicFontAsset = TMP_Settings.defaultFontAsset; // Dùng tạm font mặc định của TextMeshPro nếu chưa tìm thấy font Gothic riêng.
            }

            // Nếu vẫn không có font hợp lệ thì thoát sớm để tránh gán null cho chữ.
            if (gothicFontAsset == null) return;

            // Quét toàn bộ component TMP_Text con bên dưới object này (kể cả object đang ẩn).
            TMP_Text[] allTexts = GetComponentsInChildren<TMP_Text>(true);
            // Duyệt qua từng nhãn văn bản để gán lại font Gothic.
            foreach (var t in allTexts)
            {
                // Bỏ qua tham chiếu rỗng để an toàn.
                if (t != null)
                {
                    // Thay thế font hiện tại của văn bản bằng gothicFontAsset.
                    t.font = gothicFontAsset;
                }
            }
        }
    }
}
