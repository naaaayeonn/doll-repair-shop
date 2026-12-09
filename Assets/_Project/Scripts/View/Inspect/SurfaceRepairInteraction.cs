using System;
using System.Collections.Generic;
using DollShop.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DollShop.View
{
    /// <summary>Pointer work performed on the imported mesh. Core still owns repair acceptance.</summary>
    [DisallowMultipleComponent]
    public sealed class SurfaceRepairInteraction : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [Serializable]
        public sealed class State
        {
            public string Step;
            public int CompletedTargets;
            public float Accuracy, Seconds, HoldSeconds;
        }

        [SerializeField, Min(.01f)] private float targetTolerance = .045f;
        [SerializeField, Min(.1f)] private float buttonHoldSeconds = 1.2f;
        private DollInspector3D viewer;
        private RepairWorkbenchPanel panel;
        private Transform pivot, sessionRoot, taskRoot;
        private Bounds localBounds;
        private readonly List<MeshCollider> surfaces = new List<MeshCollider>();
        private readonly List<Mesh> bakedMeshes = new List<Mesh>();
        private readonly List<SurfaceRepairVisuals.Anchor> anchors = new List<SurfaceRepairVisuals.Anchor>();
        private SurfaceRepairVisuals visuals;
        private bool inputEnabled = true, active;
        private int completed, generation, pointer = int.MinValue;
        private Vector3 previousHit;
        private Vector2 pointerScreen;
        private Camera pointerCamera;
        private float elapsed, holdSeconds, accuracy = 100, lastPenalty = -1;
        private string step, feedback;

        public bool HasActiveTask => active;
        public bool IsDragging => pointer != int.MinValue;
        public string Step => step;
        public int TargetCount => anchors.Count;
        public int CompletedTargets => completed;
        public float Accuracy => accuracy;
        public float Progress => anchors.Count == 0 ? 0 : Mathf.Clamp01((completed + (step == "BUTTON" ? holdSeconds / buttonHoldSeconds : 0)) / anchors.Count);
        public RepairTool RequiredTool => step == "SEAM" ? RepairTool.Needle : step == "BUTTON" ? RepairTool.Button : step == "CUT" ? RepairTool.Scissors : RepairTool.None;
        public string Instruction => !active ? "수선 완료" : step == "SEAM" ? "바늘 · 실 선택 → 밝은 점부터 지그재그로 꿰매세요" :
            step == "BUTTON" ? "단추 선택 → 밝은 테두리를 1.2초 꾹 눌러 고정하세요" : "가위 선택 → 밝은 실밥을 가로질러 천천히 드래그하세요";
        public event Action<RepairInput> OnCompleted;
        public event Action<string> OnFeedback;
        public event Action<float, float> OnProgress;

        public void Initialize(DollInspector3D targetViewer, RepairWorkbenchPanel owner)
        {
            viewer = targetViewer;
            panel = owner;
        }

        public bool Begin(string repairStep)
        {
            if (repairStep != "SEAM" && repairStep != "BUTTON" && repairStep != "CUT") return false;
            if (viewer == null || !viewer.IsWorkbench || viewer.VisualRoot == null) return false;
            generation++;
            EndGesture();
            // A finished task stays attached to this doll as the following task begins.
            if (active && taskRoot != null) Destroy(taskRoot.gameObject);
            active = false;
            if (pivot != viewer.DollPivot || sessionRoot == null)
            {
                ReleaseStage();
                pivot = viewer.DollPivot;
                sessionRoot = new GameObject("SurfaceRepairSession").transform;
                sessionRoot.SetParent(pivot, false);
                if (!BuildMeshSurfaces()) { ReleaseStage(); return false; }
                visuals = new SurfaceRepairVisuals();
            }
            step = repairStep;
            completed = 0; elapsed = holdSeconds = 0; accuracy = 100; lastPenalty = -1;
            anchors.Clear();
            if (!BuildAnchors()) { EmitFeedback("이 모델의 수선 표면을 찾지 못했습니다."); return false; }
            taskRoot = new GameObject("SurfaceRepair_" + step).transform;
            taskRoot.SetParent(sessionRoot, false);
            visuals.Build(taskRoot, step, anchors);
            active = true;
            RefreshVisuals();
            EmitFeedback(Instruction);
            OnProgress?.Invoke(Progress, accuracy);
            return true;
        }

        /// <summary>Recreates an already accepted step after the workbench model is reopened.</summary>
        public bool ShowCompletedStep(string repairStep)
        {
            if (!Begin(repairStep)) return false;
            completed = anchors.Count;
            active = false;
            RefreshVisuals();
            return true;
        }

        public State CaptureState() => new State { Step = step, CompletedTargets = completed, Accuracy = accuracy, Seconds = elapsed, HoldSeconds = holdSeconds };

        public void RestoreState(State state)
        {
            if (!active || state == null || state.Step != step) return;
            completed = Mathf.Clamp(state.CompletedTargets, 0, anchors.Count);
            accuracy = Mathf.Clamp(state.Accuracy, 0, 100);
            elapsed = Mathf.Max(0, state.Seconds);
            holdSeconds = Mathf.Clamp(state.HoldSeconds, 0, buttonHoldSeconds);
            active = completed < anchors.Count;
            RefreshVisuals();
            OnProgress?.Invoke(Progress, accuracy);
        }

        public void SetInputEnabled(bool value)
        {
            inputEnabled = value;
            if (!value) EndGesture(true);
        }

        public void Cancel()
        {
            generation++;
            active = false;
            EndGesture();
            ReleaseStage();
            anchors.Clear();
            completed = 0; holdSeconds = 0;
        }

        public Vector3 GetTargetWorldPoint(int index)
            => pivot != null && index >= 0 && index < anchors.Count ? pivot.TransformPoint(anchors[index].Point) : Vector3.zero;

        public bool IsTargetVisible(int index)
        {
            if (pivot == null || viewer == null || viewer.ViewCamera == null || index < 0 || index >= anchors.Count) return false;
            var anchor = anchors[index];
            var camera = viewer.ViewCamera;
            Vector3 world = pivot.TransformPoint(anchor.Point);
            Vector3 normal = pivot.TransformDirection(anchor.Normal);
            if (Vector3.Dot(normal, -camera.transform.forward) < .08f) return false;
            Vector3 viewport = camera.WorldToViewportPoint(world);
            if (viewport.z <= 0 || viewport.x < 0 || viewport.x > 1 || viewport.y < 0 || viewport.y > 1) return false;
            return RaycastSurface(camera.ViewportPointToRay(viewport), out var hit) &&
                Vector3.Distance(pivot.InverseTransformPoint(hit.point), anchor.Point) < .018f;
        }

        public bool TryHitSurface(Vector2 screen, Camera eventCamera, out Vector3 point)
        {
            point = default;
            if (pivot == null || viewer == null || !viewer.TryScreenPointToRay(screen, eventCamera, out var ray)) return false;
            Physics.SyncTransforms();
            if (!RaycastSurface(ray, out var hit)) return false;
            point = pivot.InverseTransformPoint(hit.point);
            return true;
        }

        public void OnPointerDown(PointerEventData data)
        {
            if (!active || !inputEnabled || !isActiveAndEnabled || IsDragging || panel == null ||
                !panel.CanBeginRepairDrag || data.button != PointerEventData.InputButton.Left) return;
            if (panel.SelectedTool != RequiredTool) { EmitFeedback(Instruction); return; }
            if (!TryHitSurface(data.position, data.pressEventCamera, out var local) || !NearCurrent(local))
            { EmitFeedback("인형의 밝은 수선 지점에서 시작하세요. 뒤쪽은 돌려서 확인하세요."); return; }
            panel.SetRepairDragActive(true);
            pointer = data.pointerId; pointerScreen = data.position; pointerCamera = data.pressEventCamera;
            previousHit = local;
            visuals.ShowTool(step, local, anchors[completed].Normal, true, 0);
            EmitFeedback(step == "BUTTON" ? "그대로 누르고 있어 주세요 · 단추를 고정하고 있습니다" : Instruction);
            if (step == "SEAM") AdvanceTarget();
        }

        public void OnDrag(PointerEventData data)
        {
            if (!CanContinue(data.pointerId)) return;
            int strokeGeneration = generation;
            pointerScreen = data.position;
            if (!TryHitSurface(data.position, data.pressEventCamera, out var local))
            { Penalize("인형 표면을 벗어났습니다. 밝은 점에서 다시 시작하세요."); EndGesture(); return; }
            float travel = Vector3.Distance(previousHit, local);
            if (travel > .24f)
            { Penalize("너무 멀리 건너뛰었습니다. 한 땀씩 이어 주세요."); EndGesture(); return; }
            visuals.ShowTool(step, local, anchors[Mathf.Min(completed, anchors.Count - 1)].Normal, true, elapsed);
            if (step == "BUTTON")
            {
                if (!NearCurrent(local)) { Penalize("단추 자리에서 손을 떼었습니다. 다시 눌러 주세요."); EndGesture(); }
                previousHit = local;
                return;
            }
            // Sample the actual surface stroke so an event that spans a stitch still catches it.
            // Each segment must stay near the next anchor; dragging across the whole doll cannot skip a task.
            int samples = Mathf.Max(1, Mathf.CeilToInt(travel / .01f));
            bool approached = false;
            for (int i = 0; i <= samples && active; i++)
            {
                Vector3 sample = Vector3.Lerp(previousHit, local, (float)i / samples);
                if (NearCurrent(sample) && (step != "CUT" || travel >= .016f))
                {
                    approached = true;
                    AdvanceTarget();
                    if (!active || generation != strokeGeneration || !IsDragging) return;
                }
            }
            if (!approached && completed < anchors.Count && Vector3.Distance(local, anchors[completed].Point) > .16f)
                Penalize("밝은 다음 지점을 따라 작업하세요.");
            previousHit = local;
        }

        public void OnPointerUp(PointerEventData data)
        {
            if (data.pointerId != pointer) return;
            EndGesture();
            if (active) EmitFeedback(Instruction);
        }

        private bool CanContinue(int id) => active && inputEnabled && isActiveAndEnabled && id == pointer && pointer != int.MinValue && viewer != null && viewer.IsWorkbench;
        private bool NearCurrent(Vector3 point) => completed < anchors.Count && IsTargetVisible(completed) &&
            Vector3.Distance(point, anchors[completed].Point) <= (step == "BUTTON" ? targetTolerance * 1.3f : targetTolerance);

        private void Update()
        {
            if (!active || !inputEnabled || viewer == null || !viewer.IsWorkbench) return;
            elapsed += Time.deltaTime;
            if (step != "BUTTON" || !IsDragging) return;
            if (!TryHitSurface(pointerScreen, pointerCamera, out var local) || !NearCurrent(local)) { EndGesture(); return; }
            holdSeconds += Time.deltaTime;
            visuals.ShowTool(step, local, anchors[completed].Normal, true, elapsed);
            RefreshVisuals();
            OnProgress?.Invoke(Progress, accuracy);
            if (holdSeconds >= buttonHoldSeconds)
            {
                EndGesture();
                AdvanceTarget();
            }
        }

        private void LateUpdate()
        {
            if (taskRoot == null || visuals == null || pivot == null) return;
            Physics.SyncTransforms();
            for (int i = 0; i < anchors.Count; i++) visuals.SetVisible(i, IsTargetVisible(i));
        }

        private void AdvanceTarget()
        {
            completed++;
            holdSeconds = 0;
            AudioService.Instance?.PlaySfx(step == "CUT" ? "cut" : "stitch");
            Haptics.Light();
            RefreshVisuals();
            OnProgress?.Invoke(Progress, accuracy);
            if (completed < anchors.Count) return;
            var result = new RepairInput(accuracy, elapsed, false);
            active = false;
            EndGesture();
            EmitFeedback("표면 수선 완료");
            OnCompleted?.Invoke(result);
        }

        private void RefreshVisuals() => visuals?.Refresh(completed, holdSeconds / buttonHoldSeconds);

        private void EndGesture(bool preserveHold = false)
        {
            bool wasDragging = IsDragging;
            bool resetHold = !preserveHold && holdSeconds > 0;
            pointer = int.MinValue;
            if (!preserveHold) holdSeconds = 0;
            visuals?.HideTool();
            if (wasDragging && panel != null) panel.SetRepairDragActive(false);
            // Cancellation can run after Unity has already destroyed the inspection scene.
            // Only an ongoing task should redraw a released, partially held button.
            if (resetHold && active && visuals != null && visuals.IsAlive)
            {
                RefreshVisuals();
                OnProgress?.Invoke(Progress, accuracy);
            }
        }

        private void Penalize(string message)
        {
            if (elapsed - lastPenalty > .25f) { accuracy = Mathf.Max(0, accuracy - 2); lastPenalty = elapsed; }
            EmitFeedback(message);
            OnProgress?.Invoke(Progress, accuracy);
        }

        private void EmitFeedback(string message)
        {
            if (feedback == message) return;
            feedback = message;
            OnFeedback?.Invoke(message);
        }

        private bool BuildMeshSurfaces()
        {
            bool hasBounds = false;
            foreach (var filter in viewer.VisualRoot.GetComponentsInChildren<MeshFilter>())
            {
                var renderer = filter.GetComponent<MeshRenderer>();
                if (filter.sharedMesh == null || renderer == null || !renderer.enabled) continue;
                AddSurface(filter.transform, filter.sharedMesh, ref hasBounds);
            }
            foreach (var skin in viewer.VisualRoot.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!skin.enabled || skin.sharedMesh == null) continue;
                var mesh = new Mesh { name = "RepairSurfaceBaked" };
                skin.BakeMesh(mesh);
                bakedMeshes.Add(mesh);
                AddSurface(skin.transform, mesh, ref hasBounds);
            }
            Physics.SyncTransforms();
            return surfaces.Count > 0 && hasBounds;
        }

        private void AddSurface(Transform source, Mesh mesh, ref bool hasBounds)
        {
            var go = new GameObject("RepairMeshSurface");
            go.layer = 30;
            go.transform.SetParent(source, false);
            var collider = go.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;
            surfaces.Add(collider);
            Bounds bounds = mesh.bounds;
            for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                    for (int z = -1; z <= 1; z += 2)
                    {
                        Vector3 corner = pivot.InverseTransformPoint(source.TransformPoint(bounds.center + Vector3.Scale(bounds.extents, new Vector3(x, y, z))));
                        if (!hasBounds) { localBounds = new Bounds(corner, Vector3.zero); hasBounds = true; }
                        else localBounds.Encapsulate(corner);
                    }
        }

        private bool BuildAnchors()
        {
            // All five supplied Blender exports face -Z. Lower torso fractions avoid the
            // rabbit's tall ears and the frog's wide eyes; every point is projected onto its mesh.
            int count = step == "SEAM" ? 14 : step == "BUTTON" ? 2 : 4;
            for (int i = 0; i < count; i++)
            {
                float t = count <= 1 ? 0 : (float)i / (count - 1);
                float x = step == "SEAM" ? -.08f + (i % 2 == 0 ? -.026f : .026f) : step == "BUTTON" ? .10f : .18f;
                float y = step == "SEAM" ? Mathf.Lerp(.25f, .43f, t) : step == "BUTTON" ? Mathf.Lerp(.35f, .45f, t) : Mathf.Lerp(.22f, .42f, t);
                Vector3 origin = new Vector3(localBounds.center.x + x * localBounds.size.x, localBounds.min.y + y * localBounds.size.y, localBounds.min.z - .3f);
                Ray ray = new Ray(pivot.TransformPoint(origin), pivot.TransformDirection(Vector3.forward));
                if (!RaycastSurface(ray, out var hit)) return false;
                anchors.Add(new SurfaceRepairVisuals.Anchor(pivot.InverseTransformPoint(hit.point), pivot.InverseTransformDirection(hit.normal).normalized));
            }
            return true;
        }

        private bool RaycastSurface(Ray ray, out RaycastHit nearest)
        {
            nearest = default;
            float distance = float.PositiveInfinity;
            foreach (var collider in surfaces)
                if (collider != null && collider.enabled && collider.gameObject.activeInHierarchy && collider.Raycast(ray, out var hit, 20) && hit.distance < distance)
                { nearest = hit; distance = hit.distance; }
            return !float.IsPositiveInfinity(distance);
        }

        private void ReleaseStage()
        {
            if (sessionRoot != null) { sessionRoot.gameObject.SetActive(false); Destroy(sessionRoot.gameObject); }
            foreach (var collider in surfaces) if (collider != null) { collider.enabled = false; Destroy(collider.gameObject); }
            surfaces.Clear();
            foreach (var mesh in bakedMeshes) if (mesh != null) Destroy(mesh);
            bakedMeshes.Clear();
            visuals?.Dispose();
            visuals = null; sessionRoot = taskRoot = pivot = null;
        }

        private void OnDisable() => Cancel();
        private void OnDestroy() => Cancel();
    }
}
