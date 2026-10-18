using System.Collections;
using System.Collections.Generic;
using System.IO;
using DollShop.Core;
using DollShop.View;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DollShop.PlayTests
{
    public sealed class DriveDollPlayTests
    {
        private GameObject host;
        private static readonly string[] Variants = { "RABBIT", "BEAR", "FROG", "SQUIRREL", "SHEEP" };

        [UnitySetUp] public IEnumerator SetUp()
        {
            if (GameFlowController.Instance != null) Object.Destroy(GameFlowController.Instance.gameObject);
            yield return null;
            SaveSystem.NewGame();
            yield return SceneManager.LoadSceneAsync("Title");
            yield return null;
            host = new GameObject("DriveModelTest", typeof(RectTransform), typeof(RawImage));
        }

        [UnityTearDown] public IEnumerator TearDown()
        {
            Object.Destroy(host);
            yield return null;
            yield return null;
        }

        [UnityTest] public IEnumerator AllFiveModelsRenderAndReleaseTheirInspectionScenes()
        {
            var viewer = host.AddComponent<DollInspector3D>();
            viewer.Configure(host.GetComponent<RawImage>());
            foreach (string variant in Variants)
            {
                var prefab = DollModelLibrary.LoadPrefab(variant);
                Assert.IsNotNull(prefab, variant);
                Assert.AreSame(prefab, DollModelLibrary.LoadPrefab("VAR_" + variant + "_01"));
                var portrait = Resources.Load<Texture2D>(DollModelLibrary.PortraitResourcePath(variant));
                Assert.IsNotNull(portrait, variant + " portrait is missing.");
                var expectedMeshes = Meshes(prefab);
                viewer.OpenVariant(variant);
                yield return null;
                var stage = GameObject.Find("InspectionStage");
                foreach (var filter in stage.GetComponentsInChildren<MeshFilter>())
                {
                    Assert.IsTrue(expectedMeshes.Contains(filter.sharedMesh), variant + " used another doll's geometry.");
                    Assert.AreEqual(30, filter.gameObject.layer);
                }
                var pivot = stage.transform.Find("Doll");
                Assert.Greater(pivot.GetComponentsInChildren<Renderer>().Length, 0);
                Capture(GameObject.Find("InspectionCamera").GetComponent<Camera>(), variant.ToLowerInvariant() + "-front");
                int turns = 0;
                System.Action onTurn = () => turns++;
                viewer.OnFullTurn += onTurn;
                viewer.Rotate(new Vector2(900, 0));
                Capture(GameObject.Find("InspectionCamera").GetComponent<Camera>(), variant.ToLowerInvariant() + "-rear");
                viewer.Rotate(new Vector2(900, 0));
                Assert.AreEqual(1, turns);
                viewer.Zoom(1.5f);
                Assert.That(pivot.localScale.x, Is.EqualTo(1.5f).Within(.001f));
                viewer.OnFullTurn -= onTurn;
                viewer.Close();
                yield return null;
                yield return null;
                Assert.IsNull(host.GetComponent<RawImage>().texture);
                Assert.IsNull(GameObject.Find("InspectionStage"));
                for (int i = 0; i < SceneManager.sceneCount; i++)
                    Assert.IsFalse(SceneManager.GetSceneAt(i).name.StartsWith("Inspect_Runtime_"));
            }
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator InspectorKeepsModelProportionsWhenDisplayIsResized()
        {
            var viewer=host.AddComponent<DollInspector3D>();
            var display=host.GetComponent<RawImage>();
            viewer.Configure(display);
            viewer.OpenVariant("SHEEP");
            foreach(var size in new[] { new Vector2(700,350), new Vector2(350,700) })
            {
                display.rectTransform.sizeDelta=size;
                yield return null;
                var camera=GameObject.Find("InspectionCamera").GetComponent<Camera>();
                var center=GameObject.Find("InspectionStage").transform.position+Vector3.up*.8f;
                Vector3 origin=camera.WorldToViewportPoint(center);
                Vector3 right=camera.WorldToViewportPoint(center+Vector3.right);
                Vector3 up=camera.WorldToViewportPoint(center+Vector3.up);
                float horizontalPixels=(right.x-origin.x)*size.x;
                float verticalPixels=(up.y-origin.y)*size.y;
                Assert.That(horizontalPixels/verticalPixels,Is.EqualTo(1).Within(.001f),
                    "Equal world distances must occupy equal UI pixels, without stretching the doll.");
                foreach(var renderer in GameObject.Find("InspectionStage").GetComponentsInChildren<Renderer>())
                {
                    var bounds=renderer.bounds;
                    for(int x=0;x<2;x++) for(int y=0;y<2;y++) for(int z=0;z<2;z++)
                    {
                        var corner=new Vector3(x==0?bounds.min.x:bounds.max.x,
                            y==0?bounds.min.y:bounds.max.y,z==0?bounds.min.z:bounds.max.z);
                        var point=camera.WorldToViewportPoint(corner);
                        Assert.That(point.x,Is.InRange(0f,1f));
                        Assert.That(point.y,Is.InRange(0f,1f));
                    }
                }
            }
            viewer.Close();
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator RealOrderSequenceShowsFiveMatchingDollsInCctvAndAfterReopen()
        {
            var config = JsonUtility.FromJson<ShiftConfig>(Resources.Load<TextAsset>("W3ShiftConfig").text);
            config.abnormalChance = 0;
            config.passiveDrainPerSecond = 0;
            var session = new ShiftSession(config, 23);
            var seen = new HashSet<string>();
            while (seen.Count < Variants.Length && session.Current != null)
            {
                if (!seen.Add(session.Current.Template.variant)) { session.Reject(); continue; }
                Assert.IsTrue(session.Accept());
                while (session.Phase == ShiftPhase.Repair)
                {
                    if (session.CurrentRepairAction == RepairAction.Prepare)
                        Assert.IsTrue(session.PrepareStep(session.Current.Id, session.RepairStep));
                    else Assert.IsTrue(session.CompleteRepairStep(session.Current.Id, session.RepairStep, 100));
                }
                session.Move(RoomId.SHOWROOM);
                Assert.IsTrue(session.Place(seen.Count - 1));
                session.Move(RoomId.WORKSHOP);
            }
            CollectionAssert.AreEquivalent(Variants, seen);
            var feed = host.AddComponent<CctvRoomFeed>();
            feed.Bind(host.GetComponent<RawImage>(), session);
            feed.Refresh(RoomId.SHOWROOM);
            yield return null;
            AssertCctvModels(seen);
            Capture(GameObject.Find("SurveillanceCamera").GetComponent<Camera>(), "five-dolls-cctv");
            var renderers = GameObject.Find("SurveillanceStage").GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < 8; i++) feed.Refresh(RoomId.SHOWROOM);
            yield return null;
            CollectionAssert.AreEqual(renderers, GameObject.Find("SurveillanceStage").GetComponentsInChildren<Renderer>(true),
                "Refreshing unchanged slots must reuse the existing model instances.");
            host.SetActive(false);
            yield return null;
            yield return null;
            Assert.IsNull(feed.Texture);
            host.SetActive(true);
            yield return null;
            AssertCctvModels(seen);
            Assert.IsNotNull(feed.Texture);

            // Door models were created beneath an inactive room. Verify their framing after
            // the actual wandering state makes that room visible, including session rebinding.
            var checkpoint = session.Capture();
            foreach (var slot in checkpoint.slots)
            {
                if (slot.order == null || slot.order.id == 0) continue;
                slot.order.oddity = Oddity.Wander;
                slot.incidentActive = true;
                slot.approachStage = 2;
            }
            feed.Bind(host.GetComponent<RawImage>(), ShiftSession.Restore(config, checkpoint));
            feed.Refresh(RoomId.FRONT);
            yield return null;
            var entrance = GameObject.Find("EntranceStage");
            Assert.IsNotNull(entrance);
            int doorCount = 0;
            var doorPositions = new HashSet<Vector3>();
            foreach (Transform child in entrance.transform)
            {
                if (child.name != "DisplayDoll" || !child.gameObject.activeSelf) continue;
                Assert.IsTrue(doorPositions.Add(child.localPosition),
                    "Wandering dolls must keep separate positions at the entrance.");
                var pieces = child.GetComponentsInChildren<Renderer>();
                var bounds = pieces[0].bounds;
                foreach (var piece in pieces) bounds.Encapsulate(piece.bounds);
                Assert.That(bounds.size.y, Is.EqualTo(.78f).Within(.01f));
                Assert.That(bounds.min.y, Is.EqualTo(child.position.y).Within(.01f));
                doorCount++;
            }
            Assert.AreEqual(Variants.Length, doorCount);
            Capture(GameObject.Find("SurveillanceCamera").GetComponent<Camera>(), "five-dolls-door");
            LogAssert.NoUnexpectedReceived();
        }

        private static void AssertCctvModels(IEnumerable<string> variants)
        {
            var shelf = GameObject.Find("ShowroomStage");
            Assert.IsNotNull(shelf);
            var displayed = Meshes(shelf);
            foreach (string variant in variants)
                foreach (var expected in Meshes(DollModelLibrary.LoadPrefab(variant)))
                    Assert.IsTrue(displayed.Contains(expected), variant + " is missing from the shelf.");
            foreach (var filter in shelf.GetComponentsInChildren<MeshFilter>())
                Assert.AreEqual(29, filter.gameObject.layer);
        }

        private static HashSet<Mesh> Meshes(GameObject value)
        {
            var result = new HashSet<Mesh>();
            foreach (var filter in value.GetComponentsInChildren<MeshFilter>(true))
                if (filter.sharedMesh != null) result.Add(filter.sharedMesh);
            Assert.IsNotEmpty(result);
            return result;
        }

        private static void Capture(Camera camera, string name)
        {
            var target = camera.targetTexture;
            Assert.IsNotNull(target);
            var previous = RenderTexture.active;
            var pixels = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            try
            {
                RenderPipeline.SubmitRenderRequest(camera,
                    new UniversalRenderPipeline.SingleCameraRequest { destination = target });
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                pixels.Apply();
                string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/DriveDollScreens"));
                Directory.CreateDirectory(directory);
                byte[] png = pixels.EncodeToPNG();
                Assert.Greater(png.Length, 10000, name + " appears empty.");
                File.WriteAllBytes(Path.Combine(directory, name + ".png"), png);
            }
            finally { RenderTexture.active = previous; Object.Destroy(pixels); }
        }
    }
}
