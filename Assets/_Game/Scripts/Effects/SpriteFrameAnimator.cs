using UnityEngine;

namespace HauntedMansion.Effects
{
    /// <summary>
    /// Lightweight frame-by-frame SpriteRenderer animator with optional gentle vertical bobbing.
    /// Used for torches, braziers, candles, spectral scholar, fountain water ripples, floating void crystals/rocks,
    /// and one-shot animations (chests, levers, portal doors, spike traps).
    /// </summary>
    public class SpriteFrameAnimator : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer targetRenderer;
        [SerializeField] private Sprite[] frames;
        [SerializeField] private float framesPerSecond = 8f;
        [SerializeField] private bool loop = true;
        [SerializeField] private bool playOnEnable = true;
        [SerializeField] private bool randomizeStartOffset = true;

        [Header("Optional Floating Bob")]
        [SerializeField] private bool enableBob = false;
        [SerializeField] private float bobAmplitude = 0.08f;
        [SerializeField] private float bobSpeed = 2.0f;

        private float timer;
        private int currentFrame;
        private bool isPlaying;
        private Vector3 baseLocalPos;
        private bool basePosCaptured;
        private float bobPhase;

        public Sprite[] Frames => frames;
        public int CurrentFrame => currentFrame;
        public bool IsPlaying => isPlaying;

        private void Awake()
        {
            if (targetRenderer == null)
                targetRenderer = GetComponent<SpriteRenderer>();

            CaptureBasePos();
            bobPhase = randomizeStartOffset ? Random.Range(0f, Mathf.PI * 2f) : 0f;
            if (frames != null && frames.Length > 0)
            {
                currentFrame = randomizeStartOffset && loop ? Random.Range(0, frames.Length) : 0;
                ApplyCurrentFrame();
            }
        }

        private void OnEnable()
        {
            CaptureBasePos();
            if (playOnEnable && frames != null && frames.Length > 0)
            {
                isPlaying = true;
            }
        }

        private void CaptureBasePos()
        {
            if (!basePosCaptured)
            {
                baseLocalPos = transform.localPosition;
                basePosCaptured = true;
            }
        }

        public void Configure(
            Sprite[] spriteFrames,
            float fps = 8f,
            bool shouldLoop = true,
            bool autoPlay = true,
            bool randomOffset = true,
            SpriteRenderer rendererOverride = null)
        {
            if (rendererOverride != null)
                targetRenderer = rendererOverride;
            else if (targetRenderer == null)
                targetRenderer = GetComponent<SpriteRenderer>();

            frames = spriteFrames;
            framesPerSecond = Mathf.Max(0.5f, fps);
            loop = shouldLoop;
            playOnEnable = autoPlay;
            randomizeStartOffset = randomOffset;
            currentFrame = 0;
            timer = 0f;
            isPlaying = autoPlay && frames != null && frames.Length > 0;
            ApplyCurrentFrame();
        }

        public void ConfigureBob(bool enabled, float amplitude = 0.08f, float speed = 2.0f)
        {
            enableBob = enabled;
            bobAmplitude = amplitude;
            bobSpeed = speed;
            CaptureBasePos();
        }

        public void PlayFromStart(bool shouldLoop = false)
        {
            loop = shouldLoop;
            currentFrame = 0;
            timer = 0f;
            isPlaying = frames != null && frames.Length > 0;
            ApplyCurrentFrame();
        }

        public void SetFrame(int frameIndex)
        {
            if (frames == null || frames.Length == 0)
                return;

            isPlaying = false;
            currentFrame = Mathf.Clamp(frameIndex, 0, frames.Length - 1);
            ApplyCurrentFrame();
        }

        private void Update()
        {
            if (enableBob)
            {
                CaptureBasePos();
                float offsetY = Mathf.Sin(Time.time * bobSpeed + bobPhase) * bobAmplitude;
                transform.localPosition = baseLocalPos + new Vector3(0f, offsetY, 0f);
            }

            if (!isPlaying || frames == null || frames.Length <= 1 || framesPerSecond <= 0f)
                return;

            timer += Time.deltaTime;
            float frameDuration = 1f / framesPerSecond;
            if (timer >= frameDuration)
            {
                int steps = Mathf.FloorToInt(timer / frameDuration);
                timer -= steps * frameDuration;

                if (loop)
                {
                    currentFrame = (currentFrame + steps) % frames.Length;
                }
                else
                {
                    currentFrame = Mathf.Min(frames.Length - 1, currentFrame + steps);
                    if (currentFrame >= frames.Length - 1)
                    {
                        isPlaying = false;
                    }
                }

                ApplyCurrentFrame();
            }
        }

        private void ApplyCurrentFrame()
        {
            if (targetRenderer == null)
                targetRenderer = GetComponent<SpriteRenderer>();

            if (targetRenderer != null && frames != null && currentFrame >= 0 && currentFrame < frames.Length && frames[currentFrame] != null)
            {
                targetRenderer.sprite = frames[currentFrame];
            }
        }
    }
}
