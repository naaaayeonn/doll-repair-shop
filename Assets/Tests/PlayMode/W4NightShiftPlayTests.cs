using System.Collections;
using DollShop.Core;
using DollShop.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DollShop.PlayTests
{
    public sealed partial class NightShiftPlayTests
    {
        [UnityTest]
        public IEnumerator ButtonCanPauseResumeSwitchToolsAndPayOnlyAfterPlacement()
        {
            yield return SceneManager.LoadSceneAsync("Shop_Main"); yield return null; yield return null;
            var controller = Object.FindFirstObjectByType<NightShiftController>();
            Button("Reject").onClick.Invoke(); Button("Accept").onClick.Invoke(); yield return null;
            Assert.AreEqual(RepairAction.Button, controller.Session.CurrentRepairAction);
            var panel = controller.Workbench;
            var surface = panel.Surface;
            Assert.IsTrue(panel.IsOpen);
            Assert.IsNull(Object.FindFirstObjectByType<ButtonMinigame>(), "The legacy flat repair must stay inactive.");
            yield return SurfaceRepairTestDriver.Capture("button-before");
            panel.Toolbox.SelectTool(RepairTool.Scissors);
            var pointer = SurfaceRepairTestDriver.Pointer(panel, 0);
            surface.OnPointerDown(pointer);
            yield return new WaitForSeconds(.15f);
            surface.OnPointerUp(pointer);
            Assert.AreEqual(0, surface.Progress, "The wrong tool must not attach a button.");
            panel.Toolbox.SelectTool(RepairTool.Button);
            surface.OnPointerDown(pointer);
            yield return new WaitForSeconds(.25f);
            Assert.Greater(surface.Progress, 0);
            Button("Pause3DWorkbench").onClick.Invoke();
            float paused = surface.Progress;
            yield return new WaitForSeconds(.3f);
            Assert.AreEqual(paused, surface.Progress);
            Assert.IsTrue(controller.Session.Paused);
            Button("Resume").onClick.Invoke();
            yield return new WaitForSeconds(.15f);
            Assert.AreEqual(paused, surface.Progress, "Resume must not revive the old hold.");
            yield return SurfaceRepairTestDriver.CompleteCurrentStep(controller);
            Assert.AreEqual(RepairAction.Seam, controller.Session.CurrentRepairAction);
            yield return SurfaceRepairTestDriver.Capture("button-attached-seam-next");
            yield return SurfaceRepairTestDriver.CompleteCurrentStep(controller);
            Assert.AreEqual(ShiftPhase.ReadyToPlace, controller.Session.Phase);
            Assert.IsFalse(panel.IsOpen);
            Assert.AreEqual(0, controller.Session.Money);
            surface.OnPointerDown(pointer); surface.OnDrag(pointer); surface.OnPointerUp(pointer);
            Assert.AreEqual(ShiftPhase.ReadyToPlace, controller.Session.Phase);
            Assert.AreEqual(0, controller.Session.Money);
            controller.Navigate(RoomId.SHOWROOM); yield return new WaitForSeconds(.4f);
            Button("ShelfSlot_0").onClick.Invoke(); Assert.Greater(controller.Session.Money, 0);
            int paid = controller.Session.Money;
            Button("ShelfSlot_0").onClick.Invoke(); Assert.AreEqual(paid, controller.Session.Money);
            yield return Capture("occupied-showroom");
            controller.Navigate(RoomId.WORKSHOP); yield return new WaitForSeconds(.4f);
            Button("OpenCctv").onClick.Invoke(); yield return null;
            var feed = Object.FindFirstObjectByType<CctvRoomFeed>(); Assert.IsNotNull(feed.Texture);
            yield return Capture("cctv-occupied");
            Button("CameraFront").onClick.Invoke(); yield return null;
            Assert.AreEqual(RoomId.FRONT, controller.Session.WatchedRoom);
            yield return Capture("cctv-front");
            Button("CloseCctv").onClick.Invoke(); yield return null;
            Assert.IsNull(feed.Texture); Assert.IsNull(controller.Session.WatchedRoom);
            Button("OpenCctv").onClick.Invoke(); yield return null; Assert.IsNotNull(feed.Texture);
            Button("CloseCctv").onClick.Invoke();
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator ScissorsCutActualSurfaceTargetsAndTransitionIntoSeam()
        {
            yield return SceneManager.LoadSceneAsync("Shop_Main"); yield return null; yield return null;
            var controller = Object.FindFirstObjectByType<NightShiftController>();
            Button("Reject").onClick.Invoke(); Button("Reject").onClick.Invoke(); Button("Accept").onClick.Invoke();
            yield return null;
            Assert.AreEqual(RepairAction.Cut, controller.Session.CurrentRepairAction);
            Assert.IsTrue(controller.Workbench.IsOpen);
            SurfaceRepairTestDriver.AssertReceivesPointer(controller.Workbench, 0);
            yield return SurfaceRepairTestDriver.Capture("scissors-before");
            yield return SurfaceRepairTestDriver.CompleteCurrentStep(controller);
            Assert.AreEqual(RepairAction.Seam, controller.Session.CurrentRepairAction);
            yield return SurfaceRepairTestDriver.Capture("scissors-cut-seam-next");
            yield return SurfaceRepairTestDriver.CompleteCurrentStep(controller);
            Assert.AreEqual(ShiftPhase.ReadyToPlace, controller.Session.Phase);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator ImportedDollAndSurfaceTargetsRenderAndReceiveInput()
        {
            yield return SceneManager.LoadSceneAsync("Shop_Main"); yield return null; yield return null;
            Canvas.ForceUpdateCanvases();
            var doll = GameObject.Find("CustomerDoll").GetComponent<DollPortrait>();
            Assert.GreaterOrEqual(doll.canvasRenderer.GetMesh().vertexCount, 4);
            Assert.AreEqual(Resources.Load<Texture2D>("DollPortraits/rabbit")
                ?? DesignUiAssets.Texture(DesignUiAsset.Rabbit)
                ?? Resources.Load<Texture2D>("Storybook/rabbit"), doll.mainTexture);
            var sketches = Object.FindObjectsByType<StorybookInk>(FindObjectsSortMode.None);
            Assert.Greater(sketches.Length, 3);
            foreach (var sketch in sketches)
                Assert.Greater(sketch.canvasRenderer.GetMesh().vertexCount, 3);
            Button("Accept").onClick.Invoke(); Button("Prepare").onClick.Invoke(); yield return null;
            var panel = Object.FindFirstObjectByType<NightShiftController>().Workbench;
            Assert.IsTrue(panel.IsOpen);
            Assert.IsNotEmpty(panel.Viewer.VisualRoot.GetComponentsInChildren<MeshFilter>());
            SurfaceRepairTestDriver.AssertReceivesPointer(panel, 0);
            Assert.IsNull(Object.FindFirstObjectByType<SeamMinigame>());
            yield return SurfaceRepairTestDriver.Capture("rabbit-3d-seam");
        }
    }
}
