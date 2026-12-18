using System;
using System.Reflection;
using UnityEngine;

namespace HauntedMansion.Tests
{
    public static class HauntedMansionTestRunner
    {
        public static void Run()
        {
#if UNITY_EDITOR
            try
            {
                var setupType = Type.GetType("HauntedMansion.Editor.Week3IntegrationSetup, Assembly-CSharp-Editor");
                if (setupType != null)
                {
                    var method = setupType.GetMethod("ExecuteIntegrationSetup", BindingFlags.Public | BindingFlags.Static);
                    method?.Invoke(null, null);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[CLI TEST RUNNER] Could not run Week3IntegrationSetup via reflection: " + ex.Message);
            }
#endif
            Debug.Log("==========================================================");
            Debug.Log("[CLI TEST RUNNER] Starting Haunted Mansion Verification...");
            Debug.Log("==========================================================");

            GameObject testHost = new GameObject("TestHost");
            HauntedMansionUnitTests unitTests = testHost.AddComponent<HauntedMansionUnitTests>();
            unitTests.RunAllTests();

            Debug.Log("[CLI TEST RUNNER] Verification finished. Exiting batchmode.");
        }

        public static void RunTestsOnly()
        {
            Debug.Log("==========================================================");
            Debug.Log("[CLI TEST RUNNER] Starting Haunted Mansion Verification (No Asset Mutation)...");
            Debug.Log("==========================================================");

            GameObject testHost = new GameObject("TestHost");
            HauntedMansionUnitTests unitTests = testHost.AddComponent<HauntedMansionUnitTests>();
            unitTests.RunAllTests();

            Debug.Log("[CLI TEST RUNNER] Verification finished. Exiting batchmode.");
        }
    }
}
