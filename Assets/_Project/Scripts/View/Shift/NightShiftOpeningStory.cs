using TMPro;
using System;
using System.Collections.Generic;
using System.Linq;
using DollShop.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DollShop.View
{
    public sealed partial class NightShiftController
    {
        private StorySequencePlayer openingPlayer;
        private GameObject storyRecords;
        private Transform recordList;
        private TextMeshProUGUI recordTitle,recordBody,recordMeta,recordBeforeLabel,recordAfterLabel;
        private Image recordArtwork,recordAfterArtwork;
        private Button recordRecapture;
        private IDisposable recordsClock;
        private string storyUiKey;
        public StorySequencePlayer OpeningPlayer => openingPlayer;
        private bool OpeningStoryOpen => Session?.StoryBlocksWork==true;
        private bool StoryRecordsOpen => storyRecords!=null && storyRecords.activeSelf;
        private void BuildOpeningStory()
        {
            if(Session.Story==null)return;
            var prefab=Resources.Load<GameObject>("UI/OpeningStoryPanel").GetComponentInChildren<StorySequencePlayer>(true);
            openingPlayer=Instantiate(prefab,safe,false);openingPlayer.Hide();
            BuildStoryRecords();
            var button=ui.Button("OpenStoryRecords",safe,Session.Story.Database.recordsText,.14f,.03f,.10f,.055f,OpenStoryRecords,Color.white);
            RefreshOpeningStory();
        }
        private void RefreshOpeningStory()
        {
            if(openingPlayer==null)return;
            var story=Session.Story;story.Refresh();
            if(story.Node!=null && !StoryRecordsOpen && !RulebookOpen)openingPlayer.Show(story,Session.Paused,StoryAdvanced,OpenStoryRecords);
            else openingPlayer.Hide();
            if(Session.Progress.phase==CampaignDayPhase.Complete && Session.Report.HasValue && result!=null && !result.activeSelf)ShowSettlement();
            string key=Session.Progress.scenePosition+":"+Session.Progress.phase;
            if(storyUiKey!=key) { storyUiKey=key; GameFlowController.Instance?.SaveCheckpoint(); }
        }
        private void StoryAdvanced() { RefreshOpeningStory();RefreshCampaignProgress();RefreshInteractionAvailability();GameFlowController.Instance?.SaveCheckpoint(); }
        private void BuildStoryRecords()
        {
            var db=Session.Story.Database;
            storyRecords=ui.Panel("StoryRecordsPanel",safe,0,0,1,1,Color.white).gameObject;storyRecords.GetComponent<Image>().raycastTarget=true;
            ui.Label("RecordsHeading",storyRecords.transform,db.recordHeading,.04f,.90f,.70f,.07f,32,Color.black);
            ui.Button("CloseStoryRecords",storyRecords.transform,db.recordsClose,.82f,.90f,.14f,.065f,CloseStoryRecords,Color.white);
            var viewport=ui.Panel("RecordListViewport",storyRecords.transform,.04f,.07f,.28f,.78f,Color.white);viewport.raycastTarget=true;viewport.gameObject.AddComponent<RectMask2D>();
            var content=ShopUi.Box("RecordsList",viewport.transform,0,0,1,1);content.anchorMin=new Vector2(0,1);content.anchorMax=Vector2.one;content.pivot=new Vector2(.5f,1);recordList=content;
            var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.viewport=viewport.rectTransform;scroll.content=content;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;
            recordTitle=ui.Label("RecordTitle",storyRecords.transform,"",.36f,.78f,.60f,.08f,28,Color.black);
            recordMeta=ui.Label("RecordMeta",storyRecords.transform,"",.36f,.71f,.60f,.06f,20,Color.black);
            recordArtwork=ui.Panel("RecordArtwork",storyRecords.transform,.36f,.36f,.28f,.30f,Color.white,true);
            recordAfterArtwork=ui.Panel("RecordAfterArtwork",storyRecords.transform,.67f,.36f,.28f,.30f,Color.white,true);
            recordBeforeLabel=ui.Label("RecordBeforeLabel",storyRecords.transform,"",.36f,.31f,.28f,.045f,20,Color.black);
            recordAfterLabel=ui.Label("RecordAfterLabel",storyRecords.transform,"",.67f,.31f,.28f,.045f,20,Color.black);
            recordBody=ui.Label("RecordBody",storyRecords.transform,"",.36f,.08f,.60f,.22f,26,Color.black,TextAnchor.UpperLeft);
            recordRecapture=ui.Button("RecordRecapture",storyRecords.transform,db.recaptureText,.65f,.015f,.30f,.055f,null,Color.white);recordRecapture.gameObject.SetActive(false);
            storyRecords.SetActive(false);
        }
        public void OpenStoryRecords()
        {
            if(storyRecords==null || Session.Paused)return;
            CloseStorybook();CloseRequestPresentation();CloseInspect();CloseCctv();CloseRulebook();
            recordsClock ??= Session.ClockLocks.Acquire();
            foreach(Transform child in recordList) { child.gameObject.SetActive(false);Destroy(child.gameObject); }
            var records=Session.Spec.State.campaign.evidenceRecords;
            var content=(RectTransform)recordList;content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,Mathf.Max(300,records.Count*72));
            for(int i=0;i<records.Count;i++) {
                var record=records[i];var button=ui.Button("Record_"+i,recordList,record.title,0,0,1,0,()=>ShowStoryRecord(record),Color.white);
                var rect=button.GetComponent<RectTransform>();rect.anchorMin=new Vector2(0,1);rect.anchorMax=Vector2.one;rect.pivot=new Vector2(.5f,1);rect.sizeDelta=new Vector2(0,64);rect.anchoredPosition=new Vector2(0,-i*72);
            }
            storyRecords.SetActive(true);storyRecords.transform.SetAsLastSibling();openingPlayer.Hide();
            if(records.Count>0)ShowStoryRecord(records[records.Count-1]);else {recordTitle.text=Session.Story.Database.emptyRecords;recordBody.text="";recordMeta.text="";}
            RefreshInteractionAvailability();
        }
        private void ShowStoryRecord(StoryEvidence record)
        {
            recordRecapture.gameObject.SetActive(record.sourceId=="RECEPTION_PHOTO" && Session.Current?.Id==record.orderId && Session.Phase==ShiftPhase.ReadyToPlace);
            recordRecapture.onClick.RemoveAllListeners();recordRecapture.onClick.AddListener(()=>{if(Session.Story.Recapture(record.orderId)){ShowStoryRecord(record);GameFlowController.Instance?.SaveCheckpoint();}});
            recordTitle.text=record.title;recordBody.text=record.text;
            recordMeta.text=string.Format(Session.Story.Database.recordMeta,record.day,record.orderId,(int)record.minute/60%24,(int)record.minute%60,record.view);
            recordArtwork.sprite=Resources.Load<Sprite>("StoryArt/"+record.artId);recordArtwork.color=Color.white;
            bool photo=record.sourceId.StartsWith("PHOTO_") || record.sourceId=="RECEPTION_PHOTO";
            var words=Session.Story.Database;var same=Session.Spec.State.campaign.evidenceRecords.Where(r=>r.day==record.day && r.orderId==record.orderId).ToArray();
            recordBeforeLabel.text=photo?words.photoBeforeText+" · "+(same.Any(r=>r.sourceId=="PHOTO_BEFORE")?words.photoRecorded:same.Any(r=>r.sourceId=="RECEPTION_PHOTO")?words.photoRecovered:words.photoMissing):"";
            recordAfterLabel.text=photo?words.photoAfterText+" · "+(same.Any(r=>r.sourceId=="PHOTO_AFTER")?words.photoRecorded:words.photoMissing):"";recordAfterArtwork.gameObject.SetActive(photo);
            if(photo) { recordTitle.text=Session.Story.Database.photoHeading;recordAfterArtwork.sprite=recordArtwork.sprite; }
            // TBD: game_spec 4.4장 — explicit zero review cost until the team supplies the missing value.
            Session.Spec.State.clockOffset+=Session.Story.Database.recordReviewMinutes;
        }
        public void CloseStoryRecords()
        { if(storyRecords!=null)storyRecords.SetActive(false);recordsClock?.Dispose();recordsClock=null;RefreshOpeningStory();RefreshInteractionAvailability(); }
    }
}
