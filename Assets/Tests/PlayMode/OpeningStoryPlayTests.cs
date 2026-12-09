using System;
using System.Collections;
using System.IO;
using System.Linq;
using DollShop.Core;
using DollShop.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace DollShop.PlayTests
{
    public sealed class OpeningStoryPlayTests
    {
        [UnitySetUp] public IEnumerator Setup()
        {
            if(GameFlowController.Instance!=null)Object.Destroy(GameFlowController.Instance.gameObject);yield return null;
            SaveSystem.UseDirectory(Path.GetFullPath(Path.Combine(Application.dataPath,"../Logs/OpeningStoryPlaySaves",Guid.NewGuid().ToString("N"))));SaveSystem.NewGame();
            yield return SceneManager.LoadSceneAsync("Title");yield return null;yield return null;
        }
        [UnityTearDown] public IEnumerator Cleanup(){if(GameFlowController.Instance!=null)Object.Destroy(GameFlowController.Instance.gameObject);yield return null;}
        private static IEnumerator WaitScene(string name)
        {
            float end=Time.realtimeSinceStartup+25;while((SceneManager.GetActiveScene().name!=name || GameFlowController.Instance.IsLoading) && Time.realtimeSinceStartup<end)yield return null;
            yield return null;Assert.AreEqual(name,SceneManager.GetActiveScene().name);Assert.IsFalse(GameFlowController.Instance.IsLoading);
        }
        private static IEnumerator Capture(string name)
        {
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)yield break;
            var canvas=GameObject.Find("NightShiftCanvas").GetComponent<Canvas>();var camera=Camera.main;var oldTarget=camera.targetTexture;var oldActive=RenderTexture.active;
            var target=new RenderTexture(1920,1080,24);var pixels=new Texture2D(1920,1080,TextureFormat.RGB24,false);target.Create();
            try {
                camera.targetTexture=target;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;
                yield return null;Canvas.ForceUpdateCanvases();RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});
                RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,1920,1080),0,0);pixels.Apply();var dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../Logs/OpeningStoryScreens"));Directory.CreateDirectory(dir);File.WriteAllBytes(Path.Combine(dir,name+".png"),pixels.EncodeToPNG());
            } finally {RenderTexture.active=oldActive;canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.worldCamera=null;camera.targetTexture=oldTarget;target.Release();Object.Destroy(target);Object.Destroy(pixels);}
        }
        [UnityTest] public IEnumerator NewGameReachesDayThreeNightWithWhiteArtAndRealButtonRepair()
        {
            var flow=GameFlowController.Instance;flow.StartNewGame();yield return WaitScene("Day01");var shop=flow.Shop;
            Assert.AreEqual("D1_INTRO",shop.Session.Story.Scene.id);Assert.IsNull(shop.OpeningPlayer.Artwork.sprite);Assert.AreEqual(Color.white,shop.OpeningPlayer.Artwork.color);
            yield return Capture("day1-white-room");yield return OpeningStoryTestDriver.BeginWork(shop);yield return OpeningStoryTestDriver.Drain(shop);
            Assert.AreEqual(CampaignDayPhase.Complete,shop.Session.Progress.phase);flow.AdvanceDay();yield return WaitScene("Day02");shop=flow.Shop;
            yield return OpeningStoryTestDriver.BeginWork(shop);yield return OpeningStoryTestDriver.Drain(shop);
            Assert.IsTrue(shop.Session.MandatoryOrder);Assert.IsFalse(shop.Session.Reject());Assert.IsNull(GameObject.Find("Reject"));
            Assert.IsTrue(shop.Session.Accept());Assert.IsTrue(shop.Session.PrepareStep(shop.Session.Current.Id,shop.Session.RepairStep));yield return null;
            Assert.AreEqual(RepairAction.Button,shop.Session.CurrentRepairAction);yield return SurfaceRepairTestDriver.CompleteCurrentStep(shop);
            yield return OpeningStoryTestDriver.Drain(shop);shop.Session.Move(RoomId.SHOWROOM);Assert.IsTrue(shop.Session.Place(0));yield return OpeningStoryTestDriver.Drain(shop);
            while(shop.Session.Current!=null){shop.Session.Move(RoomId.WORKSHOP);Assert.IsTrue(shop.Session.Reject());yield return OpeningStoryTestDriver.Drain(shop);}
            Assert.AreEqual(CampaignDayPhase.Complete,shop.Session.Progress.phase);Assert.Greater(GameState.Gold,0);flow.AdvanceDay();yield return WaitScene("Day03");shop=flow.Shop;
            yield return OpeningStoryTestDriver.BeginWork(shop);Assert.IsTrue(shop.Session.Accept());yield return OpeningStoryTestDriver.Drain(shop,n=>n.id=="pain_voice"?1:0);
            while(shop.Session.Phase==ShiftPhase.Repair){if(shop.Session.CurrentRepairAction==RepairAction.Prepare)shop.Session.PrepareStep(shop.Session.Current.Id,shop.Session.RepairStep);else shop.Session.CompleteRepairStep(shop.Session.Current.Id,shop.Session.RepairStep,100);}
            yield return OpeningStoryTestDriver.Drain(shop);shop.Session.Move(RoomId.SHOWROOM);Assert.IsTrue(shop.Session.Place(0));yield return OpeningStoryTestDriver.Drain(shop);
            while(shop.Session.Current!=null){shop.Session.Move(RoomId.WORKSHOP);shop.Session.Reject();yield return OpeningStoryTestDriver.Drain(shop);}
            Assert.AreEqual(CampaignDayPhase.Complete,shop.Session.Progress.phase);Assert.Contains("D3_NIGHT",shop.Session.Progress.story.completed);
            Assert.AreEqual(true,shop.Session.Spec.State.campaign.Get("FLAG_STORY_SHARED_PAIN"));Assert.AreEqual(0,GameState.Persistent.ClearCount);LogAssert.NoUnexpectedReceived();
        }
        [UnityTest] public IEnumerator MidChoiceContinueAndRetryKeepTheCorrectBoundary()
        {
            yield return SceneManager.LoadSceneAsync("Day02");yield return null;yield return null;var flow=GameFlowController.Instance;var shop=flow.Shop;
            yield return OpeningStoryTestDriver.BeginWork(shop);yield return OpeningStoryTestDriver.Drain(shop,null,"thread_length");yield return Capture("day2-white-choice");
            flow.ReturnToTitle();yield return WaitScene("Title");flow.ContinueGame();yield return WaitScene("Day02");shop=flow.Shop;
            Assert.AreEqual("thread_length",shop.Session.Story.Node.id);yield return OpeningStoryTestDriver.Drain(shop,n=>n.id=="thread_length"?1:0);
            Assert.AreEqual(true,shop.Session.Spec.State.campaign.Get("FLAG_STORY_WRIST_TINGLE"));flow.RestartShift();yield return WaitScene("Day02");shop=flow.Shop;
            Assert.AreEqual(false,shop.Session.Spec.State.campaign.Get("FLAG_STORY_WRIST_TINGLE"));Assert.AreEqual(100,shop.Session.Sanity);
            Assert.AreEqual(CampaignDayPhase.Working,shop.Session.Progress.phase);Assert.AreEqual("D2_BUNNY",shop.Session.Story.Scene.id);LogAssert.NoUnexpectedReceived();
        }
        [UnityTest] public IEnumerator RejectedDayThreeEvidenceIsReadableWithoutChangingJudgments()
        {
            yield return SceneManager.LoadSceneAsync("Day03");yield return null;yield return null;var shop=GameFlowController.Instance.Shop;
            yield return OpeningStoryTestDriver.BeginWork(shop);Assert.IsTrue(shop.Session.Reject());yield return OpeningStoryTestDriver.Drain(shop);
            Assert.IsTrue(shop.Session.Spec.State.campaign.evidenceRecords.Any(r=>r.sourceId=="PAIN_LOCATION"));int before=shop.Session.Spec.State.ruleHistory.appliedEvents.Count;
            shop.OpenStoryRecords();yield return null;float clock=shop.Session.Elapsed;shop.Session.Advance(100);Assert.AreEqual(clock,shop.Session.Elapsed);
            yield return Capture("day3-white-records");OpeningStoryTestDriver.Click("CloseStoryRecords");Assert.AreEqual(before,shop.Session.Spec.State.ruleHistory.appliedEvents.Count);LogAssert.NoUnexpectedReceived();
        }
    }
}
