using System;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace HauntedMansion.Tests
{
    public static class HauntedMansionTestRunner
    {
#if UNITY_EDITOR
        [MenuItem("Tools/Haunted Mansion/Run All Tests")]
#endif
        public static void Run()
        {
            Debug.Log("==========================================================");
            Debug.Log("[CLI TEST RUNNER] Starting Haunted Mansion Verification...");
            Debug.Log("==========================================================");

            GameObject testHost = new GameObject("TestHost");
            HauntedMansionUnitTests unitTests = testHost.AddComponent<HauntedMansionUnitTests>();
            unitTests.RunAllTests();

#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                UnityEngine.Object.DestroyImmediate(testHost);
            }
#endif
            Debug.Log("[CLI TEST RUNNER] Verification finished.");
        }
    }
}
