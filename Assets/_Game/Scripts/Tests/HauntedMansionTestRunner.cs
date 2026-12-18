using System;
using System.Reflection;
using UnityEngine;

namespace HauntedMansion.Tests
{
    // Điểm vào để chạy bộ kiểm thử tự động Haunted Mansion từ CLI / batchmode.
    public static class HauntedMansionTestRunner
    {
        // Chạy thiết lập tích hợp Tuần 3 (trong Editor) rồi thực thi toàn bộ unit test.
        public static void Run()
        {
#if UNITY_EDITOR
            // Thử gọi Week3IntegrationSetup bằng reflection để tránh phụ thuộc cứng vào assembly Editor.
            try
            {
                var setupType = Type.GetType("HauntedMansion.Editor.Week3IntegrationSetup, Assembly-CSharp-Editor");
                // Nếu tìm thấy kiểu và phương thức ExecuteIntegrationSetup thì kích hoạt trước khi chạy test.
                if (setupType != null)
                {
                    var method = setupType.GetMethod("ExecuteIntegrationSetup", BindingFlags.Public | BindingFlags.Static);
                    method?.Invoke(null, null);
                }
            }
            // Bắt lỗi để quá trình kiểm thử vẫn tiếp tục ngay cả khi reflection thất bại.
            catch (Exception ex)
            {
                Debug.LogWarning("[CLI TEST RUNNER] Could not run Week3IntegrationSetup via reflection: " + ex.Message);
            }
#endif
            // In tiêu đề bắt đầu phiên kiểm thử CLI.
            Debug.Log("==========================================================");
            Debug.Log("[CLI TEST RUNNER] Starting Haunted Mansion Verification...");
            Debug.Log("==========================================================");

            // Tạo GameObject tạm, gắn HauntedMansionUnitTests và chạy toàn bộ test case.
            GameObject testHost = new GameObject("TestHost");
            HauntedMansionUnitTests unitTests = testHost.AddComponent<HauntedMansionUnitTests>();
            unitTests.RunAllTests();

            // Ghi log kết thúc trước khi batchmode thoát.
            Debug.Log("[CLI TEST RUNNER] Verification finished. Exiting batchmode.");
        }

        // Chỉ chạy bộ unit test mà không gọi thiết lập lại hay làm biến đổi asset.
        public static void RunTestsOnly()
        {
            // In tiêu đề phiên kiểm thử không thay đổi asset.
            Debug.Log("==========================================================");
            Debug.Log("[CLI TEST RUNNER] Starting Haunted Mansion Verification (No Asset Mutation)...");
            Debug.Log("==========================================================");

            // Tạo object tạm để chạy HauntedMansionUnitTests.
            GameObject testHost = new GameObject("TestHost");
            HauntedMansionUnitTests unitTests = testHost.AddComponent<HauntedMansionUnitTests>();
            unitTests.RunAllTests();

            // Báo hoàn tất quá trình xác minh.
            Debug.Log("[CLI TEST RUNNER] Verification finished. Exiting batchmode.");
        }
    }
}
