using System.IO;
using DollShop.View;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace DollShop.Editor
{
    [InitializeOnLoad] public static class OpeningStoryPrefabBuilder
    {
        public const string AssetPath="Assets/_Project/Resources/UI/OpeningStoryPanel.prefab";
        static OpeningStoryPrefabBuilder(){EditorApplication.delayCall+=Ensure;}
        public static void Ensure(){if(!File.Exists(AssetPath)&&!EditorApplication.isPlayingOrWillChangePlaymode)Build();}
        [MenuItem("Doll Shop/UI/Build Opening Story Prefab")]
        public static void Build()
        {
            var ui=new ShopUi();var root=new GameObject("OpeningStoryPreview",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            root.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);
            var panel=ui.Panel("OpeningStoryPanel",root.transform,0,0,1,1,Color.white);panel.raycastTarget=true;
            var art=ui.Panel("StoryArtwork",panel.transform,0,.36f,1,.64f,Color.white);
            var dialog=ui.Panel("StoryDialog",panel.transform,.025f,.025f,.95f,.32f,Color.white,true);
            var speaker=ui.Label("StorySpeaker",dialog.transform,"",.025f,.80f,.60f,.15f,25,Color.black);
            var body=ui.Label("StoryBody",dialog.transform,"",.025f,.15f,.64f,.62f,28,Color.black,TextAnchor.UpperLeft);body.supportRichText=false;
            var next=ui.Button("StoryNext",dialog.transform,"",.72f,.13f,.25f,.22f,null,Color.white);
            var choices=new Button[2];for(int i=0;i<2;i++)choices[i]=ui.Button("StoryChoice"+i,dialog.transform,"",.69f,.50f-i*.30f,.29f,.24f,null,Color.white);
            var records=ui.Button("StoryRecords",panel.transform,"",.87f,.92f,.10f,.055f,null,Color.white);
            panel.gameObject.AddComponent<StorySequencePlayer>().Configure(art,speaker,body,next,records,choices);
            // White areas are intentional placeholders for the pending design delivery, not generated illustrations.
            Directory.CreateDirectory(Path.GetDirectoryName(AssetPath));PrefabUtility.SaveAsPrefabAsset(root,AssetPath);Object.DestroyImmediate(root);AssetDatabase.SaveAssets();
        }
    }
    public sealed class OpeningStoryArtImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if(!assetPath.StartsWith("Assets/_Project/Resources/StoryArt/"))return;
            var importer=(TextureImporter)assetImporter;importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.alphaIsTransparency=true;
        }
    }
}
