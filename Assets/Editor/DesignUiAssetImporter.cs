using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using DollShop.View;
using UnityEditor;
using UnityEngine;

namespace DollShop.Editor
{
    public sealed class DesignUiAssetImporter : AssetPostprocessor
    {
        private const string Destination = "Assets/_Project/Resources/DesignUI";

        [Serializable] private sealed class FigSource
        {
            public string sourceSha256;
            public FigArtwork[] assets;
        }
        [Serializable] private sealed class FigArtwork
        {
            public string archiveEntry;
            public string runtimePath;
            public string sha256;
        }

        // Reproducible extraction of the reviewed designer handoff. The manifest
        // records Figma node/image relationships; no Figma login is required.
        [MenuItem("Doll Shop/Design UI/Restore Bundled Figma Artwork")]
        public static void RestoreFigmaArtwork()
        {
            const string source = "Assets/_Project/Art/DesignUI/";
            var manifest = JsonUtility.FromJson<FigSource>(File.ReadAllText(source + "fig-source.json"));
            byte[] original = File.ReadAllBytes(source + "Source/DesignUI.fig");
            if (!string.Equals(Sha256(original), manifest.sourceSha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("The FIG differs from the reviewed source manifest.");
            var artwork = new Dictionary<string, byte[]>();
            using (var stream = new MemoryStream(original))
            using (var archive = new ZipArchive(stream, ZipArchiveMode.Read))
            {
                foreach (var asset in manifest.assets)
                {
                    if (string.IsNullOrEmpty(asset.runtimePath)) continue;
                    string name = Path.GetFileName(asset.runtimePath);
                    if (asset.runtimePath != Destination + "/" + name ||
                        !DesignUiAssets.TryParseId(Path.GetFileNameWithoutExtension(name), out _))
                        throw new InvalidDataException("Unexpected artwork destination: " + asset.runtimePath);
                    var entry = archive.GetEntry(asset.archiveEntry);
                    if (entry == null) throw new InvalidDataException("Missing FIG image: " + asset.archiveEntry);
                    using (var input = entry.Open())
                    using (var output = new MemoryStream())
                    {
                        input.CopyTo(output);
                        byte[] bytes = output.ToArray();
                        if (!string.Equals(Sha256(bytes), asset.sha256, StringComparison.OrdinalIgnoreCase))
                            throw new InvalidDataException("FIG image checksum mismatch: " + name);
                        artwork.Add(asset.runtimePath, bytes);
                    }
                }
            }
            // Validate all entries before replacing any artwork. Preserve .meta GUIDs.
            Directory.CreateDirectory(Destination);
            foreach (var asset in artwork) File.WriteAllBytes(asset.Key, asset.Value);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (string path in artwork.Keys)
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                Configure(importer);
                importer.SaveAndReimport();
            }
            if (!EditorApplication.isPlaying) DesignUiAssets.Reload();
            Debug.Log($"Design UI: restored {artwork.Count} original PNGs from the bundled FIG.");
        }

        private static string Sha256(byte[] bytes)
        {
            using (var hash = SHA256.Create())
                return BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }

        [MenuItem("Doll Shop/Design UI/Import PNG Folder...")]
        public static void ImportFolder()
        {
            string source = EditorUtility.OpenFolderPanel("디자인팀에서 내보낸 PNG 폴더", "", "");
            if (string.IsNullOrEmpty(source)) return;
            try
            {
                // Validate both folders before copying anything. Keep an existing asset's
                // path and .meta so reimporting an updated export preserves its GUID.
                var originals = FindArtwork(source);
                if (originals.Count == 0)
                {
                    EditorUtility.DisplayDialog("Design UI", "01–13, 18–22 번호로 시작하는 PNG가 없습니다.", "확인");
                    return;
                }
                string destination = Path.GetFullPath(Path.Combine(Application.dataPath, "_Project/Resources/DesignUI"));
                var existing = Directory.Exists(destination) ? FindArtwork(destination) : new Dictionary<DesignUiAsset, string>();
                Directory.CreateDirectory(destination);
                var importedPaths = new List<string>();
                foreach (var original in originals)
                {
                    string target = existing.TryGetValue(original.Key, out var current) ? current :
                        Path.Combine(destination, Path.GetFileName(original.Value));
                    if (!string.Equals(Path.GetFullPath(original.Value), Path.GetFullPath(target), StringComparison.OrdinalIgnoreCase))
                        File.Copy(original.Value, target, true);
                    importedPaths.Add(Destination + "/" + Path.GetRelativePath(destination, target).Replace('\\', '/'));
                }
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                foreach (string path in importedPaths)
                {
                    var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (importer == null) throw new InvalidOperationException("PNG를 읽을 수 없습니다: " + path);
                    Configure(importer);
                    importer.SaveAndReimport();
                }
                if (!EditorApplication.isPlaying) DesignUiAssets.Reload();
                Debug.Log($"Design UI: imported {importedPaths.Count} PNG files into {Destination}. Navigation artwork 14–17 was excluded.");
                EditorUtility.DisplayDialog("Design UI", $"PNG {importedPaths.Count}개를 가져왔습니다.\n14–17번은 제외했습니다.\nPlay를 새로 시작하면 적용됩니다.", "확인");
            }
            catch (Exception error)
            {
                Debug.LogError("Design UI import failed: " + error.Message);
                EditorUtility.DisplayDialog("Design UI 가져오기 실패", error.Message, "확인");
            }
        }

        private static Dictionary<DesignUiAsset, string> FindArtwork(string folder)
        {
            var files = new Dictionary<DesignUiAsset, string>();
            foreach (string path in Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
            {
                if (!string.Equals(Path.GetExtension(path), ".png", StringComparison.OrdinalIgnoreCase) ||
                    !DesignUiAssets.TryParseId(Path.GetFileNameWithoutExtension(path), out var id)) continue;
                if (files.TryGetValue(id, out var previous))
                    throw new InvalidOperationException($"{(int)id:00}번 PNG가 두 개 이상입니다. 하나만 남긴 뒤 다시 가져오세요.\n{previous}\n{path}");
                files.Add(id, path);
            }
            return files;
        }

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Destination + "/", StringComparison.Ordinal) ||
                !string.Equals(Path.GetExtension(assetPath), ".png", StringComparison.OrdinalIgnoreCase) ||
                !DesignUiAssets.TryParseId(Path.GetFileNameWithoutExtension(assetPath), out _)) return;
            Configure((TextureImporter)assetImporter);
        }

        private static void Configure(TextureImporter importer)
        {
            DesignUiAssets.TryParseId(Path.GetFileNameWithoutExtension(importer.assetPath), out var id);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.sRGBTexture = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = id == DesignUiAsset.Background ? 4096 : 2048;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.isReadable = false;
        }
    }
}
