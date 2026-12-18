using System.Collections;
using UnityEngine;

namespace HauntedMansion.Map
{
    // Bộ điều khiển hình ảnh bẫy chông sàn 5 nấc hoạt ảnh (từ trap_animation.png).
    // Mặc định đứng yên ở nấc 0 (thu xuống dưới song sắt sàn) cho tới khi có sự kiện kích hoạt bẫy.
    public class FloorSpikeTrapVisual : MonoBehaviour // Lớp điều khiển hoạt ảnh 5 nấc nhô lên và thụt xuống của bẫy chông sàn
    {
        [SerializeField] private SpriteRenderer spikeRenderer; // SpriteRenderer dùng để hiển thị hình ảnh các mũi chông trên sàn
        [SerializeField] private Sprite[] stageSprites; // Mảng 5 sprite theo từng nấc chông: 0 là thụt xuống sàn, 4 là nhô hết cỡ
        [SerializeField] private float stageStepDuration = 0.07f; // Thời gian chuyển giữa mỗi khung hình của bẫy chông (mặc định 0.07 giây)

        private int currentStage = 0; // Chỉ số nấc hiện tại của bẫy chông, khởi đầu là 0 (đang thu xuống)
        private Coroutine animCoroutine; // Lưu Coroutine hoạt ảnh đang chạy để kịp dừng khi chuyển trạng thái mới

        public int CurrentStage => currentStage; // Thuộc tính chỉ đọc trả về nấc nhô lên hiện tại của bẫy chông
        public int StageCount => stageSprites != null ? stageSprites.Length : 0; // Trả về tổng số frame sprite của bẫy, trả 0 nếu mảng chưa được gán

        // Cấu hình SpriteRenderer và bộ sprite 5 nấc khi tạo bẫy bằng code.
        public void Configure(SpriteRenderer renderer, Sprite[] stages) // Hàm truyền renderer và bộ sprite khi dựng bẫy tự động bằng code
        {
            spikeRenderer = renderer; // Gán thành phần SpriteRenderer truyền vào để đổi sprite khi chạy hoạt ảnh
            stageSprites = stages; // Lưu mảng sprite các nấc hoạt ảnh của bẫy
            SetStage(0); // Đưa bẫy về trạng thái thu chông ban đầu (nấc 0)
        }

        // Tự động tìm SpriteRenderer ở object con nếu chưa được gán trong Inspector và đưa bẫy về nấc 0.
        private void Awake()
        {
            // Tìm cả object con đang ẩn để không bỏ sót renderer nếu prefab chưa nối sẵn tham chiếu.
            if (spikeRenderer == null)
                spikeRenderer = GetComponentInChildren<SpriteRenderer>(true);
            // Đảm bảo ban đầu bẫy luôn ở trạng thái thu gọn dưới sàn.
            SetStage(0);
        }

        // Cập nhật hình ảnh chông sang đúng chỉ số nấc được yêu cầu (kẹp trong biên hợp lệ).
        public void SetStage(int stageIndex)
        {
            // Nếu chưa có bộ sprite nào thì không thể đổi hình, thoát sớm.
            if (stageSprites == null || stageSprites.Length == 0)
                return;

            // Kẹp chỉ số vào khoảng [0, số phần tử - 1] để tránh lỗi vượt biên mảng.
            currentStage = Mathf.Clamp(stageIndex, 0, stageSprites.Length - 1);
            // Chỉ đổi sprite khi có cả SpriteRenderer lẫn sprite tại nấc hiện tại.
            if (spikeRenderer != null && stageSprites[currentStage] != null)
            {
                spikeRenderer.sprite = stageSprites[currentStage];
            }
        }

        // Kích hoạt chuỗi hoạt ảnh chông nhô lên, giữ một khoảng thời gian rồi thụt xuống lại.
        public void PlayTriggerSequence(float holdExtendedSeconds = 0.6f)
        {
            // Phát hiệu ứng âm thanh bẫy chông khi đang trong Play Mode.
            if (Application.isPlaying)
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Hazard_SpikeTrap);
            // Không có sprite nào thì dừng sớm để tránh lỗi.
            if (stageSprites == null || stageSprites.Length == 0)
                return;

            // Nếu đang ở Edit Mode hoặc object chưa active thì nhảy thẳng sang nấc nhô cao nhất thay vì chạy coroutine.
            if (!Application.isPlaying || !gameObject.activeInHierarchy)
            {
                SetStage(stageSprites.Length - 1);
                return;
            }

            // Dừng coroutine cũ nếu bẫy đang chạy dở để tránh hai hoạt ảnh ghi đè lẫn nhau.
            if (animCoroutine != null)
                StopCoroutine(animCoroutine);
            // Bắt đầu chạy chuỗi hoạt ảnh mới và lưu tham chiếu coroutine.
            animCoroutine = StartCoroutine(AnimateSpikesRoutine(holdExtendedSeconds));
        }

        // Coroutine chạy lần lượt các nấc chông nhô lên, giữ nguyên rồi thu dần xuống sàn.
        private IEnumerator AnimateSpikesRoutine(float holdSeconds)
        {
            // Giai đoạn 1: chạy tiến từ nấc 0 lên nấc cao nhất để chông đâm lên.
            for (int i = 0; i < stageSprites.Length; i++)
            {
                SetStage(i);
                // Chờ theo thời lượng mỗi nấc trước khi chuyển khung hình kế tiếp.
                yield return new WaitForSeconds(stageStepDuration);
            }

            // Giai đoạn 2: giữ nguyên chông ở trạng thái nhô tối đa trong khoảng holdSeconds.
            if (holdSeconds > 0f)
                yield return new WaitForSeconds(holdSeconds);

            // Giai đoạn 3: chạy lùi từ nấc kế cuối về 0 để thu chông về dưới sàn.
            for (int i = stageSprites.Length - 2; i >= 0; i--)
            {
                SetStage(i);
                // Chờ giữa từng khung hình khi chông thụt xuống.
                yield return new WaitForSeconds(stageStepDuration);
            }

            // Xóa tham chiếu coroutine khi hoạt ảnh đã kết thúc hoàn toàn.
            animCoroutine = null;
        }
    }
}
