using UnityEngine;

public class CameraFollow : MonoBehaviour // Lớp điều khiển camera đi theo Player mượt mà, hỗ trợ zoom và rung màn hình
{
    [SerializeField] private Transform target; // Transform mục tiêu (thường là Player) mà camera sẽ bám theo
    [SerializeField] private float smoothSpeed = 8f; // Tốc độ nội suy bám theo vị trí mục tiêu (càng lớn camera bám càng nhanh)
    [SerializeField] private float zoomSmoothSpeed = 6f; // Tốc độ chuyển đổi mượt khi thay đổi mức phóng to hoặc thu nhỏ camera
    [SerializeField] private float defaultOrthoSize = 8f; // Kích thước góc nhìn Orthographic mặc định của camera 2D (8 đơn vị)

    private Camera cachedCamera; // Biến lưu sẵn Camera để không phải gọi GetComponent lặp lại mỗi khung hình
    private bool previewFocusActive = false; // Cờ báo camera đang tạm lia sang vùng phòng mới khi xem trước đặt phòng
    private Vector3 previewFocusCenter = Vector3.zero; // Tọa độ tâm phòng đang xem trước để camera hướng nhẹ sang đó
    private float previewRoomWeight = 0.75f; // Trọng số pha trộn giữa Player và phòng preview (nghiêng 75% về phòng mới)
    private float targetOrthoSize = 8f; // Kích thước Orthographic mục tiêu mà camera đang dần thu phóng tới

    private float shakeTimer = 0f; // Bộ đếm thời gian còn lại của hiệu ứng rung camera khi trúng đòn hoặc sập bẫy
    private float shakeDuration = 0f; // Tổng thời lượng ban đầu của đợt rung màn hình để tính tỉ lệ giảm rung dần
    private float shakeMagnitude = 0f; // Biên độ rung màn hình tối đa tính theo đơn vị thế giới
    private Vector3 activeShakeOffset = Vector3.zero; // Độ lệch rung đang áp dụng ở khung hình trước để hoàn trả vị trí gốc

    // Các thuộc tính chỉ đọc cho biết camera có đang rung, đang xem trước phòng hay mức zoom mục tiêu hiện tại.
    public bool IsShaking => shakeTimer > 0f;
    public bool IsPreviewFocusActive => previewFocusActive;
    public float CurrentTargetOrthoSize => targetOrthoSize;

    // Lưu sẵn component Camera và khởi tạo kích thước Orthographic mặc định khi bắt đầu.
    private void Awake()
    {
        cachedCamera = GetComponent<Camera>();
        // Nếu camera đang dùng chế độ Orthographic hợp lệ thì ghi nhận size hiện tại làm mặc định.
        if (cachedCamera != null && cachedCamera.orthographic && cachedCamera.orthographicSize > 0.1f)
        {
            defaultOrthoSize = cachedCamera.orthographicSize;
        }
        // Đặt mức zoom mục tiêu ban đầu bằng đúng mức mặc định.
        targetOrthoSize = defaultOrthoSize;
    }

