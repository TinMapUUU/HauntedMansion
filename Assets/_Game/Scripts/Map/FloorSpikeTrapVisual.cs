using System.Collections;
using UnityEngine;

namespace HauntedMansion.Map
{
    /// <summary>
    /// Ready-to-use 5-stage animated floor spike trap visual (from trap_animation.png).
    /// Remains inactive at Stage 0 (retracted floor grates) until triggered by a future dice-roll event.
    /// </summary>
    public class FloorSpikeTrapVisual : MonoBehaviour // Lớp điều khiển hoạt ảnh 5 nấc nhô lên và thụt xuống của bẫy chông sàn
    {
        [SerializeField] private SpriteRenderer spikeRenderer; // SpriteRenderer dùng để hiển thị hình ảnh các mũi chông trên sàn
        [SerializeField] private Sprite[] stageSprites; // Mảng 5 sprite theo từng nấc chông: 0 là thụt xuống sàn, 4 là nhô hết cỡ
        [SerializeField] private float stageStepDuration = 0.07f; // Thời gian chuyển giữa mỗi khung hình của bẫy chông (mặc định 0.07 giây)

        private int currentStage = 0; // Chỉ số nấc hiện tại của bẫy chông, khởi đầu là 0 (đang thu xuống)
        private Coroutine animCoroutine; // Lưu Coroutine hoạt ảnh đang chạy để kịp dừng khi chuyển trạng thái mới

        public int CurrentStage => currentStage; // Thuộc tính chỉ đọc trả về nấc nhô lên hiện tại của bẫy chông
        public int StageCount => stageSprites != null ? stageSprites.Length : 0; // Trả về tổng số frame sprite của bẫy, trả 0 nếu mảng chưa được gán

        public void Configure(SpriteRenderer renderer, Sprite[] stages) // Hàm truyền renderer và bộ sprite khi dựng bẫy tự động bằng code
        {
            spikeRenderer = renderer; // Gán thành phần SpriteRenderer truyền vào để đổi sprite khi chạy hoạt ảnh
            stageSprites = stages;
            SetStage(0);
        }

        private void Awake()
        {
            if (spikeRenderer == null)
                spikeRenderer = GetComponentInChildren<SpriteRenderer>(true);
            SetStage(0);
        }

        public void SetStage(int stageIndex)
        {
            if (stageSprites == null || stageSprites.Length == 0)
                return;

            currentStage = Mathf.Clamp(stageIndex, 0, stageSprites.Length - 1);
            if (spikeRenderer != null && stageSprites[currentStage] != null)
            {
                spikeRenderer.sprite = stageSprites[currentStage];
            }
        }

        public void PlayTriggerSequence(float holdExtendedSeconds = 0.6f)
        {
            if (Application.isPlaying)
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Hazard_SpikeTrap);
            if (stageSprites == null || stageSprites.Length == 0)
                return;

            if (!Application.isPlaying || !gameObject.activeInHierarchy)
            {
                SetStage(stageSprites.Length - 1);
                return;
            }

            if (animCoroutine != null)
                StopCoroutine(animCoroutine);
            animCoroutine = StartCoroutine(AnimateSpikesRoutine(holdExtendedSeconds));
        }

        private IEnumerator AnimateSpikesRoutine(float holdSeconds)
        {
            for (int i = 0; i < stageSprites.Length; i++)
            {
                SetStage(i);
                yield return new WaitForSeconds(stageStepDuration);
            }

            if (holdSeconds > 0f)
                yield return new WaitForSeconds(holdSeconds);

            for (int i = stageSprites.Length - 2; i >= 0; i--)
            {
                SetStage(i);
                yield return new WaitForSeconds(stageStepDuration);
            }

            animCoroutine = null;
        }
    }
}
