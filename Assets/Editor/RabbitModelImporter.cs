using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace DollShop.Editor
{
    /// <summary>Rebuilds the two W2 rabbit snapshots using shared URP materials.</summary>
    public static class RabbitModelImporter
    {
        private const string Root = "Assets/_Project/Art/Rabbit";
        private const string Source = Root + "/Source/";
        private const string Prefabs = "Assets/_Project/Resources/DollModels";

        [MenuItem("Doll Shop/3D/Rebuild Rabbit Models")]
        public static void Rebuild()
        {
            Directory.CreateDirectory(Root + "/Materials");
            Directory.CreateDirectory(Prefabs);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var albedo = Texture("Albedo", true, false);
            var normal = Texture("Normal", false, true);
            var metallic = Texture("MetallicSmoothness", false, false);
            Texture("Roughness", false, false); // Preserved source; URP uses packed smoothness alpha.
            var materials = new Dictionary<string, Material>();
            var fabric = Material("M_Rabbit_Fabric_Game", Color.white, 1);
            fabric.SetTexture("_BaseMap", albedo);
            fabric.SetTexture("_BumpMap", normal);
            fabric.SetTexture("_MetallicGlossMap", metallic);
            fabric.SetFloat("_BumpScale", 1);
            fabric.SetFloat("_SmoothnessTextureChannel", 0);
            fabric.EnableKeyword("_NORMALMAP");
            fabric.EnableKeyword("_METALLICSPECGLOSSMAP");
            EditorUtility.SetDirty(fabric);
            materials.Add(fabric.name, fabric);
            // Linear diffuse values and roughness-derived smoothness from the supplied FBX.
            Add(materials, "M_Repair_OuterCloth", new Color(.7835378f,.3231432f,.3967552f), .35f);
            Add(materials, "M_Repair_InsideCloth", new Color(.1169707f,.0395462f,.0578054f), .15f);
            Add(materials, "M_Repair_Cotton", new Color(.9130986f,.8468732f,.7454042f), .08f);
            Add(materials, "M_Repair_LooseThread", new Color(.1946178f,.0109601f,.0318960f), .65f);
            Add(materials, "M_Repair_Button", new Color(.8713671f,.7083758f,.5149177f), .7f);
            Add(materials, "M_Rabbit_Glossy_Black", Color.black, .98f);
            Snapshot("Damaged", materials);
            Snapshot("Repaired", materials);
            AssetDatabase.SaveAssets();
            Debug.Log("Rabbit import complete: two snapshot prefabs, seven URP materials, four source textures.");
        }

        private static Texture2D Texture(string suffix, bool srgb, bool normal)
        {
            string path = Source + "Doll_Rabbit_" + suffix + ".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("Missing rabbit texture: " + path);
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = srgb;
            importer.convertToNormalmap = false;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = false;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = 1024;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Material Material(string name, Color color, float smoothness)
        {
            string path = Root + "/Materials/" + name + ".mat";
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("URP Lit shader is unavailable.");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) { material = new Material(shader) { name = name }; AssetDatabase.CreateAsset(material, path); }
            material.shader = shader;
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", 0);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Surface", 0);
            // Thin cloth and seam strips have no thickness in the authored asset.
            material.SetFloat("_Cull", 0);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void Add(Dictionary<string, Material> materials, string name, Color linear, float smoothness)
        {
            materials.Add(name, Material(name, linear.gamma, smoothness));
        }

        private static void Snapshot(string state, Dictionary<string, Material> materials)
        {
            string path = Source + "Doll_Rabbit_Repair_" + state + ".fbx";
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) throw new InvalidOperationException("Missing rabbit FBX: " + path);
            importer.globalScale = 1;
            importer.useFileScale = true;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.optimizeGameObjects = false;
            importer.importAnimation = true;
            importer.addCollider = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            foreach (var pair in materials)
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key), pair.Value);
            importer.SaveAndReimport();
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var root = new GameObject("Rabbit" + state);
            try
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(source);
                model.transform.SetParent(root.transform, false);
                foreach (var animator in model.GetComponentsInChildren<Animator>(true)) animator.enabled = false;
                foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
                    foreach (var material in renderer.sharedMaterials)
                        if (material == null || material.shader.name != "Universal Render Pipeline/Lit")
                            throw new InvalidOperationException("Unmapped rabbit material on " + renderer.name);
                PrefabUtility.SaveAsPrefabAsset(root, Prefabs + "/Rabbit" + state + ".prefab");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
    }
}
