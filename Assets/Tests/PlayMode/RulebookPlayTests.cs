using TMPro;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using DollShop.Core;
using DollShop.Core.Spec;
using DollShop.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace DollShop.PlayTests
{
    public sealed class RulebookPlayTests
    {
        private static Button Button(string name)=>GameObject.Find(name).GetComponent<Button>();
        [UnitySetUp] public IEnumerator Setup()
        {
            if(GameFlowController.Instance!=null)Object.Destroy(GameFlowController.Instance.gameObject);
            yield return null;
            SaveSystem.UseDirectory(Path.GetFullPath(Path.Combine(Application.dataPath,"../Logs/RulebookSaves",Guid.NewGuid().ToString("N")))); SaveSystem.NewGame();
            Screen.SetResolution(1920,1080,false); yield return SceneManager.LoadSceneAsync("Day01"); yield return null; yield return null;
            yield return OpeningStoryTestDriver.Drain(GameFlowController.Instance.Shop);
        }
        [UnityTearDown] public IEnumerator Cleanup()
        { if(GameFlowController.Instance!=null)Object.Destroy(GameFlowController.Instance.gameObject); yield return null; }
        private static void ReadAll(RulebookPanel book)
        { for(int i=book.PageIndex;i<book.PageCount;i++){book.Scroll.verticalNormalizedPosition=0;book.Turn(1);} }
        private static void Click(string name)
        {
            var button=Button(name); Assert.IsTrue(button.IsInteractable(),name); Canvas.ForceUpdateCanvases();
            var rect=button.GetComponent<RectTransform>(); var point=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
            var data=new PointerEventData(EventSystem.current){position=point,button=PointerEventData.InputButton.Left};
            var hits=new List<RaycastResult>(); EventSystem.current.RaycastAll(data,hits); Assert.IsNotEmpty(hits);
            Assert.AreSame(button.gameObject,ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject),name+" is covered");
            ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,data,ExecuteEvents.pointerClickHandler);
        }
        private static IEnumerator Capture(string name)
        {
            if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)yield break;
            string file=Path.GetFullPath(Path.Combine(Application.dataPath,"../Logs/RulebookScreens/"+name+".png"));
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            var canvas=GameObject.Find("NightShiftCanvas").GetComponent<Canvas>(); var camera=Camera.main;
            var oldTarget=camera.targetTexture; var oldActive=RenderTexture.active;
            var target=new RenderTexture(1920,1080,24); var pixels=new Texture2D(1920,1080,TextureFormat.RGB24,false); target.Create();
            try {
                camera.targetTexture=target; canvas.renderMode=RenderMode.ScreenSpaceCamera; canvas.worldCamera=camera; canvas.planeDistance=1;
                yield return null; Canvas.ForceUpdateCanvases();
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera,new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest { destination=target });
                RenderTexture.active=target; pixels.ReadPixels(new Rect(0,0,1920,1080),0,0); pixels.Apply(); File.WriteAllBytes(file,pixels.EncodeToPNG());
            } finally {
                RenderTexture.active=oldActive; canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.worldCamera=null;
                camera.targetTexture=oldTarget; target.Release(); Object.Destroy(target); Object.Destroy(pixels);
            }
            yield return null;
        }
        [UnityTest] public IEnumerator DayOneRequiresReadingAndExplicitConfirmAndCanReopenAfterCancel()
        {
            var shop=GameFlowController.Instance.Shop; shop.ContinueCampaignProgress(); shop.ContinueCampaignProgress();
            var book=shop.Rulebook; yield return Capture("stage3-day1"); Assert.AreEqual(3,book.PageCount); Assert.IsFalse(book.CanConfirm); book.Confirm();
            Assert.AreEqual(CampaignDayPhase.Manual,shop.Session.Progress.phase); Assert.AreEqual(false,shop.Session.Spec.State.campaign.Get("FLAG_MANUAL_CONFIRMED"));
            Click("RulebookClose"); Assert.IsFalse(book.gameObject.activeSelf); Assert.IsFalse(book.AllRead);
            shop.ContinueCampaignProgress(); ReadAll(book); Assert.IsTrue(book.CanConfirm);
            Click("RulebookConfirm"); Assert.AreEqual(CampaignDayPhase.Working,shop.Session.Progress.phase);
            Assert.AreEqual(true,shop.Session.Spec.State.campaign.Get("FLAG_MANUAL_CONFIRMED")); Assert.IsTrue(SaveSystem.HasDayStart);
            LogAssert.NoUnexpectedReceived(); yield return null;
        }
        [UnityTest] public IEnumerator ReadingPausesAllWorkClocksAndDoesNotReleaseAnOuterStoryLock()
        {
            yield return SceneManager.LoadSceneAsync("Day03"); yield return null; yield return null;
            var shop=GameFlowController.Instance.Shop; yield return OpeningStoryTestDriver.Drain(shop); shop.ContinueCampaignProgress(); ReadAll(shop.Rulebook); shop.Rulebook.Confirm();
            var session=shop.Session; var outer=session.ClockLocks.Acquire(); float elapsed=session.Elapsed,sanity=session.Sanity,minute=session.SpecMinute;
            shop.OpenRulebook(); ReadAll(shop.Rulebook); yield return Capture("stage3-note"); session.Advance(100); yield return new WaitForSecondsRealtime(.15f);
            Assert.AreEqual(elapsed,session.Elapsed); Assert.AreEqual(sanity,session.Sanity); Assert.AreEqual(minute,session.SpecMinute);
            Click("RulebookClose"); Assert.IsTrue(session.ClockLocked); session.Advance(1); Assert.AreEqual(elapsed,session.Elapsed);
            outer.Dispose(); session.Advance(.2f); Assert.Greater(session.Elapsed,elapsed);
            // The existing note animation and its request/evidence screens share a reading lock.
            Click("OpenBookNote"); float noteTime=session.Elapsed; session.Advance(10); Assert.AreEqual(noteTime,session.Elapsed);
            GameFlowController.Instance.Back(); Assert.IsFalse(session.ClockLocked);
            Click("OpenJournal"); yield return null; Click("JournalCluesTab"); float evidenceTime=session.Elapsed; session.Advance(10); Assert.AreEqual(evidenceTime,session.Elapsed);
            Click("CloseJournal"); Assert.IsFalse(session.ClockLocked); LogAssert.NoUnexpectedReceived();
        }
        [UnityTest] public IEnumerator LongRuleNeedsBottomScrollAndUsesIdenticalStyleForBodyAndNote()
        {
            var shop=GameFlowController.Instance.Shop; var db=GameSpecDatabase.Load(); var original=db.rules[0].text;
            var rule=Array.Find(db.rules,r=>r.id=="R_D1_01"); original=rule.text;
            try {
                rule.text=string.Join("\n",new string[60]).Replace("\n","긴 문구는 끝까지 표시되어야 합니다.\n");
                shop.ContinueCampaignProgress(); shop.ContinueCampaignProgress(); var book=shop.Rulebook;
                Assert.AreEqual(rule.text,book.CurrentText); Assert.Greater(book.Scroll.content.rect.height,book.Scroll.viewport.rect.height);
                book.Turn(1); book.Turn(1); book.Turn(-2); Assert.IsFalse(book.CanConfirm,"Unread long text must block confirmation even after visiting every page.");
                book.Scroll.verticalNormalizedPosition=0; book.Turn(1); book.Turn(-1); Assert.IsTrue(book.AllRead);
                yield return Capture("stage3-long-rule");
                var text=GameObject.Find("RulebookBody").GetComponent<TextMeshProUGUI>(); Assert.IsFalse(text.richText);
                Assert.Greater(text.preferredHeight,book.Scroll.viewport.rect.height); text.ForceMeshUpdate(); Assert.Greater(text.textInfo.characterCount,1);
                Assert.Greater(book.Scroll.viewport.rect.width,400,"Layout width is measured in the 1920x1080 reference canvas, independently of the Editor Game view zoom.");
                Assert.IsTrue(book.CanConfirm);
            } finally { rule.text=original; }
            LogAssert.NoUnexpectedReceived(); yield return null;
        }
    }
}
