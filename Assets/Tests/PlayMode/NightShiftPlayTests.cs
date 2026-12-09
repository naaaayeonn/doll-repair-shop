using System.Collections;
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

namespace DollShop.PlayTests
{
    public sealed partial class NightShiftPlayTests
    {
        private static Button Button(string name) => GameObject.Find(name).GetComponent<Button>();
        [UnityTest]
        public IEnumerator ShopDisplaysAndOrderReachesSettlement()
        {
            yield return SceneManager.LoadSceneAsync("Shop_Main");
            yield return null; yield return null;
            var controller=Object.FindFirstObjectByType<NightShiftController>();
            Assert.IsNotNull(controller); Assert.IsNotNull(controller.Session);
            Assert.IsNotNull(GameObject.Find("NightShiftCanvas"));
            Assert.IsNotNull(Resources.Load<Font>("Fonts/NotoSansKR-Regular"));
            Button("Inspect").onClick.Invoke(); yield return null;
            var viewer=Object.FindFirstObjectByType<DollInspector3D>();
            Assert.IsTrue(viewer.IsOpen); Assert.IsNotNull(GameObject.Find("DollRender").GetComponent<RawImage>().texture);
            Button("CloseInspect").onClick.Invoke(); yield return null; yield return null;
            Assert.IsFalse(viewer.IsOpen);
            Button("Accept").onClick.Invoke(); Button("Prepare").onClick.Invoke();
            yield return null;
            Assert.IsTrue(controller.Workbench.IsOpen);
            SurfaceRepairTestDriver.AssertReceivesPointer(controller.Workbench,0);
            yield return SurfaceRepairTestDriver.CompleteCurrentStep(controller);
            Assert.AreEqual(ShiftPhase.ReadyToPlace,controller.Session.Phase);
            controller.Navigate(RoomId.SHOWROOM); yield return new WaitForSeconds(.4f);
            Button("ShelfSlot_4").onClick.Invoke();
            Assert.IsNotNull(controller.Session.Slots[4]); Assert.Greater(controller.Session.Money,0);
            int paid=controller.Session.Money; Button("ShelfSlot_4").onClick.Invoke(); Assert.AreEqual(paid,controller.Session.Money);
            controller.Navigate(RoomId.WORKSHOP); yield return new WaitForSeconds(.4f);
            Button("OpenCctv").onClick.Invoke(); yield return null;
            Assert.IsTrue(controller.Session.WatchedRoom.HasValue);
            Button("CloseCctv").onClick.Invoke(); Assert.IsNull(controller.Session.WatchedRoom);
            controller.Session.Advance(400); yield return null;
            Assert.IsNotNull(controller.Session.Report); Assert.IsTrue(GameObject.Find("Settlement").activeInHierarchy);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator CapturePlayableScreens()
        {
            yield return SceneManager.LoadSceneAsync("Shop_Main"); yield return null; yield return null;
            Screen.SetResolution(1600,900,false);
            yield return new WaitForSeconds(.3f);
            yield return Capture("workshop");
            Button("ReadRequest").onClick.Invoke(); yield return null;
            yield return Capture("storybook");
            Button("JournalRulesTab").onClick.Invoke(); yield return null;
            yield return Capture("storybook-rules");
            Button("CloseJournal").onClick.Invoke(); yield return null;
            Button("Inspect").onClick.Invoke();
            yield return new WaitForSeconds(.25f);
            yield return Capture("inspect");
            Button("CloseInspect").onClick.Invoke();
            var controller=Object.FindFirstObjectByType<NightShiftController>();
            controller.Navigate(RoomId.SHOWROOM); yield return new WaitForSeconds(.4f);
            yield return Capture("showroom");
            controller.Navigate(RoomId.WORKSHOP); yield return new WaitForSeconds(.4f);
            Button("OpenCctv").onClick.Invoke(); yield return null;
            yield return Capture("cctv");
        }

        [UnityTest]
        public IEnumerator StorybookAndFourCamerasPreserveInteractiveState()
        {
            yield return SceneManager.LoadSceneAsync("Shop_Main"); yield return null; yield return null;
            var controller=Object.FindFirstObjectByType<NightShiftController>();
            Button("ReadRequest").onClick.Invoke(); yield return null;
            Assert.IsTrue(GameObject.Find("StorybookVeil").activeInHierarchy);
            float time=controller.Session.Elapsed;
            yield return new WaitForSeconds(.1f); Assert.Greater(controller.Session.Elapsed,time);
            Button("CloseJournal").onClick.Invoke(); Assert.IsTrue(controller.Session.Current.RequestRead);
            Button("Inspect").onClick.Invoke(); yield return null;
            for(int i=0;i<4;i++) Button("InspectRotateRight").onClick.Invoke();
            Assert.IsTrue(controller.Session.Current.TurnedAround);
            Button("CloseInspect").onClick.Invoke(); yield return null;
            Button("OpenCctv").onClick.Invoke(); yield return null;
            Button("CameraWorkshop").onClick.Invoke(); Assert.AreEqual(RoomId.WORKSHOP,controller.Session.WatchedRoom);
            yield return Capture("cctv-workshop");
            Button("CameraBedroom").onClick.Invoke(); Assert.AreEqual(RoomId.MYROOM,controller.Session.WatchedRoom);
            Button("CameraFront").onClick.Invoke(); Assert.AreEqual(RoomId.FRONT,controller.Session.WatchedRoom);
            Button("CloseCctv").onClick.Invoke(); Assert.IsNull(controller.Session.WatchedRoom);
            Button("ReadRequest").onClick.Invoke(); Button("JournalAccept").onClick.Invoke();
            Assert.AreEqual(ShiftPhase.Repair,controller.Session.Phase);
            Assert.IsNull(GameObject.Find("StorybookVeil"));
            LogAssert.NoUnexpectedReceived();
        }

        private static IEnumerator Capture(string name)
        {
            string directory=Path.GetFullPath(Path.Combine(Application.dataPath,"../Logs/W4Screens"));
            Directory.CreateDirectory(directory);
            string path=Path.Combine(directory,name+".png");
            // Batch mode has no presented backbuffer. Render the same canvas to a
            // texture explicitly so this test works in CI as well as the editor.
            var canvas=GameObject.Find("NightShiftCanvas").GetComponent<Canvas>();
            var camera=Camera.main;
            Assert.IsNotNull(camera);
            var previousMode=canvas.renderMode;
            var previousCamera=canvas.worldCamera;
            float previousDistance=canvas.planeDistance;
            var previousTarget=camera.targetTexture;
            var previousActive=RenderTexture.active;
            var target=new RenderTexture(1600,900,24);
            var pixels=new Texture2D(1600,900,TextureFormat.RGB24,false);
            target.Create();
            try
            {
                foreach(var secondary in Camera.allCameras)
                    if(secondary!=camera && secondary.targetTexture!=null)
                        RenderPipeline.SubmitRenderRequest(secondary,
                            new UniversalRenderPipeline.SingleCameraRequest { destination=secondary.targetTexture });
                camera.targetTexture=target;
                canvas.renderMode=RenderMode.ScreenSpaceCamera;
                canvas.worldCamera=camera;
                canvas.planeDistance=1;
                yield return null;
                Canvas.ForceUpdateCanvases();
                RenderPipeline.SubmitRenderRequest(camera,
                    new UniversalRenderPipeline.SingleCameraRequest { destination=target });
                RenderTexture.active=target;
                pixels.ReadPixels(new Rect(0,0,1600,900),0,0);
                pixels.Apply();
                File.WriteAllBytes(path,pixels.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active=previousActive;
                canvas.renderMode=previousMode;
                canvas.worldCamera=previousCamera;
                canvas.planeDistance=previousDistance;
                camera.targetTexture=previousTarget;
                target.Release();
                Object.Destroy(target);
                Object.Destroy(pixels);
            }
            Assert.IsTrue(File.Exists(path),"Screenshot was not written: "+path);
            Assert.Greater(new FileInfo(path).Length,1000,"Screenshot is empty.");
        }
    }
}
