using System;
using System.Collections;
using System.IO;
using DollShop.Core;
using DollShop.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DollShop.PlayTests
{
    public sealed class SurfaceRepairPlayTests
    {
        private GameObject host;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            if (GameFlowController.Instance != null) Object.Destroy(GameFlowController.Instance.gameObject);
            yield return null;
            SaveSystem.UseDirectory(Path.GetFullPath(Path.Combine(Application.dataPath,
                "../Logs/SurfacePlaySaves", Guid.NewGuid().ToString("N"))));
            SaveSystem.NewGame();
            Screen.SetResolution(1600, 900, false);
            yield return SceneManager.LoadSceneAsync("Title");
            yield return null; yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (host != null) Object.Destroy(host);
            if (GameFlowController.Instance != null) Object.Destroy(GameFlowController.Instance.gameObject);
            yield return null; yield return null;
        }

        [UnityTest]
        public IEnumerator AllFiveImportedMeshesSupportEveryRepairAndRejectHiddenBackTargets()
        {
            host = new GameObject("SurfaceTestCanvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            host.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            host.GetComponent<Canvas>().sortingOrder = 1000;
            var panel = RepairWorkbenchPanel.Create(host.transform, null);
            int order = 100;
            foreach (string variant in new[] { "RABBIT", "BEAR", "FROG", "SQUIRREL", "SHEEP" })
            {
                Assert.IsTrue(panel.Open(variant), variant);
                int step = 0;
                foreach (var action in new[] { RepairAction.Seam, RepairAction.Button, RepairAction.Cut })
                {
                    panel.BeginRepair(order, step++, action);
                    yield return null;
                    var surface = panel.Surface;
                    Assert.IsTrue(surface.HasActiveTask, variant + " has no " + action + " repair surface.");
                    Assert.Greater(surface.TargetCount, 1);
                    for (int i = 0; i < surface.TargetCount; i++)
                    {
                        Assert.IsTrue(surface.IsTargetVisible(i), variant + " " + action + " target is occluded: " + i);
                        var target = SurfaceRepairTestDriver.Pointer(panel, i);
                        Assert.IsTrue(surface.TryHitSurface(target.position, null, out Vector3 local), variant);
                        Vector3 actual = panel.Viewer.DollPivot.TransformPoint(local);
                        Assert.Less(Vector3.Distance(actual, surface.GetTargetWorldPoint(i)), .018f,
                            variant + " repair targets must lie on their supplied mesh.");
                    }
                    SurfaceRepairTestDriver.AssertReceivesPointer(panel, 0);
                    if (action == RepairAction.Seam)
                    {
                        panel.Toolbox.SelectTool(RepairTool.Scissors);
                        var pointer = SurfaceRepairTestDriver.Pointer(panel, 0);
                        surface.OnPointerDown(pointer); surface.OnDrag(pointer); surface.OnPointerUp(pointer);
                        Assert.AreEqual(0, surface.Progress, "Scissors cannot sew the doll.");
                        panel.Toolbox.SelectTool(RepairTool.Needle);
                        Vector3 attachedPoint = panel.Viewer.DollPivot.InverseTransformPoint(surface.GetTargetWorldPoint(0));
                        Assert.IsTrue(panel.Viewer.TryRotateStep(Vector2Int.right));
                        surface.OnPointerDown(pointer);
                        Assert.AreEqual(0, surface.Progress, "Repair cannot begin during a queued rotation.");
                        Assert.IsTrue(panel.Viewer.TryRotateStep(Vector2Int.right));
                        yield return SurfaceRepairTestDriver.WaitForRotation(panel.Viewer);
                        Assert.Less(Vector3.Distance(attachedPoint,
                            panel.Viewer.DollPivot.InverseTransformPoint(surface.GetTargetWorldPoint(0))), .0001f);
                        Assert.IsFalse(surface.IsTargetVisible(0), "The front seam must be hidden on the back: " + variant);
                        pointer = SurfaceRepairTestDriver.Pointer(panel, 0);
                        surface.OnPointerDown(pointer); surface.OnDrag(pointer); surface.OnPointerUp(pointer);
                        Assert.AreEqual(0, surface.Progress, "A pointer projected through the doll cannot repair its hidden front.");
                        panel.Viewer.ResetWorkbenchPose();
                        yield return SurfaceRepairTestDriver.WaitForRotation(panel.Viewer);
                        pointer = SurfaceRepairTestDriver.Pointer(panel, 0);
                        surface.OnPointerDown(pointer);
                        Assert.Greater(surface.Progress, 0);
                        Assert.IsTrue(surface.IsDragging);
                        Assert.IsFalse(panel.Viewer.TryRotateStep(Vector2Int.right));
                        panel.Toolbox.SelectTool(RepairTool.Button);
                        Assert.AreEqual(RepairTool.Needle, panel.SelectedTool);
                        float progress = surface.Progress;
                        panel.SetInputEnabled(false);
                        Assert.IsFalse(surface.IsDragging);
                        surface.OnDrag(SurfaceRepairTestDriver.Pointer(panel, 1));
                        Assert.AreEqual(progress, surface.Progress);
                        panel.SetInputEnabled(true);
                        surface.OnDrag(SurfaceRepairTestDriver.Pointer(panel, 1));
                        Assert.AreEqual(progress, surface.Progress, "Restoring input cannot revive an old gesture.");
                    }
                    yield return SurfaceRepairTestDriver.CompleteTask(panel);
                    Assert.IsFalse(surface.HasActiveTask);
                    Assert.AreEqual(1, surface.Progress);
                }
                panel.EndRepair(); panel.Close();
                order++;
                yield return null; yield return null;
            }
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator CloseupNeedleStrokePreservesPartialWorkAcrossClosingAndCompletesOnce()
        {
            Button("NewGame").onClick.Invoke();
            float deadline = Time.realtimeSinceStartup + 15;
            while ((SceneManager.GetActiveScene().name != "Day01" || GameFlowController.Instance.IsLoading)
                && Time.realtimeSinceStartup < deadline)
            {
                if (SceneManager.GetActiveScene().name == CampaignScenes.Prologue && !GameFlowController.Instance.IsLoading)
                    GameFlowController.Instance.StartFirstDay();
                yield return null;
            }
            yield return null;
            var shop = GameFlowController.Instance.Shop;
            Button("Accept").onClick.Invoke(); Button("Prepare").onClick.Invoke();
            var panel = shop.Workbench;
            panel.Toolbox.SelectTool(RepairTool.Needle);
            yield return SurfaceRepairTestDriver.Capture("seam-full-workbench");
            Button("WorkbenchDetail").onClick.Invoke();
            yield return null;
            Assert.IsTrue(panel.Viewer.IsWorkbenchDetail);
            SurfaceRepairTestDriver.AssertReceivesPointer(panel, 0);
            var pointer = SurfaceRepairTestDriver.Pointer(panel, 0);
            panel.Surface.OnPointerDown(pointer);
            while (panel.Surface.CompletedTargets < 5)
            {
                int before = panel.Surface.CompletedTargets;
                panel.Surface.OnDrag(SurfaceRepairTestDriver.Pointer(panel, before));
                Assert.Greater(panel.Surface.CompletedTargets, before);
            }
            yield return SurfaceRepairTestDriver.Capture("seam-closeup-needle-working");
            panel.Surface.OnPointerUp(pointer);
            float progress = panel.Surface.Progress;
            Assert.Greater(progress, 0); Assert.Less(progress, 1);
            int order = shop.Session.Current.Id, step = shop.Session.RepairStep;
            panel.Close();
            yield return null; yield return null;
            Button("Open3DWorkbench").onClick.Invoke();
            Assert.AreEqual(progress, panel.Surface.Progress);
            Assert.AreEqual(order, shop.Session.Current.Id); Assert.AreEqual(step, shop.Session.RepairStep);
            panel.Surface.OnDrag(pointer);
            Assert.AreEqual(progress, panel.Surface.Progress, "Reopening must not resume the previous pointer.");
            yield return SurfaceRepairTestDriver.Capture("seam-partial-reopened");
            yield return SurfaceRepairTestDriver.CompleteCurrentStep(shop);
            Assert.AreEqual(ShiftPhase.ReadyToPlace, shop.Session.Phase);
            Assert.AreEqual(0, shop.Session.Money);
            panel.Surface.OnPointerDown(pointer); panel.Surface.OnDrag(pointer); panel.Surface.OnPointerUp(pointer);
            Assert.AreEqual(ShiftPhase.ReadyToPlace, shop.Session.Phase);
            Assert.IsFalse(shop.Session.CompleteRepairStep(order, step, 100), "Duplicate completion must be rejected by Core.");
            Assert.AreEqual(0, shop.Session.Money);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator LoadingTitleDuringButtonHoldReleasesMeshRepairAndItsRuntimeScene()
        {
            Button("NewGame").onClick.Invoke();
            float deadline = Time.realtimeSinceStartup + 15;
            while ((SceneManager.GetActiveScene().name != "Day01" || GameFlowController.Instance.IsLoading)
                && Time.realtimeSinceStartup < deadline)
            {
                if (SceneManager.GetActiveScene().name == CampaignScenes.Prologue && !GameFlowController.Instance.IsLoading)
                    GameFlowController.Instance.StartFirstDay();
                yield return null;
            }
            yield return null;
            Assert.AreEqual("Day01", SceneManager.GetActiveScene().name);
            Button("Reject").onClick.Invoke(); Button("Accept").onClick.Invoke();
            var panel = GameFlowController.Instance.Shop.Workbench;
            Assert.AreEqual(RepairAction.Button, GameFlowController.Instance.Shop.Session.CurrentRepairAction);
            panel.Toolbox.SelectTool(RepairTool.Button);
            panel.Surface.OnPointerDown(SurfaceRepairTestDriver.Pointer(panel, 0));
            yield return new WaitForSeconds(.2f);
            Assert.IsTrue(panel.Surface.IsDragging);
            Assert.Greater(panel.Surface.Progress, 0);
            Assert.Less(panel.Surface.Progress, .5f);
            var texture = panel.Viewer.GetComponent<RawImage>().texture;
            Assert.IsNotNull(texture);

            // A scene transition can destroy the viewer's meshes before the surface input
            // component receives OnDisable. It must safely discard the still-held button.
            yield return SceneManager.LoadSceneAsync("Title");
            yield return null; yield return null;
            deadline = Time.realtimeSinceStartup + 5;
            while (CountInspectionScenes() > 0 && Time.realtimeSinceStartup < deadline)
            {
                if (SceneManager.GetActiveScene().name == CampaignScenes.Prologue && !GameFlowController.Instance.IsLoading)
                    GameFlowController.Instance.StartFirstDay();
                yield return null;
            }
            Assert.AreEqual("Title", SceneManager.GetActiveScene().name);
            Assert.AreEqual(0, CountInspectionScenes(), "The repair stage must unload with its owning shop.");
            Assert.IsTrue(texture == null, "The workbench render texture must be destroyed on scene unload.");
            Assert.IsNull(Object.FindFirstObjectByType<SurfaceRepairInteraction>());
            LogAssert.NoUnexpectedReceived();
        }

        private static int CountInspectionScenes()
        {
            int count = 0;
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).name.StartsWith("Inspect_Runtime_", StringComparison.Ordinal)) count++;
            return count;
        }

        private static Button Button(string name)
        {
            var target = GameObject.Find(name);
            Assert.IsNotNull(target, "Missing button: " + name);
            return target.GetComponent<Button>();
        }
    }
}
