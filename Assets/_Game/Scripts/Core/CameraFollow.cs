using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float smoothSpeed = 8f;
    [SerializeField] private float zoomSmoothSpeed = 6f;
    [SerializeField] private float defaultOrthoSize = 8f;

    private Camera cachedCamera;
    private bool previewFocusActive = false;
    private Vector3 previewFocusCenter = Vector3.zero;
    private float previewRoomWeight = 0.75f;
    private float targetOrthoSize = 8f;

    private float shakeTimer = 0f;
    private float shakeDuration = 0f;
    private float shakeMagnitude = 0f;
    private Vector3 activeShakeOffset = Vector3.zero;

    public bool IsShaking => shakeTimer > 0f;
    public bool IsPreviewFocusActive => previewFocusActive;
    public float CurrentTargetOrthoSize => targetOrthoSize;

    private void Awake()
    {
        cachedCamera = GetComponent<Camera>();
        if (cachedCamera != null && cachedCamera.orthographic && cachedCamera.orthographicSize > 0.1f)
        {
            defaultOrthoSize = cachedCamera.orthographicSize;
        }
        targetOrthoSize = defaultOrthoSize;
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
    }

    /// <summary>
    /// Smoothly blends camera focus toward a preview room (default 75% room center + 25% player)
    /// and smoothly zooms out so both the full 14x14m preview room and exploring player remain clearly visible.
    /// </summary>
    public void SetPreviewFocus(Vector3 previewRoomCenter, float previewOrthoSize = 10.0f, float roomWeight = 0.75f)
    {
        previewFocusActive = true;
        previewFocusCenter = previewRoomCenter;
        previewRoomWeight = Mathf.Clamp01(roomWeight);
        targetOrthoSize = Mathf.Max(defaultOrthoSize, previewOrthoSize);
    }

    /// <summary>
    /// Smoothly returns camera focus to the player and restores default orthographic size.
    /// </summary>
    public void ClearPreviewFocus()
    {
        previewFocusActive = false;
        targetOrthoSize = defaultOrthoSize;
    }

    public Vector3 ComputeDesiredPosition()
    {
        if (previewFocusActive)
        {
            Vector3 blended = target != null
                ? Vector3.Lerp(target.position, previewFocusCenter, previewRoomWeight)
                : previewFocusCenter;
            return new Vector3(blended.x, blended.y, transform.position.z);
        }

        if (target != null)
        {
            return new Vector3(target.position.x, target.position.y, transform.position.z);
        }

        return transform.position;
    }

    public void TriggerShake(float duration = 0.25f, float magnitude = 0.25f)
    {
        if (duration <= 0f || magnitude <= 0f)
            return;

        shakeDuration = Mathf.Max(shakeDuration, duration);
        shakeTimer = Mathf.Max(shakeTimer, duration);
        shakeMagnitude = Mathf.Max(shakeMagnitude, magnitude);
    }

    private void LateUpdate()
    {
        if (activeShakeOffset != Vector3.zero)
        {
            transform.position -= activeShakeOffset;
            activeShakeOffset = Vector3.zero;
        }

        if (target != null || previewFocusActive)
        {
            Vector3 targetPosition = ComputeDesiredPosition();

            transform.position = Vector3.Lerp(
                transform.position,
                targetPosition,
                Mathf.Clamp01(smoothSpeed * Time.deltaTime)
            );
        }

        if (cachedCamera == null)
            cachedCamera = GetComponent<Camera>();

        if (cachedCamera != null && cachedCamera.orthographic)
        {
            cachedCamera.orthographicSize = Mathf.Lerp(
                cachedCamera.orthographicSize,
                targetOrthoSize,
                Mathf.Clamp01(zoomSmoothSpeed * Time.deltaTime)
            );
        }

        if (shakeTimer > 0f)
        {
            shakeTimer = Mathf.Max(0f, shakeTimer - Time.deltaTime);
            float damper = shakeDuration > 0f ? (shakeTimer / shakeDuration) : 0f;
            Vector2 rnd = Random.insideUnitCircle * (shakeMagnitude * damper);
            activeShakeOffset = new Vector3(rnd.x, rnd.y, 0f);
            transform.position += activeShakeOffset;

            if (shakeTimer <= 0f)
            {
                shakeDuration = 0f;
                shakeMagnitude = 0f;
            }
        }
    }
}