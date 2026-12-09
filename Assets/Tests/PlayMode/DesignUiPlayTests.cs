using TMPro;
using System.Collections;
using System.Collections.Generic;
using DollShop.Core;
using DollShop.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace DollShop.PlayTests
{
    public sealed partial class NightShiftPlayTests
    {
        [UnityTest]
        public IEnumerator DesignerArtworkKeepsLiveHudAndWorkshopControlsTouchable()
        {
            yield return SceneManager.LoadSceneAsync("Day02");
            Screen.SetResolution(1600,900,false);
            yield return null; yield return null;
            var controller=Object.FindFirstObjectByType<NightShiftController>();
            yield return OpeningStoryTestDriver.Drain(controller);
            controller.ContinueCampaignProgress();
            for(int i=0;i<controller.Rulebook.PageCount;i++) { controller.Rulebook.Scroll.verticalNormalizedPosition=0; controller.Rulebook.Turn(1); }
            controller.Rulebook.Confirm();yield return OpeningStoryTestDriver.Drain(controller);
            Assert.AreSame(DesignUiAssets.Texture(DesignUiAsset.Background),
                GameObject.Find("CottageBackdrop").GetComponent<RawImage>().texture);
            Assert.IsNotNull(DesignUiAssets.Texture(DesignUiAsset.Background),"Designer exports must be imported for this check.");

            string previousClock=GameObject.Find("Clock").GetComponent<TextMeshProUGUI>().text;
            string previousSanity=GameObject.Find("Sanity").GetComponent<TextMeshProUGUI>().text;
            controller.Session.Advance(30);
            Assert.AreNotEqual(previousClock,GameObject.Find("Clock").GetComponent<TextMeshProUGUI>().text,
                "The date artwork must retain the live game clock.");
            Assert.AreNotEqual(previousSanity,GameObject.Find("Sanity").GetComponent<TextMeshProUGUI>().text,
                "The sanity artwork must retain the live game value.");
            AssertDesignHudMatches(controller.Session);
            yield return Capture("design-ui-workshop");

            // Invoke only the first object hit by the event system, as a real pointer does.
            // Calling Button.onClick directly would miss artwork blocking these controls.
            ClickDesignButton("TurnLeft");
            yield return null;
            ClickDesignButton("CloseInspect");
            ClickDesignButton("TurnRight");
            yield return null;
            ClickDesignButton("CloseInspect");
            ClickDesignButton("ReadRequest");
            yield return null;
            Assert.IsTrue(GameObject.Find("StorybookVeil").activeInHierarchy);
            ClickDesignButton("CloseJournal");
            Assert.IsTrue(controller.Session.Current.RequestRead);
            ClickDesignButton("Inspect");
            yield return null;
            var display=GameObject.Find("DollRender");
            var target=FirstDesignHit((RectTransform)display.transform);
            Assert.AreSame(display,ExecuteEvents.GetEventHandler<IDragHandler>(target.gameObject),
                "The designer UI must not cover the model's drag surface.");
            for(int turn=0;turn<4;turn++) ClickDesignButton("InspectRotateRight");
            Assert.IsTrue(controller.Session.Current.TurnedAround);
            ClickDesignButton("CloseInspect");

            ClickDesignButton("OpenCctv");
            yield return null;
            string[] cameras={"CameraWorkshop","CameraShowroom","CameraBedroom","CameraFront"};
            RoomId[] rooms={RoomId.WORKSHOP,RoomId.SHOWROOM,RoomId.MYROOM,RoomId.FRONT};
            for(int i=0;i<cameras.Length;i++)
            {
                ClickDesignButton(cameras[i]);
                Assert.AreEqual(rooms[i],controller.Session.WatchedRoom);
            }
            yield return Capture("design-ui-cctv");
            ClickDesignButton("CloseCctv");
            Assert.IsNull(controller.Session.WatchedRoom);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator DesignerShelfHasSixSeparateTargetsAndPlacesIntoTheClickedSlot()
        {
            yield return SceneManager.LoadSceneAsync("Day02");
            Screen.SetResolution(1600,900,false);
            yield return null; yield return null;
            var controller=Object.FindFirstObjectByType<NightShiftController>();
            yield return OpeningStoryTestDriver.Drain(controller);
            controller.ContinueCampaignProgress();
            for(int i=0;i<controller.Rulebook.PageCount;i++) { controller.Rulebook.Scroll.verticalNormalizedPosition=0; controller.Rulebook.Turn(1); }
            controller.Rulebook.Confirm();yield return OpeningStoryTestDriver.Drain(controller);
            // Existing minigame tests cover repair input. Here we need a completed order
            // to prove that the new shelf hitboxes still route to the correct slot.
            Assert.IsTrue(controller.Session.Accept());
            while(controller.Session.Phase==ShiftPhase.Repair)
            {
                if(controller.Session.CurrentRepairAction==RepairAction.Prepare)
                    Assert.IsTrue(controller.Session.PrepareStep(controller.Session.Current.Id,controller.Session.RepairStep));
                else Assert.IsTrue(controller.Session.CompleteRepairStep(controller.Session.Current.Id,controller.Session.RepairStep,100));
            }
            yield return OpeningStoryTestDriver.Drain(controller);
            int repairedId=controller.Session.Current.Id;
            ClickDesignButton("NavigateSHOWROOM");
            var deadline = Time.realtimeSinceStartup + 5;
            while (Time.realtimeSinceStartup < deadline &&
                (controller.Session.Room != RoomId.SHOWROOM || GameObject.Find("ShelfSlot_0")?.GetComponent<Button>().IsInteractable() != true))
                yield return null;
            Assert.AreEqual(RoomId.SHOWROOM, controller.Session.Room);
            Assert.IsTrue(Button("ShelfSlot_0").IsInteractable(),
                $"Room is {controller.Session.Room}, phase is {controller.Session.Phase}, paused is {controller.Session.Paused}");
            var columns=new HashSet<int>();
            var rows=new HashSet<int>();
            var rectangles=new List<Rect>();
            for(int i=0;i<6;i++)
            {
                var button=Button("ShelfSlot_"+i);
                AssertDesignButtonReachable(button);
                Rect rect=DesignScreenRect((RectTransform)button.transform);
                Assert.Greater(rect.width,20); Assert.Greater(rect.height,20);
                foreach(var previous in rectangles)
                    Assert.IsFalse(previous.Overlaps(rect),"Each doll must have its own non-overlapping shelf target.");
                rectangles.Add(rect);
                columns.Add(Mathf.RoundToInt(rect.center.x));
                rows.Add(Mathf.RoundToInt(rect.center.y));
            }
            Assert.AreEqual(2,columns.Count,"The supplied shelf has two columns.");
            Assert.AreEqual(3,rows.Count,"The supplied shelf has three rows.");
            int before=controller.Session.Money;
            ClickDesignButton("ShelfSlot_5");
            Assert.AreEqual(repairedId,controller.Session.Slots[5].Order.Id);
            for(int i=0;i<5;i++) Assert.IsNull(controller.Session.Slots[i]);
            Assert.Greater(controller.Session.Money,before);
            AssertDesignHudMatches(controller.Session);
            yield return Capture("design-ui-showroom");
            LogAssert.NoUnexpectedReceived();
        }

        private static void AssertDesignHudMatches(ShiftSession session)
        {
            Canvas.ForceUpdateCanvases();
            StringAssert.Contains($"{session.Money:N0} ₩",GameObject.Find("Money").GetComponent<TextMeshProUGUI>().text);
            StringAssert.Contains($"{session.Sanity:0} / {session.MaxSanity:0}",GameObject.Find("Sanity").GetComponent<TextMeshProUGUI>().text);
            StringAssert.Contains("2일차",GameObject.Find("HudDate").GetComponent<TextMeshProUGUI>().text);
            foreach(string name in new[]{"Clock","Sanity","Money"})
            {
                var label=GameObject.Find(name).GetComponent<TextMeshProUGUI>();
                Assert.IsTrue(label.isActiveAndEnabled,name+" must remain visible above the artwork.");
                Assert.Greater(label.color.a,0);
                Assert.Greater(label.canvasRenderer.GetMesh().vertexCount,0,name+" must fit its text rectangle.");
            }
        }

        private static void ClickDesignButton(string name)
        {
            var button=Button(name);
            var hit=AssertDesignButtonReachable(button);
            var pointer=new PointerEventData(EventSystem.current)
            {
                pointerId=-1,button=PointerEventData.InputButton.Left,
                position=DesignScreenRect((RectTransform)button.transform).center
            };
            ExecuteEvents.ExecuteHierarchy(hit.gameObject,pointer,ExecuteEvents.pointerClickHandler);
        }

        private static RaycastResult AssertDesignButtonReachable(Button button)
        {
            Assert.IsTrue(button.IsInteractable(),button.name+" must remain interactive.");
            var hit=FirstDesignHit((RectTransform)button.transform);
            Assert.AreSame(button.gameObject,ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit.gameObject),
                button.name+" is covered by "+hit.gameObject.name);
            return hit;
        }

        private static RaycastResult FirstDesignHit(RectTransform rect)
        {
            Canvas.ForceUpdateCanvases();
            var hits=new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current)
                {position=DesignScreenRect(rect).center},hits);
            Assert.IsNotEmpty(hits,rect.name+" must receive pointer input.");
            return hits[0];
        }

        private static Rect DesignScreenRect(RectTransform rect)
        {
            var corners=new Vector3[4];
            rect.GetWorldCorners(corners);
            var minimum=RectTransformUtility.WorldToScreenPoint(null,corners[0]);
            var maximum=minimum;
            for(int i=1;i<corners.Length;i++)
            {
                var point=RectTransformUtility.WorldToScreenPoint(null,corners[i]);
                minimum=Vector2.Min(minimum,point); maximum=Vector2.Max(maximum,point);
            }
            return Rect.MinMaxRect(minimum.x,minimum.y,maximum.x,maximum.y);
        }
    }
}
