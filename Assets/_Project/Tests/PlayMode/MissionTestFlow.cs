using BlackoutProtocol.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BlackoutProtocol.Tests
{
    internal static class MissionTestFlow
    {
        internal static void ContinueFromBriefing()
        {
            MissionBriefingOverlay overlay = Object.FindAnyObjectByType<MissionBriefingOverlay>();
            if (overlay == null) return;
            Assert.That(overlay.gameObject.activeInHierarchy, Is.True);
            Assert.That(Time.timeScale, Is.Zero, "Mission must remain paused until briefing confirmation.");

            Button skip = FindButton("SkipBriefingAnimation");
            skip.onClick.Invoke();
            Button begin = FindButton("BeginMission");
            Assert.That(begin.interactable, Is.True, "Skipping the reveal must preserve mission instructions and enable launch.");
            begin.onClick.Invoke();

            Assert.That(overlay.gameObject.activeSelf, Is.False);
            Assert.That(Time.timeScale, Is.GreaterThan(0f));
        }

        internal static Button FindButton(string name)
        {
            foreach (Button button in Object.FindObjectsByType<Button>())
                if (button.name == name) return button;
            throw new System.InvalidOperationException("Missing briefing button " + name + ".");
        }
    }
}
