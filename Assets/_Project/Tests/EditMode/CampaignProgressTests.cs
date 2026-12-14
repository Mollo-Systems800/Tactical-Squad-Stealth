using BlackoutProtocol.Core;
using NUnit.Framework;
using UnityEngine;

namespace BlackoutProtocol.Tests
{
    public sealed class CampaignProgressTests
    {
        private bool hadProgress;
        private int progress;
        [SetUp]
        public void Save()
        {
            hadProgress=PlayerPrefs.HasKey(CampaignSession.ProgressKey);
            progress=PlayerPrefs.GetInt(CampaignSession.ProgressKey,1);
            PlayerPrefs.SetInt(CampaignSession.ProgressKey,1); CampaignSession.Select(0);
        }
        [TearDown]
        public void Restore()
        {
            if(hadProgress) PlayerPrefs.SetInt(CampaignSession.ProgressKey,progress); else PlayerPrefs.DeleteKey(CampaignSession.ProgressKey);
            PlayerPrefs.Save(); CampaignSession.Select(0);
        }
        [Test]
        public void FreshCampaignOffersOnlyOriginalMission()
        {
            CampaignCatalog catalog=CampaignSession.Catalog;
            Assert.That(catalog.IsValid,Is.True); Assert.That(catalog.Count,Is.EqualTo(10));
            Assert.That(catalog.Mission(0).name,Is.EqualTo("Mission01"));
            Assert.That(CampaignSession.CanEnterSelected,Is.True);
            CampaignSession.Select(1); Assert.That(CampaignSession.CanEnterSelected,Is.False);
        }
        [Test]
        public void LockedAndUnknownMissionsCannotSkipProgression()
        {
            var unknown=ScriptableObject.CreateInstance<SceneSet>();
            try
            {
                CampaignSession.Complete(unknown); CampaignSession.Complete(CampaignSession.Catalog.Mission(8));
                Assert.That(CampaignSession.Unlocked,Is.EqualTo(1));
                CampaignSession.Complete(CampaignSession.Catalog.Mission(0));
                Assert.That(CampaignSession.Unlocked,Is.EqualTo(2));
                CampaignSession.Complete(CampaignSession.Catalog.Mission(0));
                Assert.That(CampaignSession.Unlocked,Is.EqualTo(2));
            }
            finally { Object.DestroyImmediate(unknown); }
        }
        [Test]
        public void FullCampaignStopsAtTenAndSelectionRejectsOverflow()
        {
            for(int i=0;i<10;i++) CampaignSession.Complete(CampaignSession.Catalog.Mission(i));
            Assert.That(CampaignSession.Unlocked,Is.EqualTo(10));
            Assert.That(PlayerPrefs.GetInt(CampaignSession.ProgressKey),Is.EqualTo(10));
            CampaignSession.Select(int.MaxValue); Assert.That(CampaignSession.Selected,Is.EqualTo(9));
            CampaignSession.Select(int.MinValue); Assert.That(CampaignSession.Selected,Is.Zero);
        }
    }
}
