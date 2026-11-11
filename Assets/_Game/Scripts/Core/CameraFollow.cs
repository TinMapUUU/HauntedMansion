using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float smoothSpeed = 8f;

    private float shakeTimer = 0f;
    private float shakeDuration = 0f;
    private float shakeMagnitude = 0f;
    private Vector3 activeShakeOffset = Vector3.zero;

    public bool IsShaking => shakeTimer > 0f;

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

        if (target != null)
        {
            Vector3 targetPosition = new Vector3(
                target.position.x,
                target.position.y,
                transform.position.z
            );

            transform.position = Vector3.Lerp(
                transform.position,
                targetPosition,
                smoothSpeed * Time.deltaTime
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