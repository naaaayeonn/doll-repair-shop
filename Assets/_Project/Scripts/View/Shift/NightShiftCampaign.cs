using TMPro;
using System;
using DollShop.Core;
using DollShop.Core.Spec;
using UnityEngine;
using UnityEngine.UI;

namespace DollShop.View
{
    [Serializable] public sealed class CampaignFlowText
    {
        public string introTitle, introBody, arrival, manualTitle, confirm, orientation, orientationBody;
        public string outroTitle, outroBody, outro, recordTitle, recordBody, record, endingTitle, endingBody, routeRequired, endingRequired;
    }
    public sealed partial class NightShiftController
    {
        private GameObject campaignPanel;
        private Image dayCardArt;
        private TextMeshProUGUI campaignTitle, campaignBody, campaignCaption;
        private Button campaignContinue;
        private CampaignFlowText campaignText;
        public bool CampaignPresentationOpen => campaignPanel != null && campaignPanel.activeSelf;
        public string RouteRequiredMessage => campaignText.routeRequired;
        public string EndingRequiredMessage => campaignText.endingRequired;
        private void BuildCampaignProgress()
        {
            if (!Session.CampaignMode) return;
            campaignText = JsonUtility.FromJson<CampaignFlowText>(Resources.Load<TextAsset>("CampaignFlow").text);
            campaignPanel = ui.Panel("CampaignProgress", safe, 0, 0, 1, 1, new Color(.13f,.10f,.08f,.97f)).gameObject;
            campaignPanel.GetComponent<Image>().raycastTarget = true;
            dayCardArt = ui.Panel("CampaignDayCardArt", campaignPanel.transform, .23f,.755f,.54f,.185f,Color.clear);
            Stage2UiArt.ApplyPanel(dayCardArt, Stage2UiArt.Current?.DayCard, true);
            campaignTitle = ui.Label("Heading", campaignPanel.transform, "", .25f,.79f,.50f,.10f,36,ShopUi.Paper,TextAnchor.MiddleCenter);
            var viewport = ui.Panel("TextViewport", campaignPanel.transform,.12f,.22f,.76f,.55f,new Color(0,0,0,0));
            viewport.gameObject.AddComponent<RectMask2D>(); viewport.raycastTarget = true;
            var content = ShopUi.Box("Content",viewport.transform,0,0,1,1);
            content.anchorMin = new Vector2(0,1); content.anchorMax = Vector2.one; content.pivot = new Vector2(.5f,1);
            campaignBody = ui.Label("Body",content,"",0,0,1,1,21,ShopUi.Paper,TextAnchor.UpperLeft);
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport.rectTransform; scroll.content = content; scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            campaignContinue = ui.Button("Continue",campaignPanel.transform,"",.3f,.08f,.4f,.085f,ContinueCampaignProgress);
            campaignCaption = campaignContinue.GetComponentInChildren<TextMeshProUGUI>();
            RefreshCampaignProgress();
        }
        private void RefreshCampaignProgress()
        {
            if (campaignPanel == null) return;
            var phase = Session.Progress.phase;
            bool visible = !OpeningStoryOpen && !StoryRecordsOpen && !RulebookOpen && phase != CampaignDayPhase.Complete && (phase != CampaignDayPhase.Working || !Session.HasWork);
            if (Session.Report?.RestartRequired == true) visible = false;
            campaignPanel.SetActive(visible);
            if (!visible) return;
            if (!RulebookOpen) campaignPanel.transform.SetAsLastSibling(); campaignContinue.gameObject.SetActive(true);
            bool showDayCard = dayCardArt.sprite != null && phase is CampaignDayPhase.Intro or CampaignDayPhase.Working;
            dayCardArt.enabled = showDayCard;
            campaignTitle.color = showDayCard ? ShopUi.Ink : ShopUi.Paper;
            FontRole.Assign(campaignTitle, phase is CampaignDayPhase.Intro or CampaignDayPhase.Working or CampaignDayPhase.Ending
                ? FontRoleKind.Hand : FontRoleKind.Body);
            switch (phase)
            {
                case CampaignDayPhase.Intro:
                    campaignTitle.text = campaignText.introTitle; campaignBody.text = campaignText.introBody; campaignCaption.text = campaignText.arrival; break;
                case CampaignDayPhase.Manual:
                    campaignTitle.text = campaignText.manualTitle;
                    campaignBody.text = RulebookText.Load().readHint;
                    campaignCaption.text = campaignText.confirm; break;
                case CampaignDayPhase.Working:
                    campaignTitle.text = campaignText.introTitle; campaignBody.text = campaignText.orientationBody; campaignCaption.text = campaignText.orientation; break;
                case CampaignDayPhase.Outro:
                    campaignTitle.text = campaignText.outroTitle; campaignBody.text = campaignText.outroBody; campaignCaption.text = campaignText.outro; break;
                case CampaignDayPhase.NightRecord:
                    campaignTitle.text = campaignText.recordTitle; campaignBody.text = campaignText.recordBody; campaignCaption.text = campaignText.record; break;
                case CampaignDayPhase.Ending:
                    campaignTitle.text = campaignText.endingTitle; campaignBody.text = campaignText.endingBody; campaignContinue.gameObject.SetActive(false); break;
            }
            var rect = campaignBody.transform.parent.GetComponent<RectTransform>();
            Canvas.ForceUpdateCanvases(); rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(1, campaignBody.preferredHeight));
        }
        public void ContinueCampaignProgress()
        {
            if (Session == null || OpeningStoryOpen || StoryRecordsOpen || Session.Paused || !Session.CampaignMode) return;
            switch (Session.Progress.phase)
            {
                case CampaignDayPhase.Intro: Session.FinishArrival(); break;
                case CampaignDayPhase.Manual:
                    OpenRulebook(true);
                    break;
                case CampaignDayPhase.Working: if (!Session.HasWork) Session.CompleteAuthoredDay(); break;
                case CampaignDayPhase.Outro: Session.FinishOutro(); break;
                case CampaignDayPhase.NightRecord:
                    Session.FinishNightRecord(); Session.SettleCampaignMoney(); ShowSettlement(); break;
            }
            RefreshCampaignProgress(); GameFlowController.Instance?.SaveCheckpoint();
        }
        // Later authored day scenes invoke this after their mandatory event sequence finishes.
        public void CompleteCampaignStoryDay() { Session.CompleteAuthoredDay(); }
    }
}
