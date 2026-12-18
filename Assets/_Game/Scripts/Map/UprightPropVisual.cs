using UnityEngine;

// Giữ cho hình ảnh đồ vật 2D luôn đứng thẳng (góc xoay Z bằng 0) ngay cả khi phòng cha bị xoay.
// Giải quyết tình trạng sprite pixel art 2.5D/top-down bị lộn ngược hoặc nằm ngang
// khi một ô phòng được xoay trong lúc đặt phòng.
[ExecuteAlways] // Thuộc tính giúp script chạy cả trong Edit Mode lẫn Play Mode để xem trước
public class UprightPropVisual : MonoBehaviour // Lớp giữ cho sprite đồ vật luôn đứng thẳng dù phòng cha bị xoay góc
{
    [SerializeField] private bool lockWorldUpright = true; // Cờ bật hoặc tắt tính năng khóa hướng thẳng đứng theo thế giới

    public bool LockWorldUpright // Thuộc tính công khai cho phép đọc hoặc bật tắt khóa thẳng đứng từ ngoài
    {
        get => lockWorldUpright; // Trả về trạng thái hiện tại của biến lockWorldUpright
        set => lockWorldUpright = value; // Cập nhật giá trị mới cho cờ khóa hướng thẳng đứng
    }

    private void LateUpdate() // Chạy sau Update mỗi khung hình để chỉnh lại góc xoay sau khi phòng xoay
    {
        if (lockWorldUpright) // Kiểm tra nếu tính năng khóa hướng thẳng đứng đang được bật
        {
            AlignUpright(); // Gọi hàm đưa góc xoay Z của đồ vật về 0 độ trong không gian thế giới
        }
    }

    // Căn chỉnh tức thì Transform hình ảnh này về hướng thẳng đứng trong không gian thế giới (Euler Z = 0).
    public void AlignUpright()
    {
        // Đọc góc xoay Euler hiện tại của đồ vật trong không gian thế giới
        Vector3 currentEuler = transform.eulerAngles;
        // Chỉ ghi lại góc xoay khi độ lệch so với 0 độ vượt ngưỡng nhỏ để tránh cập nhật thừa
        if (Mathf.Abs(Mathf.DeltaAngle(0f, currentEuler.z)) > 0.001f)
        {
            // Giữ nguyên góc xoay trục X và Y, chỉ đặt lại trục Z về 0 để đồ vật đứng thẳng
            transform.eulerAngles = new Vector3(currentEuler.x, currentEuler.y, 0f);
        }
    }
}
