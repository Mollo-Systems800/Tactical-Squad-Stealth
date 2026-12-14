using BlackoutProtocol.AI;
using UnityEngine;

namespace BlackoutProtocol.Tests
{
    internal static class SandboxFixture
    {
        public static void IsolatePatrol(bool keepWest, bool keepSecurity = false)
        {
            var security = GameObject.Find("D10_Security");
            if (!keepSecurity && security != null) security.SetActive(false);
            foreach (var guard in Object.FindObjectsByType<GuardController>(FindObjectsSortMode.None))
                if (!keepWest || guard.Vision.SensorId != 2) guard.gameObject.SetActive(false);
        }
    }
}
