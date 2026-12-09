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
    public sealed class RabbitModelPlayTests
    {
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            if (GameFlowController.Instance != null)
                Object.Destroy(GameFlowController.Instance.gameObject);
            yield return null;
            SaveSystem.UseDirectory(Path.GetFullPath(Path.Combine(Application.dataPath,
                "../Logs/RabbitPlaySaves", Guid.NewGuid().ToString("N"))));
            SaveSystem.NewGame();
            yield return SceneManager.LoadSceneAsync("Title");
            yield return null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            var viewer = Object.FindFirstObjectByType<DollInspector3D>();
            if (viewer != null) viewer.Close();
            yield return WaitForInspectionSceneCount(0);
        }

        [UnityTest]
        public IEnumerator RabbitRepairPreservesImportedModelAndInspectionControls()
        {
            yield return StartShift();
            var session = GameFlowController.Instance.Shop.Session;
            Assert.AreEqual("RABBIT", session.Current.Template.variant);
            Assert.AreEqual(ShiftPhase.Review, session.Phase);

            Click("Inspect");
            yield return null;
            AssertImportedRabbit(false);
            var viewer = Object.FindFirstObjectByType<DollInspector3D>();
            var doll = GameObject.Find("InspectionStage").transform.Find("Doll");
            yield return CaptureInspection("damaged-front");

            Quaternion front = doll.localRotation;
            Click("InspectRotateRight");
            Assert.Greater(Quaternion.Angle(front, doll.localRotation), 80);
            Click("InspectRotateRight");
            yield return CaptureInspection("damaged-rear");
            viewer.Zoom(1.5f);
            Assert.That(doll.localScale.x, Is.EqualTo(1.5f).Within(.001f));
            viewer.Zoom(1f / 1.5f);
            Click("InspectRotateRight");
            Click("InspectRotateRight");
            Assert.IsTrue(session.Current.TurnedAround,
                "The imported doll must still emit the full-turn observation.");

            Click("CloseInspect");
            yield return WaitForInspectionSceneCount(0);
            Assert.IsFalse(viewer.IsOpen);
            Assert.IsNull(viewer.GetComponent<RawImage>().texture);
            Assert.IsNull(GameObject.Find("InspectionStage"));

            // Reopening must create one stage and reset the inspection pose.
            Click("Inspect");
            yield return WaitForInspectionSceneCount(1);
            AssertImportedRabbit(false);
            doll = GameObject.Find("InspectionStage").transform.Find("Doll");
            Assert.That(Quaternion.Angle(Quaternion.identity, doll.localRotation), Is.LessThan(.01f));
            Assert.AreEqual(Vector3.one, doll.localScale);
            Click("CloseInspect");
            yield return WaitForInspectionSceneCount(0);

            Click("Accept");
            Click("Prepare");
            yield return null;
            yield return SurfaceRepairTestDriver.CompleteCurrentStep(GameFlowController.Instance.Shop);
            Assert.AreEqual(ShiftPhase.ReadyToPlace, session.Phase);
            Assert.IsTrue(Button("Inspect").interactable,
                "The finished doll must remain inspectable before placement.");

            Click("Inspect");
            yield return null;
            AssertImportedRabbit(true);
            yield return CaptureInspection("repaired-front");
            Click("InspectRotateRight");
            Click("InspectRotateRight");
            yield return CaptureInspection("repaired-rear");
            Click("CloseInspect");
            yield return WaitForInspectionSceneCount(0);
            Assert.AreEqual(ShiftPhase.ReadyToPlace, session.Phase);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator ContinueReadyToPlaceRestoresRepairedRabbit()
        {
            yield return StartShift();
            var session = GameFlowController.Instance.Shop.Session;
            int orderId = session.Current.Id;
            Click("Accept");
            Click("Prepare");
            Assert.IsTrue(session.SubmitRepair(orderId, 100));
            Assert.AreEqual(ShiftPhase.ReadyToPlace, session.Phase);
            Click("Pause");
            Click("SaveToTitle");
            yield return WaitForScene("Title");
            Click("ContinueGame");
            yield return WaitForScene("Day01");

            var restored = GameFlowController.Instance.Shop.Session;
            Assert.AreEqual(orderId, restored.Current.Id);
            Assert.AreEqual(ShiftPhase.ReadyToPlace, restored.Phase);
            Assert.IsTrue(Button("Inspect").interactable);
            Click("Inspect");
            yield return null;
            AssertImportedRabbit(true);
            Click("CloseInspect");
            yield return WaitForInspectionSceneCount(0);
            LogAssert.NoUnexpectedReceived();
        }

        private static Button Button(string name)
        {
            var target = GameObject.Find(name);
            Assert.IsNotNull(target, "Missing active button: " + name);
            return target.GetComponent<Button>();
        }

        private static void Click(string name)
        {
            var button = Button(name);
            Assert.IsTrue(button.interactable, "Button is unavailable: " + name);
            button.onClick.Invoke();
        }

        private static IEnumerator StartShift()
        {
            Click("NewGame");
            yield return WaitForScene("Day01");
            Assert.IsNotNull(GameFlowController.Instance.Shop);
        }

        private static IEnumerator WaitForScene(string name)
        {
            float deadline = Time.realtimeSinceStartup + 15;
            while ((SceneManager.GetActiveScene().name != name || GameFlowController.Instance.IsLoading) &&
                Time.realtimeSinceStartup < deadline)
            {
                if (name == "Day01" && SceneManager.GetActiveScene().name == CampaignScenes.Prologue && !GameFlowController.Instance.IsLoading)
                    GameFlowController.Instance.StartFirstDay();
                yield return null;
            }
            yield return null;
            Assert.AreEqual(name, SceneManager.GetActiveScene().name);
            Assert.IsFalse(GameFlowController.Instance.IsLoading);
        }

        private static int InspectionSceneCount()
        {
            int count = 0;
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).name.StartsWith("Inspect_Runtime_", StringComparison.Ordinal)) count++;
            return count;
        }

        private static IEnumerator WaitForInspectionSceneCount(int expected)
        {
            float deadline = Time.realtimeSinceStartup + 5;
            while (InspectionSceneCount() != expected && Time.realtimeSinceStartup < deadline)
                yield return null;
            // Destroy and scene unload are deferred; allow the stage to finish releasing its texture.
            yield return null;
            Assert.AreEqual(expected, InspectionSceneCount(), "Inspection scene leaked across close/reopen.");
        }

        private static void AssertImportedRabbit(bool repaired)
        {
            var stage = GameObject.Find("InspectionStage");
            Assert.IsNotNull(stage);
            Assert.AreEqual(1, InspectionSceneCount());
            var source = Resources.Load<GameObject>("DollModels/Drive/Rabbit");
            Assert.IsNotNull(source);
            var expectedMeshes = new HashSet<Mesh>();
            foreach (var filter in source.GetComponentsInChildren<MeshFilter>(true))
                expectedMeshes.Add(filter.sharedMesh);
            var meshes = stage.GetComponentsInChildren<MeshFilter>();
            Assert.IsNotEmpty(meshes, "Inspection must display the supplied rabbit mesh.");
            foreach (var filter in meshes)
            {
                Assert.AreEqual(30, filter.gameObject.layer);
                Assert.IsTrue(expectedMeshes.Contains(filter.sharedMesh), "Unexpected placeholder geometry.");
                Assert.Greater(filter.sharedMesh.vertexCount, 0);
                foreach (var material in filter.GetComponent<Renderer>().sharedMaterials)
                {
                    Assert.IsNotNull(material);
                    Assert.IsNotNull(material.shader);
                    Assert.IsTrue(material.shader.isSupported);
                }
            }
            // The October source supplies one static snapshot for each animal.
            // Both repair phases use that source while the phase/save/input tests stay intact.
        }

        private static IEnumerator CaptureInspection(string name)
        {
            yield return null;
            var camera = GameObject.Find("InspectionCamera").GetComponent<Camera>();
            var target = camera.targetTexture;
            Assert.IsNotNull(target);
            var previousActive = RenderTexture.active;
            var pixels = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            try
            {
                // Batch mode has no displayed backbuffer; capture the actual inspector render texture.
                RenderPipeline.SubmitRenderRequest(camera,
                    new UniversalRenderPipeline.SingleCameraRequest { destination = target });
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                pixels.Apply();
                string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/RabbitScreens"));
                Directory.CreateDirectory(directory);
                string path = Path.Combine(directory, name + ".png");
                File.WriteAllBytes(path, pixels.EncodeToPNG());
                Assert.Greater(new FileInfo(path).Length, 10000, "The rabbit capture appears empty.");
            }
            finally
            {
                RenderTexture.active = previousActive;
                Object.Destroy(pixels);
            }
        }
    }
}
