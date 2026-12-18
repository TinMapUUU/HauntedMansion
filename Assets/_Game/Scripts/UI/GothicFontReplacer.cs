using UnityEngine;
using TMPro;

namespace HauntedMansion.UI
{
    /// <summary>
    /// Enforces the Gothic Pixel font across all TMP_Text components in this hierarchy.
    /// Replaces default Arial/LiberationSans with Pixel Gothic.
    /// </summary>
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

            if (gothicFontAsset == null) return;

            TMP_Text[] allTexts = GetComponentsInChildren<TMP_Text>(true);
            foreach (var t in allTexts)
            {
                if (t != null)
                {
                    t.font = gothicFontAsset;
                }
            }
        }
    }
}
