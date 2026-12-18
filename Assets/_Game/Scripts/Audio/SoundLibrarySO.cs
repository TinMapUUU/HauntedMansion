using System;
using System.Collections.Generic;
using UnityEngine;

namespace HauntedMansion.Audio
{
    // Cấu trúc lưu thông tin cấu hình cho một hiệu ứng âm thanh hoặc bản nhạc trong thư viện
    [Serializable]
    public struct SoundEntry
    {
        // Mã định danh âm thanh dùng để tra cứu khi phát
        public SoundId id;
        // Tệp âm thanh AudioClip sẽ được phát
        public AudioClip clip;
        // Âm lượng cơ bản trước khi nhân với thanh chỉnh âm lượng tổng
        [Range(0f, 1.5f)] public float baseVolume;
        // Giới hạn cao độ (pitch) thấp nhất khi phát ngẫu nhiên
        [Range(0.5f, 1.5f)] public float pitchMin;
        // Giới hạn cao độ (pitch) cao nhất khi phát ngẫu nhiên
        [Range(0.5f, 1.5f)] public float pitchMax;
        // Khoảng thời gian hồi tối thiểu (giây) giữa hai lần phát để tránh âm bị chồng dồn
        [Range(0f, 2f)] public float minCooldownSeconds;
        // Đánh dấu âm thanh có tự động lặp lại liên tục hay không (thường dùng cho nhạc nền/ambient)
        public bool loop;
    }

    [CreateAssetMenu(fileName = "SoundLibrary", menuName = "Haunted Mansion/Sound Library")] // Thêm mục tạo nhanh asset SoundLibrary từ menu chuột phải trong Unity Editor
    public class SoundLibrarySO : ScriptableObject // ScriptableObject lưu toàn bộ danh sách nhạc nền và hiệu ứng âm thanh của game
    {
        public const string DefaultResourcesPath = "Audio/SoundLibrary"; // Đường dẫn mặc định trong thư mục Resources để AudioManager tự động nạp

        [SerializeField] private List<SoundEntry> entries = new List<SoundEntry>(); // Danh sách các mục âm thanh được cấu hình clip, âm lượng và cao độ trong Inspector

        private Dictionary<SoundId, SoundEntry> lookup; // Bảng tra cứu nhanh từ mã SoundId sang SoundEntry để phát âm thanh tức thì

        public IReadOnlyList<SoundEntry> Entries => entries; // Thuộc tính chỉ đọc cho phép bên ngoài xem danh sách âm thanh mà không sửa trực tiếp

        private void OnEnable() // Hàm Unity tự động gọi khi asset SoundLibrary được nạp vào bộ nhớ
        {
            RebuildLookup(); // Xây dựng lại bảng tra cứu Dictionary từ danh sách entries đã cấu hình
        }

        // Dựng lại bảng tra cứu nhanh từ danh sách entries sang Dictionary theo mã SoundId
        public void RebuildLookup()
        {
            // Khởi tạo bảng tra cứu nếu chưa có, ngược lại thì xóa sạch dữ liệu cũ trước khi nạp lại
            if (lookup == null)
            {
                lookup = new Dictionary<SoundId, SoundEntry>();
            }
            else
            {
                lookup.Clear();
            }

            // Dừng sớm nếu danh sách cấu hình entries đang bị null
            if (entries == null)
                return;

            // Duyệt qua từng mục âm thanh và đưa các mục hợp lệ (khác None) vào bảng tra cứu
            for (int i = 0; i < entries.Count; i++)
            {
                SoundEntry entry = entries[i];
                // Bỏ qua các mục chưa gán mã SoundId để không ghi rác vào Dictionary
                if (entry.id != SoundId.None)
                {
                    lookup[entry.id] = entry;
                }
            }
        }

        // Tìm cấu hình âm thanh tương ứng với mã SoundId, trả về true nếu tìm thấy
        public bool TryGetEntry(SoundId id, out SoundEntry entry)
        {
            // Đảm bảo bảng tra cứu đã được khởi tạo trước khi tìm kiếm
            if (lookup == null)
            {
                RebuildLookup();
            }

            // Trả về false và giá trị mặc định nếu mã là None hoặc bảng tra cứu không khả dụng
            if (id == SoundId.None || lookup == null)
            {
                entry = default;
                return false;
            }

            // Tra cứu trực tiếp trong Dictionary và xuất kết quả ra tham số entry
            return lookup.TryGetValue(id, out entry);
        }

        // Thêm mới một mục âm thanh hoặc cập nhật nếu mã SoundId đó đã tồn tại trong danh sách
        public void SetOrUpdateEntry(SoundEntry entry)
        {
            // Không chấp nhận lưu mục âm thanh chưa có mã định danh
            if (entry.id == SoundId.None)
                return;

            // Khởi tạo danh sách nếu vì lý do nào đó nó đang null
            if (entries == null)
            {
                entries = new List<SoundEntry>();
            }

            // Tìm xem đã có mục nào trùng SoundId chưa; nếu có thì ghi đè và dựng lại bảng tra cứu rồi thoát
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].id == entry.id)
                {
                    entries[i] = entry;
                    RebuildLookup();
                    return;
                }
            }

            // Nếu chưa tồn tại thì thêm mục mới vào cuối danh sách và dựng lại bảng tra cứu
            entries.Add(entry);
            RebuildLookup();
        }
    }
}
