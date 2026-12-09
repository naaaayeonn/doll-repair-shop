using TMPro;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using DollShop.Core;
using DollShop.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DollShop.PlayTests
{
    public sealed class RepairWorkbenchPlayTests
    {
        private GameObject host;
        private AssetRegistry registry;
        private static readonly string[] Variants = { "RABBIT", "BEAR", "FROG", "SQUIRREL", "SHEEP" };

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            if (GameFlowController.Instance != null) Object.Destroy(GameFlowController.Instance.gameObject);
            yield return null;
            SaveSystem.UseDirectory(Path.GetFullPath(Path.Combine(Application.dataPath,
                "../Logs/WorkbenchPlaySaves", Guid.NewGuid().ToString("N"))));
            SaveSystem.NewGame();
            yield return SceneManager.LoadSceneAsync("Title");
            yield return null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (host != null) Object.Destroy(host);
            if (registry != null) Object.Destroy(registry);
            if (GameFlowController.Instance != null) Object.Destroy(GameFlowController.Instance.gameObject);
            yield return null;
            yield return null;
        }

        private DollInspector3D CreateViewer()
        {
            host = new GameObject("WorkbenchTestViewport", typeof(RectTransform), typeof(RawImage));
            var rect = (RectTransform)host.transform;
            rect.sizeDelta = new Vector2(900, 560);
            var viewer = host.AddComponent<DollInspector3D>();
            viewer.Configure(host.GetComponent<RawImage>());
            return viewer;
        }

        [UnityTest]
        public IEnumerator ImportedModelsFitSixDirectionsAndKeepCameraAndTableFixed()
        {
            var viewer = CreateViewer();
            var directions = new[] { Vector2Int.right, Vector2Int.right, Vector2Int.right,
                Vector2Int.right, Vector2Int.up, Vector2Int.down, Vector2Int.down };
            var poses = new[] { Quaternion.Euler(0, -90, 0), Quaternion.Euler(0, -180, 0),
                Quaternion.Euler(0, 90, 0), Quaternion.identity, Quaternion.Euler(90, 0, 0),
                Quaternion.identity, Quaternion.Euler(-90, 0, 0) };
            foreach (string variant in Variants)
            {
                ((RectTransform)host.transform).sizeDelta = new Vector2(900, 560);
                var prefab = DollModelLibrary.LoadPrefab(variant);
                Assert.IsNotNull(prefab, variant);
                Assert.IsTrue(viewer.OpenWorkbenchVariant(variant), variant);
                yield return null;
                Assert.IsTrue(viewer.IsWorkbench);
                Assert.IsNotNull(viewer.Worktable);
                Assert.Greater(viewer.FramingRadius, 0);
                var expectedMeshes = new HashSet<Mesh>();
                foreach (var filter in prefab.GetComponentsInChildren<MeshFilter>(true))
                    expectedMeshes.Add(filter.sharedMesh);
                var actualMeshes = viewer.VisualRoot.GetComponentsInChildren<MeshFilter>();
                Assert.IsNotEmpty(actualMeshes);
                foreach (var filter in actualMeshes)
                    Assert.IsTrue(expectedMeshes.Contains(filter.sharedMesh), variant + " uses placeholder geometry.");

                Vector3 cameraPosition = viewer.ViewCamera.transform.position;
                Quaternion cameraRotation = viewer.ViewCamera.transform.rotation;
                Vector3 tablePosition = viewer.Worktable.position;
                Quaternion tableRotation = viewer.Worktable.rotation;
                AssertModelInFrame(viewer);
                for (int pose = 0; pose < directions.Length; pose++)
                {
                    Assert.IsTrue(viewer.TryRotateStep(directions[pose]));
                    yield return WaitForRotation(viewer);
                    Assert.Less(Quaternion.Angle(poses[pose], viewer.DollPivot.localRotation), .001f);
                    AssertModelInFrame(viewer);
                    Assert.AreEqual(cameraPosition, viewer.ViewCamera.transform.position);
                    Assert.AreEqual(cameraRotation, viewer.ViewCamera.transform.rotation);
                    Assert.AreEqual(tablePosition, viewer.Worktable.position);
                    Assert.AreEqual(tableRotation, viewer.Worktable.rotation);
                }
                // A narrower landscape work area must retain the same complete doll.
                ((RectTransform)host.transform).sizeDelta = new Vector2(700, 560);
                yield return null;
                AssertModelInFrame(viewer);
                viewer.Close();
                Assert.IsNull(host.GetComponent<RawImage>().texture);
                yield return WaitForInspectionScenes(0);
            }
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator RapidStepsSnapExactlyAndInputLockPreventsCompetingGestures()
        {
            var viewer = CreateViewer();
            Assert.IsTrue(viewer.OpenWorkbenchVariant("RABBIT"));
            for (int i = 0; i < 4; i++) Assert.IsTrue(viewer.TryRotateStep(Vector2Int.right));
            for (int i = 0; i < 4; i++) Assert.IsTrue(viewer.TryRotateStep(Vector2Int.up));
            Assert.IsTrue(viewer.Rotation.IsRotating);
            yield return WaitForRotation(viewer);
            Assert.Less(Quaternion.Angle(Quaternion.identity, viewer.DollPivot.localRotation), .001f);

            viewer.TryRotateStep(Vector2Int.right);
            viewer.TryRotateStep(Vector2Int.up);
            viewer.ResetWorkbenchPose();
            yield return WaitForRotation(viewer);
            Assert.Less(Quaternion.Angle(Quaternion.identity, viewer.DollPivot.localRotation), .001f);
            Assert.AreEqual(0, viewer.Rotation.PendingStepCount);
            Assert.IsFalse(viewer.TryRotateStep(new Vector2Int(1, 1)));

            viewer.Rotation.SetLocked(true);
            Assert.IsFalse(viewer.TryRotateStep(Vector2Int.up));
            viewer.Rotation.SetLocked(false);
            viewer.SetInputEnabled(false);
            Assert.IsFalse(viewer.TryRotateStep(Vector2Int.right));
            viewer.SetInputEnabled(true);
            var pointer = new PointerEventData(EventSystem.current) {
                pointerId = 5, button = PointerEventData.InputButton.Left, delta = new Vector2(400, 400)
            };
            viewer.OnBeginDrag(pointer); viewer.OnDrag(pointer); viewer.OnEndDrag(pointer);
            viewer.Rotate(new Vector2(450, 450));
            yield return null;
            Assert.Less(Quaternion.Angle(Quaternion.identity, viewer.DollPivot.localRotation), .001f,
                "The workbench accepts D-pad rotation only.");
            Assert.IsTrue(viewer.TryRotateStep(Vector2Int.up));
            yield return WaitForRotation(viewer);
            Assert.Less(Quaternion.Angle(Quaternion.Euler(90, 0, 0), viewer.DollPivot.localRotation), .001f);
            viewer.ResetWorkbenchPose();
            yield return WaitForRotation(viewer);
            // A mixed-axis command sequence and its reverse must preserve the same
            // model instance and every local attachment while returning to identity.
            Transform attachedPart = viewer.VisualRoot.GetChild(0);
            Vector3 localPosition = attachedPart.localPosition;
            Quaternion localRotation = attachedPart.localRotation;
            foreach (Vector2Int direction in new[] { Vector2Int.right, Vector2Int.up,
                Vector2Int.left, Vector2Int.down, Vector2Int.up, Vector2Int.right,
                Vector2Int.down, Vector2Int.left }) Assert.IsTrue(viewer.TryRotateStep(direction));
            yield return WaitForRotation(viewer);
            Assert.Less(Quaternion.Angle(Quaternion.identity, viewer.DollPivot.localRotation), .001f);
            Assert.AreSame(attachedPart, viewer.VisualRoot.GetChild(0));
            Assert.AreEqual(localPosition, attachedPart.localPosition);
            Assert.AreEqual(localRotation, attachedPart.localRotation);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator RegistryLookupAndRawImageRayMappingUseTheActualViewport()
        {
            var viewer = CreateViewer();
            registry = ScriptableObject.CreateInstance<AssetRegistry>();
            registry.dollVariants = new[] { new AssetRegistry.DollVariantEntry {
                key = "CUSTOM_REPAIR_DOLL", prefab = DollModelLibrary.LoadPrefab("SHEEP")
            } };
            Assert.IsTrue(viewer.OpenWorkbenchVariant("CUSTOM_REPAIR_DOLL", registry));
            var raw = host.GetComponent<RawImage>();
            var rect = (RectTransform)host.transform;
            rect.position = new Vector3(900, 400, 0);
            rect.localScale = new Vector3(.75f, .75f, 1);
            raw.uvRect = new Rect(.15f, .25f, .6f, .5f);
            yield return null;
            foreach (Vector2 normalized in new[] { new Vector2(.5f, .5f), new Vector2(.2f, .8f) })
            {
                var local = rect.rect.min + Vector2.Scale(rect.rect.size, normalized);
                Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(local));
                Assert.IsTrue(viewer.TryScreenPointToRay(screen, null, out Ray ray));
                var uv = raw.uvRect.min + Vector2.Scale(raw.uvRect.size, normalized);
                Ray expected = viewer.ViewCamera.ViewportPointToRay(uv);
                Assert.Less(Vector3.Distance(expected.origin, ray.origin), .001f);
                Assert.Less(Vector3.Angle(expected.direction, ray.direction), .001f);
            }
            Vector2 outside = RectTransformUtility.WorldToScreenPoint(null,
                rect.TransformPoint(rect.rect.max + Vector2.one * 20));
            Assert.IsFalse(viewer.TryScreenPointToRay(outside, null, out _));
            viewer.Close();
            yield return WaitForInspectionScenes(0);
            Assert.IsFalse(viewer.TryScreenPointToRay(Vector2.zero, null, out _));
            Assert.IsFalse(viewer.OpenWorkbenchVariant("MISSING_MODEL"),
                "A missing real model must not silently become a placeholder in the workbench.");
            yield return WaitForInspectionScenes(0);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator ToolboxAndModalPreserveRepairAndReleaseResources()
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
            var shop = Object.FindFirstObjectByType<NightShiftController>();
            Assert.IsNotNull(shop);
            Button("Accept").onClick.Invoke(); Button("Prepare").onClick.Invoke();
            Canvas.ForceUpdateCanvases();
            var panel = shop.Workbench;
            Assert.IsTrue(panel.IsOpen, "Preparing the order must open direct 3D repair.");
            var surface = panel.Surface;
            Assert.IsTrue(panel.Toolbox.IsOpen);
            Assert.AreEqual(RepairTool.None, panel.SelectedTool);
            panel.Toolbox.SelectTool(RepairTool.Needle);
            var pointer = SurfaceRepairTestDriver.Pointer(panel, 0);
            surface.OnPointerDown(pointer);
            surface.OnPointerUp(pointer);
            float repairProgress = surface.Progress;
            Assert.Greater(repairProgress, 0);
            int order = shop.Session.Current.Id, step = shop.Session.RepairStep, money = shop.Session.Money;
            Assert.IsNull(Object.FindFirstObjectByType<SeamMinigame>());
            shop.ShowNotice("작업 중에도 경고음에 귀 기울이세요.");
            yield return null;
            Assert.AreEqual("작업 중에도 경고음에 귀 기울이세요.",
                GameObject.Find("WorkbenchFeedback").GetComponent<TextMeshProUGUI>().text);
            Assert.IsNotEmpty(GameObject.Find("WorkbenchClock").GetComponent<TextMeshProUGUI>().text);
            Assert.Greater(GameObject.Find("SanityVignette").transform.GetSiblingIndex(), panel.transform.GetSiblingIndex());
            panel.Toolbox.Toggle();
            yield return CaptureWorkbench("closed-toolbox");
            panel.Toolbox.Toggle();
            panel.Toolbox.SelectTool(RepairTool.Needle);
            Assert.AreEqual(RepairTool.Needle, panel.SelectedTool);
            panel.Toolbox.SelectTool(RepairTool.Scissors);
            Assert.AreEqual(RepairTool.Scissors, panel.SelectedTool);
            yield return new WaitForSecondsRealtime(.4f);
            AssertButtonHit("ToolboxScissors");
            AssertButtonHit("WorkbenchLeft");
            yield return CaptureWorkbench("open-toolbox");
            panel.Toolbox.Toggle();
            Assert.AreEqual(RepairTool.Scissors, panel.SelectedTool);
            panel.SetRepairDragActive(true);
            var viewer = panel.GetComponentInChildren<DollInspector3D>();
            Assert.IsFalse(viewer.TryRotateStep(Vector2Int.right));
            panel.Toolbox.SelectTool(RepairTool.Button);
            Assert.AreEqual(RepairTool.Scissors, panel.SelectedTool);
            panel.SetRepairDragActive(false);
            panel.SetInputEnabled(false);
            Button("WorkbenchRight").onClick.Invoke();
            panel.Toolbox.SelectTool(RepairTool.Button);
            Assert.AreEqual(RepairTool.Scissors, panel.SelectedTool);
            Assert.IsFalse(viewer.Rotation.IsRotating);
            panel.SetInputEnabled(true);
            Button("WorkbenchRight").onClick.Invoke();
            yield return WaitForRotation(viewer);
            Button("WorkbenchZoomOut").onClick.Invoke();
            Assert.Less(viewer.DollPivot.localScale.x, 1);
            Button("WorkbenchZoomIn").onClick.Invoke();
            Assert.That(viewer.DollPivot.localScale.x, Is.EqualTo(1).Within(.0001f));
            Button("Pause3DWorkbench").onClick.Invoke();
            Assert.IsTrue(shop.Session.Paused);
            Assert.IsTrue(viewer.Rotation.IsLocked);
            Button("WorkbenchLeft").onClick.Invoke();
            Assert.IsFalse(viewer.Rotation.IsRotating);
            Button("Resume").onClick.Invoke();
            Assert.IsFalse(shop.Session.Paused);
            Assert.IsTrue(panel.IsOpen);
            Assert.IsFalse(viewer.Rotation.IsLocked);

            shop.Navigate(RoomId.SHOWROOM);
            Button("OpenCctv").onClick.Invoke();
            Button("Accept").onClick.Invoke(); Button("Reject").onClick.Invoke();
            float elapsed = shop.Session.Elapsed;
            yield return new WaitForSecondsRealtime(.2f);
            Assert.AreEqual(RoomId.WORKSHOP, shop.Session.Room);
            Assert.IsNull(shop.Session.WatchedRoom);
            Assert.Greater(shop.Session.Elapsed, elapsed);
            Assert.AreEqual(order, shop.Session.Current.Id);
            Assert.AreEqual(step, shop.Session.RepairStep);
            Assert.AreEqual(money, shop.Session.Money);
            Assert.AreEqual(ShiftPhase.Repair, shop.Session.Phase);
            Assert.AreEqual(repairProgress, surface.Progress);

            Assert.IsTrue(shop.CloseTopOverlay());
            Assert.IsFalse(panel.IsOpen);
            Assert.IsNull(Object.FindFirstObjectByType<SeamMinigame>());
            surface.OnDrag(pointer);
            yield return WaitForInspectionScenes(0);
            Button("Open3DWorkbench").onClick.Invoke();
            Assert.IsTrue(panel.IsOpen);
            Assert.AreEqual(repairProgress, surface.Progress);
            surface.OnDrag(pointer);
            Assert.AreEqual(repairProgress, surface.Progress, "Closing the workbench must not resume a stale repair pointer.");
            panel.Close(); panel.Close();
            yield return WaitForInspectionScenes(0);
            LogAssert.NoUnexpectedReceived();
        }

        private static Button Button(string name)
        {
            var target = GameObject.Find(name);
            Assert.IsNotNull(target, "Missing button: " + name);
            return target.GetComponent<Button>();
        }

        private static void AssertButtonHit(string name)
        {
            Canvas.ForceUpdateCanvases();
            var button = Button(name);
            var rect = (RectTransform)button.transform;
            var pointer = new PointerEventData(EventSystem.current) {
                position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center))
            };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            Assert.IsNotEmpty(hits, name + " has no UI hit area.");
            Assert.AreSame(button, hits[0].gameObject.GetComponentInParent<Button>(), name + " is covered by another UI element.");
        }

        private static IEnumerator WaitForRotation(DollInspector3D viewer)
        {
            float deadline = Time.realtimeSinceStartup + 6;
            while (viewer.Rotation.IsRotating && Time.realtimeSinceStartup < deadline)
            {
                if (SceneManager.GetActiveScene().name == CampaignScenes.Prologue && !GameFlowController.Instance.IsLoading)
                    GameFlowController.Instance.StartFirstDay();
                yield return null;
            }
            Assert.IsFalse(viewer.Rotation.IsRotating, "Queued D-pad rotation did not settle.");
        }

        private static IEnumerator WaitForInspectionScenes(int expected)
        {
            float deadline = Time.realtimeSinceStartup + 5;
            while (InspectionScenes() != expected && Time.realtimeSinceStartup < deadline)
            {
                if (SceneManager.GetActiveScene().name == CampaignScenes.Prologue && !GameFlowController.Instance.IsLoading)
                    GameFlowController.Instance.StartFirstDay();
                yield return null;
            }
            yield return null;
            Assert.AreEqual(expected, InspectionScenes(), "Workbench leaked its inspection scene.");
        }

        private static int InspectionScenes()
        {
            int count = 0;
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).name.StartsWith("Inspect_Runtime_", StringComparison.Ordinal)) count++;
            return count;
        }

        private static void AssertModelInFrame(DollInspector3D viewer)
        {
            foreach (var renderer in viewer.VisualRoot.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.enabled) continue;
                Bounds bounds = renderer.bounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 world = bounds.center + Vector3.Scale(bounds.extents,
                        new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1));
                    Vector3 viewport = viewer.ViewCamera.WorldToViewportPoint(world);
                    Assert.That(viewport.x, Is.InRange(0f, 1f), renderer.name + " horizontally clipped.");
                    Assert.That(viewport.y, Is.InRange(0f, 1f), renderer.name + " vertically clipped.");
                    Assert.That(viewport.z, Is.InRange(viewer.ViewCamera.nearClipPlane, viewer.ViewCamera.farClipPlane));
                }
            }
        }

        private static IEnumerator CaptureWorkbench(string name)
        {
            var canvas = GameObject.Find("NightShiftCanvas").GetComponent<Canvas>();
            var camera = Camera.main;
            Assert.IsNotNull(camera);
            var previousMode = canvas.renderMode;
            var previousCamera = canvas.worldCamera;
            float previousDistance = canvas.planeDistance;
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            var target = new RenderTexture(1600, 900, 24);
            var pixels = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            target.Create();
            try
            {
                camera.targetTexture = target;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1;
                yield return null;
                Canvas.ForceUpdateCanvases();
                foreach (var secondary in Camera.allCameras)
                    if (secondary != camera && secondary.targetTexture != null)
                        RenderPipeline.SubmitRenderRequest(secondary,
                            new UniversalRenderPipeline.SingleCameraRequest { destination = secondary.targetTexture });
                RenderPipeline.SubmitRenderRequest(camera,
                    new UniversalRenderPipeline.SingleCameraRequest { destination = target });
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
                pixels.Apply();
                string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/WorkbenchScreens"));
                Directory.CreateDirectory(directory);
                File.WriteAllBytes(Path.Combine(directory, name + ".png"), pixels.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previousActive;
                canvas.renderMode = previousMode; canvas.worldCamera = previousCamera; canvas.planeDistance = previousDistance;
                camera.targetTexture = previousTarget;
                target.Release(); Object.Destroy(target); Object.Destroy(pixels);
            }
        }
    }
}
