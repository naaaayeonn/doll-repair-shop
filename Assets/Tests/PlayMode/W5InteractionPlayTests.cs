using TMPro;
using System.Collections;
using DollShop.Core;
using DollShop.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace DollShop.PlayTests
{
    public sealed partial class W5FlowPlayTests
    {
        private static PointerEventData RepairPointer(Component target, Vector2 local)
            => new PointerEventData(EventSystem.current) {
                pointerId=-1, button=PointerEventData.InputButton.Left,
                position=RectTransformUtility.WorldToScreenPoint(null,target.transform.TransformPoint(local))
            };

        private static RepairWorkbenchPanel StartButtonHold()
        {
            Button("Reject").onClick.Invoke(); Button("Accept").onClick.Invoke();
            Canvas.ForceUpdateCanvases();
            var panel=GameFlowController.Instance.Shop.Workbench;
            Assert.IsTrue(panel.IsOpen);
            panel.Toolbox.SelectTool(RepairTool.Button);
            panel.Surface.OnPointerDown(SurfaceRepairTestDriver.Pointer(panel,0));
            return panel;
        }

        [UnityTest] public IEnumerator NotebookAndCctvReleaseHeldRepairWithoutStoppingTheClock()
        {
            yield return StartShift();
            var panel=StartButtonHold();
            var surface=panel.Surface;
            foreach(string overlay in new[]{"OpenJournal","OpenCctv"}) {
                var pointer=SurfaceRepairTestDriver.Pointer(panel,surface.CompletedTargets);
                surface.OnPointerDown(pointer);
                yield return new WaitForSeconds(.2f);
                float progress=surface.Progress;
                panel.Close();
                Button(overlay).onClick.Invoke();
                Assert.IsFalse(panel.IsOpen);
                float elapsed=GameFlowController.Instance.Shop.Session.Elapsed;
                surface.OnDrag(pointer); surface.OnPointerUp(pointer);
                yield return new WaitForSeconds(.2f);
                Assert.Greater(GameFlowController.Instance.Shop.Session.Elapsed,elapsed);
                GameFlowController.Instance.Back();
                Assert.IsFalse(GameFlowController.Instance.Shop.Session.Paused);
                Button("Open3DWorkbench").onClick.Invoke();
                Assert.IsTrue(panel.IsOpen);
                yield return new WaitForSeconds(.15f);
                Assert.AreEqual(progress,surface.Progress,"Closing and reopening must preserve work without resuming a stale hold.");
                panel.Toolbox.SelectTool(RepairTool.Button);
            }
            yield return SurfaceRepairTestDriver.CompleteCurrentStep(GameFlowController.Instance.Shop);
            Assert.AreEqual(RepairAction.Seam,GameFlowController.Instance.Shop.Session.CurrentRepairAction);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator RoomFadeReleasesRepairBeforeTheRoomChanges()
        {
            yield return StartShift(); var panel=StartButtonHold();
            yield return new WaitForSeconds(.15f);
            var shop=GameFlowController.Instance.Shop;
            var pointer=SurfaceRepairTestDriver.Pointer(panel,0);
            float progress=panel.Surface.Progress;
            panel.Close();
            shop.Navigate(RoomId.SHOWROOM);
            Assert.IsFalse(panel.IsOpen);
            panel.Surface.OnDrag(pointer); panel.Surface.OnPointerUp(pointer);
            yield return new WaitForSeconds(.4f);
            Assert.AreEqual(RoomId.SHOWROOM,shop.Session.Room);
            shop.Navigate(RoomId.WORKSHOP); yield return new WaitForSeconds(.4f);
            Button("Open3DWorkbench").onClick.Invoke();
            Assert.IsTrue(panel.IsOpen); Assert.AreEqual(progress,panel.Surface.Progress);
            Assert.AreEqual(0,panel.Surface.CompletedTargets);
            yield return new WaitForSeconds(.2f);
            Assert.AreEqual(progress,panel.Surface.Progress);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator PausedInspectorStopsInertiaAndIgnoresStalePointers()
        {
            yield return StartShift(); Button("Inspect").onClick.Invoke();
            var viewer=Object.FindFirstObjectByType<DollInspector3D>();
            var doll=GameObject.Find("InspectionStage").transform.Find("Doll");
            var pointer=RepairPointer(viewer,Vector2.zero); pointer.delta=new Vector2(100,0);
            viewer.OnBeginDrag(pointer); viewer.OnDrag(pointer); viewer.OnEndDrag(pointer);
            Button("Pause").onClick.Invoke();
            Quaternion rotation=doll.localRotation; Vector3 scale=doll.localScale;
            viewer.Rotate(new Vector2(1800,0)); viewer.Zoom(2); viewer.OnBeginDrag(pointer); viewer.OnDrag(pointer);
            yield return new WaitForSeconds(.2f);
            Assert.AreEqual(rotation,doll.localRotation); Assert.AreEqual(scale,doll.localScale);
            Assert.IsFalse(GameFlowController.Instance.Shop.Session.Current.TurnedAround);
            GameFlowController.Instance.Back();
            Assert.IsTrue(viewer.IsOpen); Assert.IsFalse(GameFlowController.Instance.Shop.Session.Paused);
            viewer.OnDrag(pointer); yield return null;
            Assert.AreEqual(rotation,doll.localRotation);
            viewer.OnBeginDrag(pointer); viewer.OnDrag(pointer); viewer.OnEndDrag(pointer);
            Assert.AreNotEqual(rotation,doll.localRotation);
            GameFlowController.Instance.Back(); Assert.IsFalse(viewer.IsOpen);
            Assert.IsFalse(GameFlowController.Instance.Shop.Session.Paused);
            GameFlowController.Instance.Back(); Assert.IsTrue(GameFlowController.Instance.Shop.Session.Paused);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator InspectionPanelsReplaceEachOtherAndPauseReturnsToNotebook()
        {
            yield return StartShift();
            var shop=GameFlowController.Instance.Shop;
            Button("Inspect").onClick.Invoke();
            Button("OpenCctv").onClick.Invoke();
            Assert.IsNull(GameObject.Find("InspectModal"));
            Assert.IsTrue(shop.Session.WatchedRoom.HasValue);
            Button("OpenJournal").onClick.Invoke();
            Assert.IsNull(GameObject.Find("CctvModal")); Assert.IsNull(shop.Session.WatchedRoom);
            // Buttons under a panel cannot accept or reject an order even with an outstanding event.
            Button("Accept").onClick.Invoke(); Button("Reject").onClick.Invoke();
            Assert.AreEqual(1,shop.Session.Current.Id); Assert.AreEqual(ShiftPhase.Review,shop.Session.Phase);
            Button("PauseJournal").onClick.Invoke(); GameFlowController.Instance.Back();
            Assert.IsFalse(shop.Session.Paused); Assert.IsNotNull(GameObject.Find("StorybookVeil"));
            GameFlowController.Instance.Back(); Assert.IsNull(GameObject.Find("StorybookVeil"));
            Assert.IsFalse(shop.Session.Paused);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator ChecklistShowsCompletedStepsAfterContinue()
        {
            yield return StartShift();
            Button("Accept").onClick.Invoke(); Button("Prepare").onClick.Invoke();
            GameFlowController.Instance.Shop.Workbench.Close();
            Button("OpenJournal").onClick.Invoke();
            string expected=GameObject.Find("JournalChecklist").GetComponent<TextMeshProUGUI>().text;
            StringAssert.Contains("✓  낡은 실 제거",expected);
            StringAssert.Contains("→  새 실로 봉합",expected);
            Button("PauseJournal").onClick.Invoke(); Button("SaveToTitle").onClick.Invoke();
            yield return WaitForScene("Title"); Button("ContinueGame").onClick.Invoke();
            yield return WaitForScene("Day01");
            GameFlowController.Instance.Shop.Workbench.Close();
            Button("OpenJournal").onClick.Invoke();
            Assert.AreEqual(expected,GameObject.Find("JournalChecklist").GetComponent<TextMeshProUGUI>().text);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator ResolvedAndDamagedDollsShowCollectionActionAndReturnOnce()
        {
            var config=DollShop.Core.Spec.GameSpecAdapter.Apply(
                JsonUtility.FromJson<ShiftConfig>(Resources.Load<TextAsset>("W3ShiftConfig").text),
                DollShop.Core.Spec.GameSpecDatabase.Load(), 1, GameState.Sanity);
            var session=new ShiftSession(config,1);
            session.Accept(); session.PrepareStep(session.Current.Id,0); session.SubmitRepair(session.Current.Id,100);
            session.Move(RoomId.SHOWROOM); session.Place(0);
            var saved=session.Capture(); saved.issued=3; saved.current.id=3;
            saved.current.templateId=config.templates[2].id; saved.completed=2;
            saved.slots[0].resolved=true; saved.slots[0].secondsOnShelf=session.CollectionSeconds+1;
            saved.slots[1]=new SavedDisplayDoll {
                order=new SavedShiftOrder {id=2,templateId=config.templates[1].id,oddity=Oddity.Fire},
                damaged=true,resolved=true,secondsOnShelf=session.CollectionSeconds+1
            };
            Assert.IsTrue(SaveSystem.TrySave(ShiftSession.Restore(config,saved)));
            GameFlowController.Instance.ContinueGame(); yield return WaitForScene("Day01");
            session=GameFlowController.Instance.Shop.Session; int money=session.Money;
            for(int i=0;i<2;i++) {
                StringAssert.Contains("눌러서 반환",GameObject.Find("ShelfCell_"+i).transform.Find("State").GetComponent<TextMeshProUGUI>().text);
                Button("ShelfSlot_"+i).onClick.Invoke(); Assert.IsNull(session.Slots[i]);
                Button("ShelfSlot_"+i).onClick.Invoke(); Assert.AreEqual(money,session.Money);
            }
            LogAssert.NoUnexpectedReceived();
        }
    }
}
