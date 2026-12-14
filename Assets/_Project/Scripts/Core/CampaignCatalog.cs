using UnityEngine;

namespace BlackoutProtocol.Core
{
    [CreateAssetMenu(menuName = "Blackout Protocol/Core/Campaign")]
    public sealed class CampaignCatalog : ScriptableObject
    {
        [SerializeField] private SceneSet[] missions;
        [SerializeField] private string[] titles, briefings, plans, primaryObjectives;
        [SerializeField] private string[] alphaOrders, bravoOrders, charlieOrders;
        public int Count => missions == null ? 0 : missions.Length;
        public SceneSet Mission(int index) => index >= 0 && index < Count ? missions[index] : null;
        public string Title(int index) => titles != null && index >= 0 && index < titles.Length ? titles[index] : string.Empty;
        public string Briefing(int index) => briefings != null && index >= 0 && index < briefings.Length ? briefings[index] : string.Empty;
        public string Plan(int index) => plans != null && index >= 0 && index < plans.Length ? plans[index] : string.Empty;
        public string PrimaryObjectives(int index) => primaryObjectives != null && index >= 0 && index < primaryObjectives.Length ? primaryObjectives[index] : string.Empty;
        public string AlphaOrders(int index) => alphaOrders != null && index >= 0 && index < alphaOrders.Length ? alphaOrders[index] : string.Empty;
        public string BravoOrders(int index) => bravoOrders != null && index >= 0 && index < bravoOrders.Length ? bravoOrders[index] : string.Empty;
        public string CharlieOrders(int index) => charlieOrders != null && index >= 0 && index < charlieOrders.Length ? charlieOrders[index] : string.Empty;
        public int IndexOf(SceneSet sceneSet)
        {
            for (int i = 0; i < Count; i++) if (missions[i] == sceneSet) return i;
            return -1;
        }
        public bool IsValid => TryValidate(out _);

        public bool TryValidate(out string error)
        {
            if (Count == 0)
            {
                error = "Campaign has no missions.";
                return false;
            }
            if (!MatchesCampaignCount(titles) || !MatchesCampaignCount(briefings)
                || !MatchesCampaignCount(plans) || !MatchesCampaignCount(primaryObjectives)
                || !MatchesCampaignCount(alphaOrders) || !MatchesCampaignCount(bravoOrders)
                || !MatchesCampaignCount(charlieOrders))
            {
                error = "Campaign metadata arrays must match the mission count.";
                return false;
            }
            for (int i = 0; i < Count; i++)
            {
                if (missions[i] == null)
                {
                    error = "Campaign mission reference is missing at index " + i + ".";
                    return false;
                }
                if (string.IsNullOrWhiteSpace(titles[i]) || string.IsNullOrWhiteSpace(briefings[i])
                    || string.IsNullOrWhiteSpace(plans[i]) || string.IsNullOrWhiteSpace(primaryObjectives[i])
                    || string.IsNullOrWhiteSpace(alphaOrders[i]) || string.IsNullOrWhiteSpace(bravoOrders[i])
                    || string.IsNullOrWhiteSpace(charlieOrders[i]))
                {
                    error = "Campaign briefing data is incomplete at index " + i + ".";
                    return false;
                }
                for (int j = 0; j < i; j++)
                {
                    if (missions[j] == missions[i])
                    {
                        error = "Campaign mission reference is duplicated at index " + i + ".";
                        return false;
                    }
                }
            }
            error = string.Empty;
            return true;
        }

        private bool MatchesCampaignCount(string[] values) => values != null && values.Length == Count;
    }

    public static class CampaignSession
    {
        public const string ProgressKey = "Blackout.Campaign.Unlocked.v1";
        private static CampaignCatalog catalog;
        private static bool loaded;
        public static int Selected { get; private set; }
        public static CampaignCatalog Catalog
        {
            get
            {
                if (!loaded) { catalog = Resources.Load<CampaignCatalog>("CampaignCatalog"); loaded = true; }
                return catalog;
            }
        }
        public static int Unlocked => Catalog == null ? 1 : Mathf.Clamp(PlayerPrefs.GetInt(ProgressKey, 1), 1, Catalog.Count);
        public static SceneSet SelectedMission => Catalog == null ? null : Catalog.Mission(Selected);
        public static bool CanEnterSelected => Catalog != null && Catalog.IsValid && Selected >= 0 && Selected < Unlocked;
        public static void Select(int index) => Selected = Catalog == null || Catalog.Count == 0 ? 0 : Mathf.Clamp(index, 0, Catalog.Count - 1);
        public static void Complete(SceneSet mission)
        {
            if (Catalog == null || !Catalog.IsValid) return;
            int index = Catalog.IndexOf(mission);
            int previous = Unlocked;
            if (index < 0 || index >= previous) return;
            int unlocked = Mathf.Max(previous, Mathf.Min(Catalog.Count, index + 2));
            if (unlocked == previous) return;
            PlayerPrefs.SetInt(ProgressKey, unlocked);
            PlayerPrefs.Save();
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { catalog = null; loaded = false; Selected = 0; }
    }

    public static class TutorialSession
    {
        private static SceneSet targetMission;
        public static bool IsActiveFor(SceneSet mission) => targetMission != null && targetMission == mission;

        public static void Begin(SceneSet mission) => targetMission = mission;

        public static void MarkGameplayStarted(SceneSet mission)
        {
            if (targetMission != mission) targetMission = null;
        }

        public static void Clear(SceneSet mission)
        {
            if (targetMission == mission) targetMission = null;
        }

        public static void Cancel(SceneSet mission) => Clear(mission);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => targetMission = null;
    }
}
