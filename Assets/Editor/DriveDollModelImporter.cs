using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using DollShop.View;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace DollShop.Editor
{
    /// <summary>
    /// One-time editor conversion of the supplied static GLB snapshots. No GLB parsing runs in a build.
    /// Supports the supplied indexed triangle geometry, node matrices/TRS and linear vertex colors.
    /// </summary>
    public static class DriveDollModelImporter
    {
        private const string Root = "Assets/_Project/Art/DriveDolls";
        private const string Prefabs = "Assets/_Project/Resources/DollModels/Drive";
        private const string Portraits = "Assets/_Project/Resources/DollPortraits";
        private static readonly string[] Sources = { "bunny_repair", "teddy_bear_repair", "frog_repair", "squirrel_repair", "sheep_repair" };
        private static readonly string[] Names = { "Rabbit", "Bear", "Frog", "Squirrel", "Sheep" };

        [MenuItem("Doll Shop/3D/Rebuild Drive Doll Models")]
        public static void Rebuild()
        {
            Directory.CreateDirectory(Prefabs);
            Directory.CreateDirectory(Portraits);
            Directory.CreateDirectory(Root + "/Generated");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var shader = Shader.Find("DollShop/Drive Doll Lit");
            if (shader == null) throw new InvalidOperationException("Drive Doll Lit shader is missing.");
            for (int i = 0; i < Sources.Length; i++)
            {
                var glb = new Glb(Root + "/Source/" + Sources[i] + ".glb");
                var prefab = Build(glb, Names[i], new[] { "teddy_bear" }, shader);
                RenderPortrait(prefab, Names[i].ToLowerInvariant());
                if (i == 0)
                    Build(glb, "RepairSupplies", new[] { "stuffing_bag", "pin_basket", "thread_spool", "needle" }, shader);
            }
            UpdateRegistry();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("Drive dolls imported: Rabbit, Bear, Frog, Squirrel, Sheep, RepairSupplies and five transparent portraits. Cloth sheen uses a URP approximation.");
        }

        private static void UpdateRegistry()
        {
            const string path = "Assets/_Project/Resources/AssetRegistry.asset";
            var registry = AssetDatabase.LoadAssetAtPath<AssetRegistry>(path);
            if (registry == null) throw new InvalidOperationException("AssetRegistry is missing: " + path);
            var entries = new List<AssetRegistry.DollVariantEntry>(registry.dollVariants ?? System.Array.Empty<AssetRegistry.DollVariantEntry>());
            foreach (string name in Names)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/" + name + ".prefab");
                string canonical = name.ToUpperInvariant();
                foreach (string key in new[] { canonical, "VAR_" + canonical + "_01" })
                {
                    var entry = entries.Find(item => item != null && item.key == key);
                    if (entry == null) { entry = new AssetRegistry.DollVariantEntry { key = key }; entries.Add(entry); }
                    entry.prefab = prefab;
                }
            }
            registry.dollVariants = entries.ToArray();
            EditorUtility.SetDirty(registry);
        }

        private static GameObject Build(Glb source, string name, string[] nodeNames, Shader shader)
        {
            string output = Root + "/Generated/" + name;
            Directory.CreateDirectory(output);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var groups = new SortedDictionary<int, Geometry>();
            foreach (string nodeName in nodeNames)
                source.ReadSubtree(nodeName, groups);
            if (groups.Count == 0) throw new InvalidDataException(name + " has no triangle geometry.");
            var root = new GameObject(name);
            int vertices = 0, triangles = 0;
            try
            {
                foreach (var pair in groups)
                {
                    var geometry = pair.Value;
                    string stem = "Material_" + pair.Key.ToString("D2", CultureInfo.InvariantCulture);
                    var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(output + "/" + stem + ".asset");
                    if (mesh == null)
                    {
                        mesh = new Mesh();
                        AssetDatabase.CreateAsset(mesh, output + "/" + stem + ".asset");
                    }
                    else mesh.Clear();
                    mesh.name = name + "_" + stem;
                    mesh.indexFormat = geometry.positions.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                    mesh.SetVertices(geometry.positions);
                    mesh.SetNormals(geometry.normals);
                    mesh.SetUVs(0, geometry.uv);
                    mesh.SetColors(geometry.colors);
                    mesh.SetTriangles(geometry.triangles, 0, true);
                    mesh.RecalculateBounds();
                    EditorUtility.SetDirty(mesh);
                    var material = source.MakeMaterial(pair.Key, shader, output + "/" + stem + ".mat");
                    var part = new GameObject(material.name, typeof(MeshFilter), typeof(MeshRenderer));
                    part.transform.SetParent(root.transform, false);
                    part.GetComponent<MeshFilter>().sharedMesh = mesh;
                    part.GetComponent<MeshRenderer>().sharedMaterial = material;
                    vertices += geometry.positions.Count;
                    triangles += geometry.triangles.Count / 3;
                }
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, Prefabs + "/" + name + ".prefab");
                Debug.Log(name + ": " + groups.Count + " material batches, " + vertices + " vertices, " + triangles + " triangles.");
                return prefab;
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void RenderPortrait(GameObject prefab, string name)
        {
            const int size = 512;
            var preview = new PreviewRenderUtility();
            Texture2D image = null;
            RenderTexture thumbnail = null;
            RenderTexture previous = RenderTexture.active;
            try
            {
                var instance = Object.Instantiate(prefab);
                preview.AddSingleGO(instance);
                var renderers = instance.GetComponentsInChildren<Renderer>();
                Bounds bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
                float radius = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                var camera = preview.camera;
                preview.BeginPreview(new Rect(0, 0, size, size), GUIStyle.none);
                camera.orthographic = true;
                camera.orthographicSize = Mathf.Max(bounds.extents.x, bounds.extents.y) * 1.15f;
                camera.aspect = 1;
                camera.ResetProjectionMatrix();
                camera.nearClipPlane = Mathf.Max(.001f, radius * .01f);
                camera.farClipPlane = Mathf.Max(10, radius * 10);
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.clear;
                camera.allowHDR = false;
                camera.transform.position = bounds.center + new Vector3(0, 0, -radius * 4);
                camera.transform.LookAt(bounds.center);
                preview.ambientColor = new Color(.32f, .32f, .32f, 1);
                preview.lights[0].intensity = 1.1f;
                preview.lights[0].transform.rotation = Quaternion.Euler(35, -35, 0);
                preview.lights[1].intensity = .65f;
                preview.lights[1].transform.rotation = Quaternion.Euler(20, 130, 0);
                preview.Render(true);
                var rendered = preview.EndPreview() as RenderTexture;
                if (rendered == null) throw new InvalidOperationException("Portrait render failed: " + name);
                // Preview rects use editor points, so a 125% DPI display produces a 640px RT.
                // Resample the whole render instead of cropping its lower-left 512px region.
                thumbnail = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                Graphics.Blit(rendered, thumbnail);
                RenderTexture.active = thumbnail;
                image = new Texture2D(size, size, TextureFormat.RGBA32, false, false);
                image.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                image.Apply();
                string path = Portraits + "/" + name + ".png";
                File.WriteAllBytes(path, image.EncodeToPNG());
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.maxTextureSize = size;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
            finally
            {
                RenderTexture.active = previous;
                if (thumbnail != null) RenderTexture.ReleaseTemporary(thumbnail);
                if (image != null) Object.DestroyImmediate(image);
                preview.Cleanup();
            }
        }

        private sealed class Geometry
        {
            internal readonly List<Vector3> positions = new List<Vector3>();
            internal readonly List<Vector3> normals = new List<Vector3>();
            internal readonly List<Vector2> uv = new List<Vector2>();
            internal readonly List<Color> colors = new List<Color>();
            internal readonly List<int> triangles = new List<int>();
        }

        private sealed class Glb
        {
            private readonly Dictionary<string, object> document;
            private readonly byte[] binary;
            private readonly List<object> nodes, meshes, accessors, views, materials;
            private readonly int[] parents;

            internal Glb(string path)
            {
                byte[] data = File.ReadAllBytes(path);
                if (data.Length < 20 || BitConverter.ToUInt32(data, 0) != 0x46546c67 ||
                    BitConverter.ToUInt32(data, 4) != 2 || BitConverter.ToUInt32(data, 8) != data.Length)
                    throw new InvalidDataException("Invalid GLB 2 header: " + path);
                string json = null;
                for (int offset = 12; offset < data.Length;)
                {
                    if (offset + 8 > data.Length) throw new InvalidDataException("Truncated GLB chunk.");
                    int length = checked((int)BitConverter.ToUInt32(data, offset));
                    uint type = BitConverter.ToUInt32(data, offset + 4);
                    offset += 8;
                    if (length > data.Length - offset) throw new InvalidDataException("GLB chunk exceeds file length.");
                    if (type == 0x4e4f534a) json = Encoding.UTF8.GetString(data, offset, length).TrimEnd('\0', ' ');
                    else if (type == 0x004e4942)
                    {
                        binary = new byte[length];
                        Buffer.BlockCopy(data, offset, binary, 0, length);
                    }
                    offset += length;
                }
                if (json == null || binary == null) throw new InvalidDataException("GLB JSON or BIN chunk is missing.");
                document = (Dictionary<string, object>)new JsonReader(json).Read();
                nodes = Array(document, "nodes"); meshes = Array(document, "meshes");
                accessors = Array(document, "accessors"); views = Array(document, "bufferViews");
                materials = Array(document, "materials");
                if (Array(document, "skins").Count > 0 || Array(document, "animations").Count > 0 || Array(document, "images").Count > 0)
                    throw new InvalidDataException("This snapshot importer only supports static GLB geometry without textures/animation.");
                parents = new int[nodes.Count];
                for (int i = 0; i < parents.Length; i++) parents[i] = -1;
                for (int i = 0; i < nodes.Count; i++)
                    foreach (object child in Array(ObjectAt(nodes, i), "children")) parents[Convert.ToInt32(child)] = i;
            }

            internal void ReadSubtree(string name, SortedDictionary<int, Geometry> groups)
            {
                int index = -1;
                for (int i = 0; i < nodes.Count; i++)
                    if (Text(ObjectAt(nodes, i), "name") == name)
                    {
                        if (index >= 0) throw new InvalidDataException("Duplicate GLB node: " + name);
                        index = i;
                    }
                if (index < 0) throw new InvalidDataException("Missing GLB node: " + name);
                var ancestry = new Stack<int>();
                for (int current = parents[index]; current >= 0; current = parents[current])
                {
                    ancestry.Push(current);
                    if (ancestry.Count > nodes.Count) throw new InvalidDataException("Cyclic GLB node graph.");
                }
                Matrix4x4 transform = Matrix4x4.identity;
                while (ancestry.Count > 0) transform *= NodeMatrix(ObjectAt(nodes, ancestry.Pop()));
                Traverse(index, transform, groups, new HashSet<int>());
            }

            private void Traverse(int index, Matrix4x4 parent, SortedDictionary<int, Geometry> groups, HashSet<int> path)
            {
                if (!path.Add(index)) throw new InvalidDataException("Cyclic GLB node graph.");
                var node = ObjectAt(nodes, index);
                Matrix4x4 transform = parent * NodeMatrix(node);
                int meshIndex = Integer(node, "mesh", -1);
                if (meshIndex >= 0)
                    foreach (object item in Array(ObjectAt(meshes, meshIndex), "primitives"))
                        ReadPrimitive((Dictionary<string, object>)item, transform, groups);
                foreach (object child in Array(node, "children")) Traverse(Convert.ToInt32(child), transform, groups, path);
                path.Remove(index);
            }

            private void ReadPrimitive(Dictionary<string, object> primitive, Matrix4x4 transform, SortedDictionary<int, Geometry> groups)
            {
                if (Integer(primitive, "mode", 4) != 4) throw new InvalidDataException("Only TRIANGLES are supported.");
                int material = Integer(primitive, "material", -1);
                if (!groups.TryGetValue(material, out var geometry)) groups.Add(material, geometry = new Geometry());
                var attributes = Child(primitive, "attributes");
                float[][] positions = Floats(Integer(attributes, "POSITION", -1));
                float[][] normals = Floats(Integer(attributes, "NORMAL", -1));
                float[][] uv = Floats(Integer(attributes, "TEXCOORD_0", -1));
                float[][] colors = Floats(Integer(attributes, "COLOR_0", -1));
                if (positions == null || normals == null || normals.Length != positions.Length ||
                    (uv != null && uv.Length != positions.Length) || (colors != null && colors.Length != positions.Length))
                    throw new InvalidDataException("Missing or mismatched GLB vertex attributes.");
                int first = geometry.positions.Count;
                Matrix4x4 normalMatrix = transform.inverse.transpose;
                for (int i = 0; i < positions.Length; i++)
                {
                    Vector3 position = transform.MultiplyPoint3x4(Vector(positions[i]));
                    Vector3 normal = normalMatrix.MultiplyVector(Vector(normals[i])).normalized;
                    position.z = -position.z; normal.z = -normal.z;
                    geometry.positions.Add(position); geometry.normals.Add(normal);
                    geometry.uv.Add(uv == null ? Vector2.zero : new Vector2(uv[i][0], uv[i][1]));
                    geometry.colors.Add(colors == null ? Color.white : new Color(colors[i][0], colors[i][1], colors[i][2], colors[i].Length > 3 ? colors[i][3] : 1));
                }
                int[] indices = Indices(Integer(primitive, "indices", -1), positions.Length);
                if (indices.Length % 3 != 0) throw new InvalidDataException("Triangle index count is not divisible by three.");
                bool flip = transform.determinant >= 0;
                for (int i = 0; i < indices.Length; i += 3)
                {
                    geometry.triangles.Add(first + indices[i]);
                    geometry.triangles.Add(first + indices[i + (flip ? 2 : 1)]);
                    geometry.triangles.Add(first + indices[i + (flip ? 1 : 2)]);
                }
            }

            private float[][] Floats(int index)
            {
                if (index < 0) return null;
                var accessor = ObjectAt(accessors, index);
                int components = ComponentCount(Text(accessor, "type"));
                int count = Integer(accessor, "count");
                int type = Integer(accessor, "componentType");
                bool normalized = Flag(accessor, "normalized");
                AccessorLayout(accessor, components, out int start, out int stride);
                var result = new float[count][];
                for (int i = 0; i < count; i++)
                {
                    result[i] = new float[components];
                    for (int component = 0; component < components; component++)
                        result[i][component] = (float)Component(start + i * stride + component * ComponentSize(type), type, normalized);
                }
                return result;
            }

            private int[] Indices(int index, int vertices)
            {
                if (index < 0)
                {
                    var sequential = new int[vertices];
                    for (int i = 0; i < vertices; i++) sequential[i] = i;
                    return sequential;
                }
                var accessor = ObjectAt(accessors, index);
                int type = Integer(accessor, "componentType");
                if (Text(accessor, "type") != "SCALAR" || (type != 5121 && type != 5123 && type != 5125))
                    throw new InvalidDataException("Unsupported GLB index accessor.");
                AccessorLayout(accessor, 1, out int start, out int stride);
                var result = new int[Integer(accessor, "count")];
                for (int i = 0; i < result.Length; i++)
                {
                    result[i] = checked((int)Component(start + i * stride, type, false));
                    if (result[i] < 0 || result[i] >= vertices) throw new InvalidDataException("GLB index exceeds vertex count.");
                }
                return result;
            }

            private void AccessorLayout(Dictionary<string, object> accessor, int components, out int start, out int stride)
            {
                if (accessor.ContainsKey("sparse")) throw new InvalidDataException("Sparse accessors are unsupported.");
                var view = ObjectAt(views, Integer(accessor, "bufferView", -1));
                if (Integer(view, "buffer") != 0) throw new InvalidDataException("External GLB buffers are unsupported.");
                int element = components * ComponentSize(Integer(accessor, "componentType"));
                int viewStart = Integer(view, "byteOffset");
                int accessorStart = Integer(accessor, "byteOffset");
                int viewLength = Integer(view, "byteLength");
                int count = Integer(accessor, "count");
                start = checked(viewStart + accessorStart);
                stride = Integer(view, "byteStride", element);
                long end = accessorStart + (long)Math.Max(0, count - 1) * stride + (count == 0 ? 0 : element);
                if (viewStart < 0 || accessorStart < 0 || count < 0 || stride < element || end > viewLength || (long)viewStart + viewLength > binary.Length)
                    throw new InvalidDataException("GLB accessor exceeds its buffer view.");
            }

            private double Component(int offset, int type, bool normalized)
            {
                switch (type)
                {
                    case 5120: { int value = (sbyte)binary[offset]; return normalized ? Math.Max(-1, value / 127.0) : value; }
                    case 5121: return normalized ? binary[offset] / 255.0 : binary[offset];
                    case 5122: { int value = BitConverter.ToInt16(binary, offset); return normalized ? Math.Max(-1, value / 32767.0) : value; }
                    case 5123: { int value = BitConverter.ToUInt16(binary, offset); return normalized ? value / 65535.0 : value; }
                    case 5125: { uint value = BitConverter.ToUInt32(binary, offset); return normalized ? value / 4294967295.0 : value; }
                    case 5126: return BitConverter.ToSingle(binary, offset);
                    default: throw new InvalidDataException("Unsupported GLB component type: " + type);
                }
            }

            internal Material MakeMaterial(int index, Shader shader, string path)
            {
                var data = index < 0 ? new Dictionary<string, object>() : ObjectAt(materials, index);
                var pbr = Child(data, "pbrMetallicRoughness");
                var sheen = Child(Child(data, "extensions"), "KHR_materials_sheen");
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null) { material = new Material(shader); AssetDatabase.CreateAsset(material, path); }
                material.name = Text(data, "name", "Default");
                material.shader = shader;
                material.SetColor("_BaseColor", LinearColor(Array(pbr, "baseColorFactor"), Color.white).gamma);
                material.SetFloat("_Metallic", Number(pbr, "metallicFactor", 1));
                material.SetFloat("_Smoothness", 1 - Number(pbr, "roughnessFactor", 1));
                material.SetColor("_SheenColor", LinearColor(Array(sheen, "sheenColorFactor"), Color.black).gamma);
                material.SetFloat("_SheenRoughness", Number(sheen, "sheenRoughnessFactor", 0));
                material.SetFloat("_Cull", Flag(data, "doubleSided") ? 0 : 2);
                material.enableInstancing = true;
                EditorUtility.SetDirty(material);
                return material;
            }
        }

        private static Matrix4x4 NodeMatrix(Dictionary<string, object> node)
        {
            var values = Array(node, "matrix");
            if (values.Count > 0)
            {
                if (values.Count != 16) throw new InvalidDataException("GLB matrix must have 16 elements.");
                var result = new Matrix4x4();
                for (int column = 0; column < 4; column++)
                    for (int row = 0; row < 4; row++) result[row, column] = Convert.ToSingle(values[column * 4 + row]);
                return result;
            }
            var position = Array(node, "translation"); var scale = Array(node, "scale"); var rotation = Array(node, "rotation");
            return Matrix4x4.TRS(position.Count == 0 ? Vector3.zero : Vector(position),
                rotation.Count == 0 ? Quaternion.identity : new Quaternion(Convert.ToSingle(rotation[0]), Convert.ToSingle(rotation[1]), Convert.ToSingle(rotation[2]), Convert.ToSingle(rotation[3])),
                scale.Count == 0 ? Vector3.one : Vector(scale));
        }
        private static Vector3 Vector(float[] values) => new Vector3(values[0], values[1], values[2]);
        private static Vector3 Vector(List<object> values) => new Vector3(Convert.ToSingle(values[0]), Convert.ToSingle(values[1]), Convert.ToSingle(values[2]));
        private static int ComponentSize(int type)
        {
            switch (type) { case 5120: case 5121: return 1; case 5122: case 5123: return 2; case 5125: case 5126: return 4; default: throw new InvalidDataException("Unknown GLB component type."); }
        }
        private static int ComponentCount(string type)
        {
            switch (type) { case "SCALAR": return 1; case "VEC2": return 2; case "VEC3": return 3; case "VEC4": return 4; default: throw new InvalidDataException("Unknown GLB accessor type."); }
        }
        private static Color LinearColor(List<object> values, Color fallback) => values.Count < 3 ? fallback : new Color(Convert.ToSingle(values[0]), Convert.ToSingle(values[1]), Convert.ToSingle(values[2]), values.Count > 3 ? Convert.ToSingle(values[3]) : 1);
        private static Dictionary<string, object> ObjectAt(List<object> values, int index)
        {
            if (index < 0 || index >= values.Count) throw new InvalidDataException("GLB array index out of range.");
            return (Dictionary<string, object>)values[index];
        }
        private static Dictionary<string, object> Child(Dictionary<string, object> data, string key) => data.TryGetValue(key, out var value) ? (Dictionary<string, object>)value : new Dictionary<string, object>();
        private static List<object> Array(Dictionary<string, object> data, string key) => data.TryGetValue(key, out var value) ? (List<object>)value : new List<object>();
        private static string Text(Dictionary<string, object> data, string key, string fallback = "") => data.TryGetValue(key, out var value) ? (string)value : fallback;
        private static int Integer(Dictionary<string, object> data, string key, int fallback = 0) => data.TryGetValue(key, out var value) ? Convert.ToInt32(value) : fallback;
        private static float Number(Dictionary<string, object> data, string key, float fallback) => data.TryGetValue(key, out var value) ? Convert.ToSingle(value) : fallback;
        private static bool Flag(Dictionary<string, object> data, string key) => data.TryGetValue(key, out var value) && (bool)value;

        // Deliberately local: no package or runtime dependency is needed to read these source files.
        private sealed class JsonReader
        {
            private readonly string text;
            private int cursor;
            internal JsonReader(string text) { this.text = text; }
            internal object Read()
            {
                object result = Value(); WhiteSpace();
                if (cursor != text.Length) throw Error("Unexpected trailing JSON");
                return result;
            }
            private object Value()
            {
                WhiteSpace();
                if (cursor >= text.Length) throw Error("Unexpected end of JSON");
                char token = text[cursor];
                if (token == '"') return String();
                if (token == '{')
                {
                    cursor++; var result = new Dictionary<string, object>(); WhiteSpace();
                    if (Take('}')) return result;
                    do { WhiteSpace(); string key = String(); WhiteSpace(); Require(':'); result.Add(key, Value()); WhiteSpace(); } while (Take(','));
                    Require('}'); return result;
                }
                if (token == '[')
                {
                    cursor++; var result = new List<object>(); WhiteSpace();
                    if (Take(']')) return result;
                    do { result.Add(Value()); WhiteSpace(); } while (Take(','));
                    Require(']'); return result;
                }
                if (Literal("true")) return true;
                if (Literal("false")) return false;
                if (Literal("null")) return null;
                int start = cursor;
                while (cursor < text.Length && "-+0123456789.eE".IndexOf(text[cursor]) >= 0) cursor++;
                if (start == cursor || !double.TryParse(text.Substring(start, cursor - start), NumberStyles.Float, CultureInfo.InvariantCulture, out double number))
                    throw Error("Invalid JSON value");
                return number;
            }
            private string String()
            {
                Require('"'); var result = new StringBuilder();
                while (cursor < text.Length)
                {
                    char value = text[cursor++];
                    if (value == '"') return result.ToString();
                    if (value == '\\')
                    {
                        if (cursor >= text.Length) throw Error("Truncated JSON escape");
                        value = text[cursor++];
                        switch (value)
                        {
                            case '"': case '\\': case '/': break;
                            case 'b': value = '\b'; break; case 'f': value = '\f'; break;
                            case 'n': value = '\n'; break; case 'r': value = '\r'; break; case 't': value = '\t'; break;
                            case 'u':
                                if (cursor + 4 > text.Length) throw Error("Truncated Unicode escape");
                                value = (char)int.Parse(text.Substring(cursor, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture); cursor += 4; break;
                            default: throw Error("Invalid JSON escape");
                        }
                    }
                    result.Append(value);
                }
                throw Error("Unterminated JSON string");
            }
            private bool Literal(string value)
            {
                if (cursor + value.Length > text.Length || string.CompareOrdinal(text, cursor, value, 0, value.Length) != 0) return false;
                cursor += value.Length; return true;
            }
            private void WhiteSpace() { while (cursor < text.Length && char.IsWhiteSpace(text[cursor])) cursor++; }
            private bool Take(char value) { if (cursor >= text.Length || text[cursor] != value) return false; cursor++; return true; }
            private void Require(char value) { if (!Take(value)) throw Error("Expected " + value); }
            private InvalidDataException Error(string message) => new InvalidDataException(message + " at JSON offset " + cursor + ".");
        }
    }
}
