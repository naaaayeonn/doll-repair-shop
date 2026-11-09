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
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DollShop.PlayTests
{
    /// <summary>Exercises the same screen-to-mesh input route used by a player's pointer.</summary>
    internal static class SurfaceRepairTestDriver
    {
        public static PointerEventData Pointer(RepairWorkbenchPanel panel, int target, int pointerId = -1)
            => PointerAt(panel, panel.Surface.GetTargetWorldPoint(target), pointerId);

        public static PointerEventData PointerAt(RepairWorkbenchPanel panel, Vector3 world, int pointerId = -1)
        {
            Canvas.ForceUpdateCanvases();
            var raw = panel.Viewer.GetComponent<RawImage>();
            Vector3 viewport = panel.Viewer.ViewCamera.WorldToViewportPoint(world);
            Assert.Greater(viewport.z, 0, "A repair target must be in front of the workbench camera.");
            Vector2 normalized = new Vector2((viewport.x - raw.uvRect.x) / raw.uvRect.width,
                (viewport.y - raw.uvRect.y) / raw.uvRect.height);
            Vector2 local = raw.rectTransform.rect.min + Vector2.Scale(raw.rectTransform.rect.size, normalized);
            var canvas = raw.canvas;
            Camera eventCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            return new PointerEventData(EventSystem.current) {
                pointerId = pointerId, button = PointerEventData.InputButton.Left,
                position = RectTransformUtility.WorldToScreenPoint(eventCamera, raw.transform.TransformPoint(local))
            };
        }

        public static void AssertReceivesPointer(RepairWorkbenchPanel panel, int target)
        {
            var pointer = Pointer(panel, target);
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            Assert.IsNotEmpty(hits, "The 3D doll must have a live UI input surface.");
            Assert.AreSame(panel.Surface.gameObject,
                ExecuteEvents.GetEventHandler<IPointerDownHandler>(hits[0].gameObject),
                "The mesh target is covered by another UI element: " + hits[0].gameObject.name);
            Assert.IsTrue(panel.Viewer.TryScreenPointToRay(pointer.position, null, out Ray ray));
            Assert.Less(Vector3.Cross(panel.Surface.GetTargetWorldPoint(target) - ray.origin, ray.direction).magnitude,
                .002f, "The screen pointer ray must pass through the actual mesh target.");
        }

        public static IEnumerator CompleteCurrentStep(NightShiftController shop)
        {
            var panel = shop.Workbench;
            Assert.IsTrue(panel.IsOpen, "Interactive order steps must open the 3D workbench.");
            int step = shop.Session.RepairStep;
            yield return CompleteTask(panel);
            Assert.IsTrue(shop.Session.Phase == ShiftPhase.ReadyToPlace || shop.Session.RepairStep > step,
                "A completed 3D surface task must advance exactly one order step.");
        }

        public static IEnumerator CompleteTask(RepairWorkbenchPanel panel)
        {
            var surface = panel.Surface;
            Assert.IsTrue(surface.HasActiveTask);
            panel.Toolbox.SelectTool(surface.RequiredTool);
            RepairTool tool = surface.RequiredTool;
            int targetCount = surface.TargetCount;
            Assert.Greater(targetCount, 0);
            int completions = 0;
            Action<RepairInput> completed = _ => completions++;
            surface.OnCompleted += completed;
            try
            {
                // Keep the needle down across successive punctures, as a real sewing stroke does.
                // Dense target tolerances can accept more than one puncture per drag sample.
                for (int attempt = 0; completions == 0 && attempt <= targetCount; attempt++)
                {
                    int target = surface.CompletedTargets;
                    Assert.Less(target, targetCount);
                    Assert.IsTrue(surface.IsTargetVisible(target), "The next target is hidden: " + target);
                    var pointer = Pointer(panel, target);
                    if (tool == RepairTool.Needle && surface.IsDragging) surface.OnDrag(pointer);
                    else surface.OnPointerDown(pointer);
                    if (tool == RepairTool.Button)
                    {
                        float deadline = Time.realtimeSinceStartup + 2.5f;
                        while (completions == 0 && surface.CompletedTargets == target &&
                            Time.realtimeSinceStartup < deadline) yield return null;
                    }
                    else if (tool == RepairTool.Scissors)
                    {
                        var offset = PointerAt(panel, surface.GetTargetWorldPoint(target) +
                            panel.Viewer.DollPivot.TransformVector(Vector3.right * .025f));
                        surface.OnDrag(offset);
                        if (completions == 0 && surface.CompletedTargets == target) surface.OnDrag(pointer);
                    }
                    if (tool != RepairTool.Needle || completions > 0) surface.OnPointerUp(pointer);
                    if (completions == 0)
                        Assert.Greater(surface.CompletedTargets, target, "Pointer did not repair target " + target);
                }
                Assert.AreEqual(1, completions, "A complete surface task must report exactly one result.");
            }
            finally { surface.OnCompleted -= completed; }
        }

        public static IEnumerator WaitForRotation(DollInspector3D viewer)
        {
            float deadline = Time.realtimeSinceStartup + 6;
            while (viewer.Rotation.IsRotating && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsFalse(viewer.Rotation.IsRotating);
        }

        public static IEnumerator Capture(string name)
        {
            // Let the toolbox drawer and selectable colour transitions settle before the still.
            // Active needle gestures remain held, so the working tool is captured on the mesh.
            yield return new WaitForSecondsRealtime(.3f);
            var canvas = GameObject.Find("NightShiftCanvas").GetComponent<Canvas>();
            var camera = Camera.main;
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
                string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/SurfaceRepairScreens"));
                Directory.CreateDirectory(directory);
                string path = Path.Combine(directory, name + ".png");
                File.WriteAllBytes(path, pixels.EncodeToPNG());
                Assert.Greater(new FileInfo(path).Length, 10000, "The 3D workbench capture appears empty.");
            }
            finally
            {
                RenderTexture.active = previousActive;
                canvas.renderMode = previousMode;
                canvas.worldCamera = previousCamera;
                canvas.planeDistance = previousDistance;
                camera.targetTexture = previousTarget;
                target.Release();
                Object.Destroy(target);
                Object.Destroy(pixels);
            }
        }
    }
}
