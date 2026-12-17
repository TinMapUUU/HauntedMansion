using System.Collections;
using UnityEngine;

namespace HauntedMansion.Map
{
    /// <summary>
    /// Ready-to-use 5-stage animated floor spike trap visual (from trap_animation.png).
    /// Remains inactive at Stage 0 (retracted floor grates) until triggered by a future dice-roll event.
    /// </summary>
    public class FloorSpikeTrapVisual : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer spikeRenderer;
        [SerializeField] private Sprite[] stageSprites; // 5 stages: 0 = retracted, 4 = fully extended
        [SerializeField] private float stageStepDuration = 0.07f;

        private int currentStage = 0;
        private Coroutine animCoroutine;

        public int CurrentStage => currentStage;
        public int StageCount => stageSprites != null ? stageSprites.Length : 0;

        public void Configure(SpriteRenderer renderer, Sprite[] stages)
        {
            spikeRenderer = renderer;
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
