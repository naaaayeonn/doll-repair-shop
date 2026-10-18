using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;
using DollShop.View;

namespace DollShop.PlayTests
{
    public sealed partial class W5FlowPlayTests
    {
        [UnityTest] public IEnumerator LoadingFrameBlocksDuplicateStart()
        {
            var loading=GameFlowController.Instance.GetComponentInChildren<LoadingScreen>(true);
            loading.Show(); loading.SetProgress(.45f); yield return Capture("loading"); loading.Hide();
            Button("NewGame").onClick.Invoke(); Assert.IsTrue(GameFlowController.Instance.IsLoading);
            Assert.IsNotNull(GameObject.Find("LoadingScreen"));
            GameFlowController.Instance.StartNewGame(); yield return WaitForScene("Shop_Main");
            Assert.AreEqual(1,Object.FindObjectsByType<NightShiftController>(FindObjectsSortMode.None).Length);
            Assert.IsNull(GameObject.Find("LoadingScreen")); LogAssert.NoUnexpectedReceived();
        }
        private static IEnumerator Capture(string name,bool includeShop=false)
        {
            string directory=Path.GetFullPath(Path.Combine(Application.dataPath,"../Logs/W5Screens")); Directory.CreateDirectory(directory);
            var canvases=new List<Canvas> { GameObject.Find("W5Canvas").GetComponent<Canvas>() };
            if(includeShop) canvases.Insert(0,GameObject.Find("NightShiftCanvas").GetComponent<Canvas>());
            var camera=Camera.main; Assert.IsNotNull(camera);
            var previousTarget=camera.targetTexture; var previousActive=RenderTexture.active;
            var target=new RenderTexture(1600,900,24); var pixels=new Texture2D(1600,900,TextureFormat.RGB24,false); target.Create();
            try {
                camera.targetTexture=target;
                foreach(var canvas in canvases) { canvas.renderMode=RenderMode.ScreenSpaceCamera; canvas.worldCamera=camera; canvas.planeDistance=1; }
                yield return null; Canvas.ForceUpdateCanvases();
                RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest { destination=target });
                RenderTexture.active=target; pixels.ReadPixels(new Rect(0,0,1600,900),0,0); pixels.Apply();
                File.WriteAllBytes(Path.Combine(directory,name+".png"),pixels.EncodeToPNG());
            } finally {
                RenderTexture.active=previousActive;
                foreach(var canvas in canvases) if(canvas!=null) { canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.worldCamera=null; }
                camera.targetTexture=previousTarget; target.Release(); Object.Destroy(target); Object.Destroy(pixels);
            }
        }
    }
}
