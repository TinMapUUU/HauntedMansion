using System;
using UnityEngine;

namespace HauntedMansion.Tests
{
    public static class HauntedMansionTestRunner
    {
        public static void Run()
        {
            Debug.Log("==========================================================");
            Debug.Log("[CLI TEST RUNNER] Starting Haunted Mansion Verification...");
            Debug.Log("==========================================================");

            GameObject testHost = new GameObject("TestHost");
            HauntedMansionUnitTests unitTests = testHost.AddComponent<HauntedMansionUnitTests>();
            unitTests.RunAllTests();

            Debug.Log("[CLI TEST RUNNER] Verification finished. Exiting batchmode.");
        }
    }
}
