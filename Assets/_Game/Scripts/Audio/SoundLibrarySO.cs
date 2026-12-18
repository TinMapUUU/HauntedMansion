using System;
using System.Collections.Generic;
using UnityEngine;

namespace HauntedMansion.Audio
{
    [Serializable]
    public struct SoundEntry
    {
        public SoundId id;
        public AudioClip clip;
        [Range(0f, 1.5f)] public float baseVolume;
        [Range(0.5f, 1.5f)] public float pitchMin;
        [Range(0.5f, 1.5f)] public float pitchMax;
        [Range(0f, 2f)] public float minCooldownSeconds;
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

        public void RebuildLookup()
        {
            if (lookup == null)
            {
                lookup = new Dictionary<SoundId, SoundEntry>();
            }
            else
            {
                lookup.Clear();
            }

            if (entries == null)
                return;

            for (int i = 0; i < entries.Count; i++)
            {
                SoundEntry entry = entries[i];
                if (entry.id != SoundId.None)
                {
                    lookup[entry.id] = entry;
                }
            }
        }

        public bool TryGetEntry(SoundId id, out SoundEntry entry)
        {
            if (lookup == null)
            {
                RebuildLookup();
            }

            if (id == SoundId.None || lookup == null)
            {
                entry = default;
                return false;
            }

            return lookup.TryGetValue(id, out entry);
        }

        public void SetOrUpdateEntry(SoundEntry entry)
        {
            if (entry.id == SoundId.None)
                return;

            if (entries == null)
            {
                entries = new List<SoundEntry>();
            }

            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].id == entry.id)
                {
                    entries[i] = entry;
                    RebuildLookup();
                    return;
                }
            }

            entries.Add(entry);
            RebuildLookup();
        }
    }
}
