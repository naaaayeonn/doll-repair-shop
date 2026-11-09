using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DollShop.View
{
    /// <summary>Small physical repair props in the doll pivot's local surface coordinates.</summary>
    internal sealed class SurfaceRepairVisuals : IDisposable
    {
        internal readonly struct Anchor
        {
            public readonly Vector3 Point, Normal;
            public Anchor(Vector3 point, Vector3 normal) { Point = point; Normal = normal; }
        }

        private readonly List<Material> materials = new List<Material>();
        private Material guide, active, thread, dark, silver, button, loose;
        private Transform root, tool, bladeA, bladeB;
        private GameObject[] targets, results;
        private Renderer[] markers;
        private LineRenderer[] rings;
        private Anchor[] anchors;
        private LineRenderer sewn, opening, trailing;
        private string step;
        private int completed;
        private float held;
        internal bool IsAlive => root != null && root.gameObject.activeInHierarchy;

        public SurfaceRepairVisuals()
        {
            guide = MakeMaterial(new Color(.94f, .76f, .54f));
            active = MakeMaterial(new Color(1, .77f, .13f), .1f, true);
            thread = MakeMaterial(new Color(.31f, .88f, .79f), .15f);
            dark = MakeMaterial(new Color(.12f, .055f, .045f));
            silver = MakeMaterial(new Color(.74f, .80f, .84f), .8f);
            button = MakeMaterial(new Color(.18f, .39f, .43f), .35f);
            loose = MakeMaterial(new Color(.91f, .31f, .24f));
        }

        internal void Build(Transform parent, string repairStep, List<Anchor> points)
        {
            root = parent;
            step = repairStep;
            anchors = points.ToArray();
            targets = new GameObject[anchors.Length];
            results = new GameObject[anchors.Length];
            markers = new Renderer[anchors.Length];
            rings = new LineRenderer[anchors.Length];
            sewn = opening = trailing = null;
            completed = 0; held = 0;
            for (int i = 0; i < anchors.Length; i++)
            {
                Anchor anchor = anchors[i];
                targets[i] = new GameObject("Target_" + (i + 1));
                targets[i].transform.SetParent(root, false);
                targets[i].layer = 30;
                Vector3 point = anchor.Point + anchor.Normal * .011f;
                if (step == "BUTTON")
                {
                    rings[i] = Ring("ButtonSocket", targets[i].transform, point, anchor.Normal, .045f, guide, .006f);
                    results[i] = MakeButton(root, anchor);
                }
                else if (step == "CUT")
                {
                    Tangent(anchor.Normal, out var right, out var up);
                    Line("LooseThread", targets[i].transform, new[] { point - right * .024f, point + up * .02f + anchor.Normal * .055f,
                        point + right * .022f + up * .045f + anchor.Normal * .075f, point + right * .035f + anchor.Normal * .025f }, loose, .008f);
                    rings[i] = Ring("CutHere", targets[i].transform, point, anchor.Normal, .025f, guide, .005f);
                    results[i] = Sphere("TrimmedKnot", root, point, Vector3.one * .016f, thread).gameObject;
                }
                else
                {
                    markers[i] = Sphere("NeedlePoint", targets[i].transform, point, Vector3.one * .023f, guide);
                    results[i] = Sphere("StitchKnot", root, point, Vector3.one * .013f, thread).gameObject;
                }
                results[i].SetActive(false);
            }
            if (step == "SEAM")
            {
                sewn = Line("AttachedStitches", root, Array.Empty<Vector3>(), thread, .008f);
                var center = new Vector3[anchors.Length / 2];
                for (int i = 0; i < center.Length; i++)
                    center[i] = (anchors[i * 2].Point + anchors[i * 2 + 1].Point) * .5f + anchors[i * 2].Normal * .005f;
                opening = Line("OpenSeam", root, center, dark, .014f);
            }
            CreateTool();
            Refresh(0, 0);
        }

        internal void Refresh(int count, float holdProgress)
        {
            if (!IsAlive || targets == null) return;
            completed = count; held = holdProgress;
            for (int i = 0; i < targets.Length; i++)
            {
                bool next = i == count;
                if (markers[i] != null)
                {
                    markers[i].sharedMaterial = next ? active : guide;
                    markers[i].transform.localScale = Vector3.one * (next ? .034f : .020f);
                }
                if (rings[i] != null) rings[i].sharedMaterial = next ? active : guide;
                if (results[i] != null)
                {
                    bool show = i < count || (step == "BUTTON" && next && holdProgress > 0);
                    results[i].SetActive(show);
                    if (step == "BUTTON" && show)
                        results[i].transform.localScale = Vector3.one * (i < count ? 1 : Mathf.Lerp(.75f, 1, holdProgress));
                }
                if (targets[i] != null) targets[i].SetActive(i >= count);
            }
            if (sewn != null)
            {
                sewn.positionCount = count;
                for (int i = 0; i < count; i++) sewn.SetPosition(i, anchors[i].Point + anchors[i].Normal * .013f);
                if (opening != null) opening.enabled = count < anchors.Length;
                if (opening != null && opening.enabled)
                {
                    int first = Mathf.Max(0, (count - 1) / 2);
                    opening.positionCount = anchors.Length / 2 - first;
                    for (int i = first; i < anchors.Length / 2; i++)
                        opening.SetPosition(i - first, (anchors[i * 2].Point + anchors[i * 2 + 1].Point) * .5f + anchors[i * 2].Normal * .005f);
                }
            }
        }

        internal void SetVisible(int index, bool visible)
        {
            if (!IsAlive || targets == null || index < 0 || index >= targets.Length || targets[index] == null) return;
            targets[index].SetActive(index >= completed && visible);
            // Finished parts remain physical geometry. Their depth test handles occlusion,
            // including after this task becomes history and a new task owns the visibility updates.
            if (results[index] != null)
                results[index].SetActive(index < completed || visible && step == "BUTTON" && index == completed && held > 0);
        }

        internal void ShowTool(string kind, Vector3 point, Vector3 normal, bool visible, float time)
        {
            if (!IsAlive || tool == null) return;
            tool.gameObject.SetActive(visible);
            tool.localPosition = point + normal * .035f;
            tool.localRotation = Quaternion.FromToRotation(Vector3.forward, normal);
            if (kind == "SEAM")
            {
                tool.localPosition += normal * (.008f * Mathf.Sin(time * 24));
                if (trailing != null && completed > 0)
                {
                    trailing.enabled = true;
                    Vector3 start = anchors[Mathf.Min(completed - 1, anchors.Length - 1)].Point;
                    trailing.SetPosition(0, start + normal * .013f);
                    trailing.SetPosition(1, (start + point) * .5f + normal * .08f);
                    trailing.SetPosition(2, point + normal * .035f);
                }
            }
            else if (kind == "CUT" && bladeA != null && bladeB != null)
            {
                float openingAngle = 8 + 14 * Mathf.Abs(Mathf.Sin(time * 16));
                bladeA.localRotation = Quaternion.Euler(0, 0, openingAngle);
                bladeB.localRotation = Quaternion.Euler(0, 0, -openingAngle);
            }
        }

        internal void HideTool()
        {
            if (tool != null) tool.gameObject.SetActive(false);
            if (trailing != null) trailing.enabled = false;
        }

        private void CreateTool()
        {
            tool = new GameObject("Held" + step + "Tool").transform;
            tool.SetParent(root, false); tool.gameObject.layer = 30;
            bladeA = bladeB = null;
            if (step == "SEAM")
            {
                Line("Needle", tool, new[] { Vector3.zero, new Vector3(.10f, .12f, .08f) }, silver, .011f);
                Ring("NeedleEye", tool, new Vector3(.10f, .12f, .08f), Vector3.forward, .012f, silver, .004f);
                trailing = Line("WorkingThread", root, new[] { Vector3.zero, Vector3.zero, Vector3.zero }, thread, .005f);
                trailing.enabled = false;
            }
            else if (step == "CUT")
            {
                bladeA = ScissorHalf("ScissorBladeA");
                bladeB = ScissorHalf("ScissorBladeB");
                Sphere("ScissorPivot", tool, Vector3.zero, Vector3.one * .024f, dark);
            }
            else
            {
                // The button appears at the contact point while the player's finger fixes it in place.
                Ring("PlacementPressure", tool, Vector3.zero, Vector3.forward, .055f, active, .004f);
            }
            tool.gameObject.SetActive(false);
        }

        private Transform ScissorHalf(string name)
        {
            var half = new GameObject(name).transform;
            half.SetParent(tool, false);
            Line("SteelBlade", half, new[] { new Vector3(-.075f, -.075f, 0), new Vector3(.085f, .085f, 0) }, silver, .015f);
            Ring("FingerLoop", half, new Vector3(-.095f, -.095f, 0), Vector3.forward, .034f, button, .011f);
            return half;
        }

        private GameObject MakeButton(Transform parent, Anchor anchor)
        {
            var holder = new GameObject("AttachedButton");
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = anchor.Point + anchor.Normal * .015f;
            holder.transform.localRotation = Quaternion.FromToRotation(Vector3.forward, anchor.Normal);
            Sphere("ButtonDisc", holder.transform, Vector3.zero, new Vector3(.082f, .082f, .022f), button);
            for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                    Sphere("ButtonHole", holder.transform, new Vector3(x * .012f, y * .012f, .011f), new Vector3(.010f, .010f, .004f), dark);
            Line("ButtonThread", holder.transform, new[] { new Vector3(-.012f, -.012f, .016f), new Vector3(.012f, .012f, .016f) }, thread, .005f);
            Line("ButtonThreadCross", holder.transform, new[] { new Vector3(-.012f, .012f, .017f), new Vector3(.012f, -.012f, .017f) }, thread, .005f);
            return holder;
        }

        private Material MakeMaterial(Color color, float smoothness = .12f, bool glow = false)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var material = new Material(shader) { color = color, name = "RuntimeRepair" };
            material.SetFloat("_Smoothness", smoothness);
            if (glow) { material.EnableKeyword("_EMISSION"); material.SetColor("_EmissionColor", color * .5f); }
            materials.Add(material);
            return material;
        }

        private static Renderer Sphere(string name, Transform parent, Vector3 point, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name; go.layer = 30; go.transform.SetParent(parent, false);
            go.transform.localPosition = point; go.transform.localScale = scale;
            var collider = go.GetComponent<Collider>(); collider.enabled = false; UnityEngine.Object.Destroy(collider);
            var renderer = go.GetComponent<Renderer>(); renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        private static LineRenderer Line(string name, Transform parent, Vector3[] points, Material material, float width)
        {
            var go = new GameObject(name, typeof(LineRenderer));
            go.layer = 30; go.transform.SetParent(parent, false);
            var line = go.GetComponent<LineRenderer>();
            line.useWorldSpace = false; line.sharedMaterial = material; line.positionCount = points.Length;
            line.SetPositions(points); line.startWidth = line.endWidth = width;
            line.numCornerVertices = 3; line.numCapVertices = 3;
            line.shadowCastingMode = ShadowCastingMode.Off; line.receiveShadows = false;
            line.generateLightingData = true;
            return line;
        }

        private static LineRenderer Ring(string name, Transform parent, Vector3 center, Vector3 normal, float radius, Material material, float width)
        {
            Tangent(normal, out var right, out var up);
            var points = new Vector3[33];
            for (int i = 0; i < points.Length; i++)
            {
                float angle = i * Mathf.PI * 2 / (points.Length - 1);
                points[i] = center + (right * Mathf.Cos(angle) + up * Mathf.Sin(angle)) * radius;
            }
            return Line(name, parent, points, material, width);
        }

        private static void Tangent(Vector3 normal, out Vector3 right, out Vector3 up)
        {
            right = Vector3.Cross(Vector3.up, normal).normalized;
            if (right.sqrMagnitude < .1f) right = Vector3.right;
            up = Vector3.Cross(normal, right).normalized;
        }

        public void Dispose()
        {
            foreach (var material in materials) if (material != null) UnityEngine.Object.Destroy(material);
            materials.Clear();
            root = tool = bladeA = bladeB = null;
            targets = results = null;
            markers = null; rings = null; anchors = null;
            sewn = opening = trailing = null;
        }
    }
}
