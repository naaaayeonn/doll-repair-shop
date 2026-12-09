using TMPro;
using System.IO;
using DollShop.View;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace DollShop.Editor
{
    [InitializeOnLoad] public static class RulebookPrefabBuilder
    {
        public const string AssetPath="Assets/_Project/Resources/UI/RulebookPanel.prefab";
        static RulebookPrefabBuilder() { EditorApplication.delayCall += Ensure; }
        public static void Ensure()
        {
            if(File.Exists(AssetPath) || EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(Resources.Load<TextAsset>("RulebookText")==null) { EditorApplication.delayCall+=Ensure; return; }
            Build();
        }
        [MenuItem("Doll Shop/UI/Build Rulebook Prefab")]
        public static void Build()
        {
            var words=RulebookText.Load(); var ui=new ShopUi();
            var root=new GameObject("RulebookPreview",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            var canvas=root.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=root.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution=new Vector2(1920,1080); scaler.matchWidthOrHeight=.5f;
            var veil=ui.Panel("RulebookPanel",root.transform,0,0,1,1,new Color(.10f,.08f,.06f,.82f)); veil.raycastTarget=true;
            var paper=ui.Panel("RulebookPaper",veil.transform,.17f,.12f,.66f,.76f,ShopUi.Paper,true);
            ShopUi.Box("PaperTexture",paper.transform,0,0,1,1).gameObject.AddComponent<StorybookInk>().Kind=StorybookInk.Drawing.Paper;
            ui.Panel("Binding",paper.transform,.035f,.05f,.006f,.90f,ShopUi.Wood);
            var heading=ui.Label("RulebookHeading",paper.transform,words.title,.09f,.83f,.65f,.095f,36);
            var day=ui.Label("RulebookDay",paper.transform,string.Format(words.day,1),.76f,.85f,.16f,.06f,22,null,TextAnchor.MiddleRight);
            var placement=ui.Label("RulebookPlacement",paper.transform,words.body,.09f,.74f,.82f,.06f,22);
            var viewport=ui.Panel("RulebookViewport",paper.transform,.09f,.28f,.82f,.43f,new Color(0,0,0,0));
            viewport.raycastTarget=true; viewport.gameObject.AddComponent<RectMask2D>();
            var body=ui.Label("RulebookBody",viewport.transform,"",0,0,1,1,30,ShopUi.Ink,TextAnchor.UpperLeft);
            body.richText=false; body.lineSpacing=35f; body.overflowMode=TextOverflowModes.Overflow;
            body.rectTransform.anchorMin=new Vector2(0,1); body.rectTransform.anchorMax=Vector2.one; body.rectTransform.pivot=new Vector2(.5f,1);
            body.rectTransform.sizeDelta=new Vector2(0,360);
            var scroll=viewport.gameObject.AddComponent<ScrollRect>(); scroll.viewport=viewport.rectTransform; scroll.content=body.rectTransform;
            scroll.horizontal=false; scroll.movementType=ScrollRect.MovementType.Clamped;
            var hint=ui.Label("RulebookHint",paper.transform,words.readHint,.09f,.20f,.82f,.055f,18);
            var prev=ui.Button("RulebookPrevious",paper.transform,words.previous,.09f,.10f,.16f,.075f,null);
            var next=ui.Button("RulebookNext",paper.transform,words.next,.75f,.10f,.16f,.075f,null);
            var counter=ui.Label("RulebookCounter",paper.transform,"1 / 3",.35f,.10f,.30f,.075f,22,null,TextAnchor.MiddleCenter);
            var confirm=ui.Button("RulebookConfirm",veil.transform,words.confirm,.34f,.025f,.32f,.065f,null,ShopUi.Sage);
            var close=ui.Button("RulebookClose",veil.transform,words.close,.84f,.82f,.13f,.065f,null);
            var panel=veil.gameObject.AddComponent<RulebookPanel>();
            panel.Configure(heading,day,placement,body,counter,hint,scroll,prev,next,confirm,close);
            // TBD: game_spec 8장 — editable placeholder layout until the final rulebook handoff.
            var db=DollShop.Core.Spec.GameSpecDatabase.Load(); if(db!=null && db.rules.Length>0)body.text=db.rules[0].text;
            Directory.CreateDirectory(Path.GetDirectoryName(AssetPath)); PrefabUtility.SaveAsPrefabAsset(root,AssetPath);
            Object.DestroyImmediate(root); AssetDatabase.SaveAssets();
        }
    }
}
