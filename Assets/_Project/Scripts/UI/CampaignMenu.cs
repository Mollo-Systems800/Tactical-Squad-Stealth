using BlackoutProtocol.Core;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BlackoutProtocol.UI
{
    public sealed class CampaignMenu : MonoBehaviour
    {
        [SerializeField] private Button previous, next;
        [SerializeField] private TMP_Text title, briefing;
        [SerializeField] private Image missionArtwork;
        [SerializeField] private Sprite[] missionArtworks;
        [SerializeField] private ScrollRect detailScroll;
        [SerializeField] private RectTransform detailContent;
        private void OnEnable() { previous.onClick.AddListener(Previous); next.onClick.AddListener(Next); Refresh(); }
        private void OnDisable() { previous.onClick.RemoveListener(Previous); next.onClick.RemoveListener(Next); }
        private void Previous() { CampaignSession.Select(CampaignSession.Selected - 1); Refresh(); }
        private void Next() { CampaignSession.Select(CampaignSession.Selected + 1); Refresh(); }
        private void Refresh()
        {
            CampaignCatalog catalog = CampaignSession.Catalog;
            if (catalog == null || !catalog.IsValid) { title.text = "Campaña no disponible"; previous.interactable = next.interactable = false; return; }
            int index = CampaignSession.Selected;
            title.text = $"NIVEL {index + 1}/{catalog.Count} · {catalog.Title(index)}";
            if (missionArtwork != null && missionArtworks != null && index < missionArtworks.Length)
                missionArtwork.sprite = missionArtworks[index];
            var content = new StringBuilder(768);
            content.Append(catalog.Briefing(index));
            content.Append("\n\nPLAN TÁCTICO\n").Append(catalog.Plan(index));
            content.Append("\n\nOBJETIVOS\n").Append(catalog.PrimaryObjectives(index));
            content.Append("\n\nÓRDENES DE ESCUADRA");
            content.Append("\nALPHA · ").Append(catalog.AlphaOrders(index));
            content.Append("\nBRAVO · ").Append(catalog.BravoOrders(index));
            content.Append("\nCHARLIE · ").Append(catalog.CharlieOrders(index));
            content.Append(index >= CampaignSession.Unlocked
                ? "\n\nBLOQUEADO · Completa el nivel anterior para iniciar esta operación."
                : "\n\nDISPONIBLE");
            briefing.text = content.ToString();
            if (detailScroll != null && detailContent != null)
            {
                Canvas.ForceUpdateCanvases();
                float width = Mathf.Max(120f, detailContent.rect.width);
                float preferredHeight = briefing.GetPreferredValues(briefing.text, width, 4000f).y;
                detailContent.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
                    Mathf.Max(detailScroll.viewport.rect.height, preferredHeight + 12f));
                detailScroll.verticalNormalizedPosition = 1f;
            }
            previous.interactable = index > 0; next.interactable = index + 1 < catalog.Count;
        }
    }
}