    // Gán lại mục tiêu (thường là nhân vật người chơi) mà camera sẽ bám theo.
    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
    }

    // Pha trộn mượt góc nhìn camera sang phòng đang xem trước (mặc định 75% tâm phòng + 25% người chơi)
    // đồng thời thu nhỏ camera (tăng orthoSize) để thấy rõ cả phòng mới 14x14m lẫn người chơi.
    public void SetPreviewFocus(Vector3 previewRoomCenter, float previewOrthoSize = 10.0f, float roomWeight = 0.75f)
    {
        previewFocusActive = true;
        previewFocusCenter = previewRoomCenter;
        // Giới hạn trọng số pha trộn trong khoảng [0, 1] và không zoom gần hơn mức mặc định.
        previewRoomWeight = Mathf.Clamp01(roomWeight);
        targetOrthoSize = Mathf.Max(defaultOrthoSize, previewOrthoSize);
    }

    // Trả mượt tâm camera về lại người chơi và khôi phục kích thước Orthographic mặc định.
    public void ClearPreviewFocus()
    {
        previewFocusActive = false;
        targetOrthoSize = defaultOrthoSize;
    }

    // Tính vị trí đích mà camera cần hướng tới dựa trên chế độ xem trước hoặc vị trí mục tiêu.
    public Vector3 ComputeDesiredPosition()
    {
        // Khi đang xem trước đặt phòng: nội suy giữa vị trí người chơi và tâm phòng preview theo trọng số.
        if (previewFocusActive)
        {
            Vector3 blended = target != null
                ? Vector3.Lerp(target.position, previewFocusCenter, previewRoomWeight)
                : previewFocusCenter;
            // Giữ nguyên trục Z của camera 2D để không làm mất lớp hiển thị.
            return new Vector3(blended.x, blended.y, transform.position.z);
        }

        // Chế độ bình thường: bám thẳng theo tọa độ X/Y của mục tiêu và giữ nguyên Z.
        if (target != null)
        {
            return new Vector3(target.position.x, target.position.y, transform.position.z);
        }

        // Không có mục tiêu lẫn preview: giữ nguyên vị trí camera hiện tại.
        return transform.position;
    }

    // Kích hoạt hiệu ứng rung màn hình theo thời lượng và biên độ lớn hơn giữa rung cũ và rung mới.
    public void TriggerShake(float duration = 0.25f, float magnitude = 0.25f)
    {
        // Bỏ qua yêu cầu nếu thời lượng hoặc biên độ không dương.
        if (duration <= 0f || magnitude <= 0f)
            return;

        // Dùng Mathf.Max để đợt rung nhẹ mới không làm cắt ngang đợt rung mạnh đang chạy.
        shakeDuration = Mathf.Max(shakeDuration, duration);
        shakeTimer = Mathf.Max(shakeTimer, duration);
        shakeMagnitude = Mathf.Max(shakeMagnitude, magnitude);
    }

    // Cập nhật vị trí, mức zoom và hiệu ứng rung camera ở cuối mỗi khung hình (sau khi nhân vật đã di chuyển xong).
    private void LateUpdate()
    {
        // Hoàn trả độ lệch rung của khung hình trước để camera không bị trôi dần khỏi vị trí chuẩn.
        if (activeShakeOffset != Vector3.zero)
        {
            transform.position -= activeShakeOffset;
            activeShakeOffset = Vector3.zero;
        }

        // Nếu có mục tiêu hoặc đang xem trước phòng thì nội suy mượt vị trí camera về điểm đích.
        if (target != null || previewFocusActive)
        {
            Vector3 targetPosition = ComputeDesiredPosition();

            transform.position = Vector3.Lerp(
                transform.position,
                targetPosition,
                Mathf.Clamp01(smoothSpeed * Time.deltaTime)
            );
        }

        // Dự phòng lấy lại Camera nếu biến cache chưa được gán.
        if (cachedCamera == null)
            cachedCamera = GetComponent<Camera>();

        // Nội suy mượt kích thước Orthographic về mức targetOrthoSize.
        if (cachedCamera != null && cachedCamera.orthographic)
        {
            cachedCamera.orthographicSize = Mathf.Lerp(
                cachedCamera.orthographicSize,
                targetOrthoSize,
                Mathf.Clamp01(zoomSmoothSpeed * Time.deltaTime)
            );
        }

        // Nếu còn thời gian rung thì tính độ lệch ngẫu nhiên giảm dần theo tỉ lệ thời gian còn lại.
        if (shakeTimer > 0f)
        {
            shakeTimer = Mathf.Max(0f, shakeTimer - Time.deltaTime);
            // Hệ số giảm dần từ 1 về 0 để hiệu ứng rung tắt mượt.
            float damper = shakeDuration > 0f ? (shakeTimer / shakeDuration) : 0f;
            Vector2 rnd = Random.insideUnitCircle * (shakeMagnitude * damper);
            activeShakeOffset = new Vector3(rnd.x, rnd.y, 0f);
            transform.position += activeShakeOffset;

            // Khi hết giờ rung thì đưa thông số thời lượng và biên độ về 0 để sẵn sàng cho đợt tiếp theo.
            if (shakeTimer <= 0f)
            {
                shakeDuration = 0f;
                shakeMagnitude = 0f;
            }
        }
    }
}