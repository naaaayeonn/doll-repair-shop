using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DollShop.View
{
    public sealed class DollInspector3D : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler
    {
        private RawImage display;
        private RenderTexture texture;
        private Camera inspectionCamera;
        private GameObject root;
        private Transform doll;
        private Transform visualRoot, worktable;
        private DollRotationController rotation;
        private bool transparentBackground;
        private bool workbench;
        private bool workbenchDetail;
        private float framingRadius;
        private Scene scene;
        private readonly List<Material> materials = new List<Material>();
        private Vector2 angles, velocity;
        private float zoom=1;
        private bool dragging, inputEnabled = true;
        private int pointerId = int.MinValue;
        private bool CanReceiveInput => inputEnabled && isActiveAndEnabled && IsOpen;
        private static int sequence;
        private bool completedTurn;
        public event System.Action OnFullTurn;
        public bool IsOpen => root != null;
        public bool IsWorkbench => IsOpen && workbench;
        public DollRotationController Rotation => rotation;
        public Camera ViewCamera => inspectionCamera;
        public Transform DollPivot => doll;
        public Transform VisualRoot => visualRoot;
        public Transform Worktable => worktable;
        public float FramingRadius => framingRadius;
        public bool IsWorkbenchDetail => workbenchDetail;
        public void Configure(RawImage target, bool transparentBackground = false)
        {
            display = target;
            this.transparentBackground = transparentBackground;
        }
        public void Open(DollShop.Core.DollId id, AssetRegistry registry) => OpenVariant(id.ToString(),false,registry);
        public void OpenVariant(string variant) => OpenVariant(variant,false);
        public void OpenVariant(string variant,bool repaired) => OpenVariant(variant,repaired,null);
        private void OpenVariant(string variant,bool repaired,AssetRegistry registry)
            => OpenStage(variant,repaired,registry,false);
        public bool OpenWorkbenchVariant(string variant,AssetRegistry registry=null)
            => OpenStage(variant,false,registry ?? Resources.Load<AssetRegistry>("AssetRegistry"),true);
        private bool OpenStage(string variant,bool repaired,AssetRegistry registry,bool asWorkbench)
        {
            Close(); gameObject.SetActive(true);
            if(display==null) display=GetComponent<RawImage>();
            if(display==null) return false;
            workbench=asWorkbench;
            scene=SceneManager.CreateScene("Inspect_Runtime_"+(++sequence));
            root=new GameObject("InspectionStage"); SceneManager.MoveGameObjectToScene(root,scene);
            root.transform.position=new Vector3(500,0,0);
            var cameraObject=new GameObject("InspectionCamera",typeof(Camera)); cameraObject.transform.SetParent(root.transform,false);
            var camera=cameraObject.GetComponent<Camera>(); cameraObject.transform.localPosition=new Vector3(0,.8f,-4);
            if(workbench) {
                cameraObject.transform.localPosition=new Vector3(0,1.7f,-4);
                cameraObject.transform.localRotation=Quaternion.LookRotation(new Vector3(0,-.9f,4),Vector3.up);
            }
            inspectionCamera=camera;
            camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=transparentBackground && !workbench ? Color.clear : new Color(.89f,.80f,.65f,1);
            camera.orthographic=true; camera.orthographicSize=1.35f; camera.cullingMask=1<<30;
            camera.nearClipPlane=.1f; camera.farClipPlane=10;
            texture=new RenderTexture(workbench ? 1280 : 768,768,16,RenderTextureFormat.ARGB32) { name="DollInspection" }; texture.Create();
            camera.targetTexture=texture; display.texture=texture;
            SyncViewport();
            Light(root.transform,new Vector3(35,-35,0),1.1f);
            Light(root.transform,new Vector3(20,130,0),.7f);
            Light(root.transform,new Vector3(-15,0,0),.25f);
            doll=new GameObject("Doll").transform; doll.SetParent(root.transform,false);
            string modelVariant=DollModelLibrary.NormalizeVariant(variant);
            bool rabbit=modelVariant=="RABBIT";
            var prefab=registry?.GetDollVariant(variant)?.prefab;
            if(prefab==null && modelVariant!=null)
                prefab=registry?.GetDollVariant(modelVariant)?.prefab ?? registry?.GetDollVariant("VAR_"+modelVariant+"_01")?.prefab;
            if(prefab==null) prefab=DollModelLibrary.LoadPrefab(variant,repaired);
            if(!CreateImportedModel(prefab)) {
                if(workbench) { Close(); return false; }
                CreatePlaceholder(rabbit);
            }
            if(workbench) {
                rotation=doll.gameObject.AddComponent<DollRotationController>();
                rotation.SetLocked(!inputEnabled);
                CreateWorktable();
            }
            angles=Vector2.zero; velocity=Vector2.zero; zoom=1; dragging=false; pointerId=int.MinValue; completedTurn=false;
            if(!workbench) TouchInput.OnPinch+=Pinch;
            return true;
        }
        private bool CreateImportedModel(GameObject prefab)
        {
            if(prefab==null) return false;
            var holder=new GameObject("ImportedModel").transform; holder.SetParent(doll,false);
            var model=Instantiate(prefab,holder,false);
            foreach(var animator in model.GetComponentsInChildren<Animator>(true)) animator.enabled=false;
            foreach(var animation in model.GetComponentsInChildren<Animation>(true)) animation.enabled=false;
            foreach(var collider in model.GetComponentsInChildren<Collider>(true)) collider.enabled=false;
            foreach(var child in holder.GetComponentsInChildren<Transform>(true)) child.gameObject.layer=30;
            var renderers=model.GetComponentsInChildren<Renderer>();
            bool hasBounds=false; var bounds=new Bounds();
            foreach(var renderer in renderers) {
                if(!renderer.enabled) continue;
                if(!hasBounds) { bounds=renderer.bounds; hasBounds=true; }
                else bounds.Encapsulate(renderer.bounds);
            }
            float extent=Mathf.Max(bounds.size.x,bounds.size.y,bounds.size.z);
            if(!hasBounds || extent<=.0001f || float.IsNaN(extent) || float.IsInfinity(extent)) {
                holder.gameObject.SetActive(false); Destroy(holder.gameObject); return false;
            }
            // Keep source import transforms intact and frame either repair state at the same size.
            float fit=workbench ? .95f/bounds.extents.magnitude : 1.9f/extent;
            Vector3 center=doll.InverseTransformPoint(bounds.center);
            holder.localScale=Vector3.one*fit; holder.localPosition=-center*fit;
            doll.localPosition=new Vector3(0,.8f,0);
            visualRoot=holder;
            framingRadius=bounds.extents.magnitude*fit;
            return true;
        }
        private void CreateWorktable()
        {
            // The table belongs to the fixed stage, outside the doll's rotation/zoom hierarchy.
            // Its highest point stays below the sphere enclosing every possible doll pose.
            var table=GameObject.CreatePrimitive(PrimitiveType.Cube);
            table.name="Worktable"; table.layer=30;
            worktable=table.transform; worktable.SetParent(root.transform,false);
            worktable.localPosition=new Vector3(0,doll.localPosition.y-framingRadius-.13f,.15f);
            worktable.localScale=new Vector3(4.8f,.16f,2.4f);
            Destroy(table.GetComponent<Collider>());
            table.GetComponent<Renderer>().sharedMaterial=Material(new Color(.35f,.20f,.12f));
            var mat=GameObject.CreatePrimitive(PrimitiveType.Cube);
            mat.name="RepairCuttingMat"; mat.layer=30;
            mat.transform.SetParent(root.transform,false);
            mat.transform.localPosition=worktable.localPosition+new Vector3(0,.087f,-.12f);
            mat.transform.localScale=new Vector3(2.2f,.014f,1.8f);
            Destroy(mat.GetComponent<Collider>());
            mat.GetComponent<Renderer>().sharedMaterial=Material(new Color(.23f,.34f,.30f));
            CreateRepairSupplies();
        }
        private void CreateRepairSupplies()
        {
            var prefab=Resources.Load<GameObject>("DollModels/Drive/RepairSupplies");
            if(prefab==null) return;
            var holder=new GameObject("WorkbenchSupplies").transform;
            holder.SetParent(root.transform,false);
            var model=Instantiate(prefab,holder,false);
            var renderers=model.GetComponentsInChildren<Renderer>();
            if(renderers.Length==0) { Destroy(holder.gameObject); return; }
            Bounds bounds=renderers[0].bounds;
            foreach(var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            float fit=.85f/Mathf.Max(.001f,bounds.size.x,bounds.size.y,bounds.size.z);
            Vector3 center=holder.InverseTransformPoint(bounds.center);
            model.transform.localPosition-=center;
            holder.localScale=Vector3.one*fit;
            holder.localPosition=new Vector3(-1.6f,worktable.localPosition.y+.08f+bounds.extents.y*fit,.10f);
            foreach(var child in holder.GetComponentsInChildren<Transform>(true)) child.gameObject.layer=30;
            foreach(var collider in holder.GetComponentsInChildren<Collider>(true)) collider.enabled=false;
        }
        public bool TryRotateStep(Vector2Int direction)
        {
            if(!CanReceiveInput || !workbench || rotation==null || !rotation.TryRotateStep(direction)) return false;
            SetWorkbenchDetail(false, Vector3.zero);
            return true;
        }
        public void SetWorkbenchDetail(bool detail, Vector3 worldPoint)
        {
            if(!IsWorkbench || inspectionCamera==null) return;
            workbenchDetail=detail;
            inspectionCamera.transform.localPosition=new Vector3(0,1.7f,-4);
            if(detail) inspectionCamera.transform.position+=worldPoint-doll.position;
            SyncViewport();
        }
        public void ResetWorkbenchPose()
        {
            if(!CanReceiveInput || !workbench || rotation==null || rotation.IsLocked) return;
            zoom=1;
            SetWorkbenchDetail(false, Vector3.zero);
            doll.localScale=Vector3.one;
            rotation.ResetPose();
        }
        public bool TryScreenPointToRay(Vector2 screen,Camera eventCamera,out Ray ray)
        {
            ray=default;
            if(!IsOpen || display==null || inspectionCamera==null) return false;
            RectTransform rectTransform=display.rectTransform;
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,screen,eventCamera,out Vector2 local))
                return false;
            Rect rect=rectTransform.rect;
            if(rect.width<=0 || rect.height<=0 || !rect.Contains(local)) return false;
            Rect uv=display.uvRect;
            var viewport=new Vector3(uv.x+(local.x-rect.xMin)/rect.width*uv.width,
                uv.y+(local.y-rect.yMin)/rect.height*uv.height,0);
            if(viewport.x<0 || viewport.x>1 || viewport.y<0 || viewport.y>1) return false;
            ray=inspectionCamera.ViewportPointToRay(viewport);
            return true;
        }
        private void LateUpdate() => SyncViewport();
        private void SyncViewport()
        {
            if(inspectionCamera==null || display==null) return;
            Rect viewport=display.rectTransform.rect;
            if(viewport.width<=0 || viewport.height<=0) return;
            // RawImage stretches the square render texture to its UI rectangle. Match the
            // camera projection to that rectangle so the displayed doll retains its proportions.
            float aspect=viewport.width/viewport.height;
            inspectionCamera.aspect=aspect;
            inspectionCamera.orthographicSize=(workbench ? (workbenchDetail ? .52f : 1.12f) : 1.35f)*Mathf.Max(1,1/aspect);
        }
        private void CreatePlaceholder(bool rabbit)
        {
            var fur=Material(rabbit?new Color(.8f,.7f,.57f):new Color(.55f,.37f,.24f));
            var pink=Material(new Color(.65f,.36f,.37f)); var dark=Material(new Color(.065f,.045f,.04f));
            Part("Body",new Vector3(0,.53f,0),new Vector3(.7f,.85f,.53f),fur);
            Part("Head",new Vector3(0,1.15f,0),new Vector3(.8f,.72f,.64f),fur);
            for(int side=-1;side<=1;side+=2)
            {
                Part("Arm",new Vector3(side*.4f,.58f,0),new Vector3(.23f,.59f,.28f),fur);
                Part("Foot",new Vector3(side*.24f,.13f,-.09f),new Vector3(.33f,.24f,.46f),fur);
                Part("Ear",new Vector3(side*.24f,rabbit?1.69f:1.44f,0),rabbit?new Vector3(.2f,.65f,.22f):new Vector3(.32f,.3f,.25f),fur);
                Part("EarInset",new Vector3(side*.24f,rabbit?1.7f:1.44f,-.1f),rabbit?new Vector3(.1f,.49f,.06f):new Vector3(.19f,.17f,.06f),pink);
                Part("Eye",new Vector3(side*.16f,1.2f,-.3f),new Vector3(.085f,.095f,.06f),dark);
            }
            Part("Nose",new Vector3(0,1.05f,-.32f),new Vector3(.1f,.08f,.075f),pink);
            for(int i=0;i<6;i++) Part("Stitch",new Vector3(0,.3f+i*.075f,-.262f),new Vector3(.06f,.016f,.014f),dark);
        }
        private Material Material(Color color)
        {
            var shader=Shader.Find("Universal Render Pipeline/Lit");
            if(shader==null) shader=Shader.Find("Standard");
            var material=new Material(shader); material.color=color; material.SetFloat("_Smoothness",.08f);
            materials.Add(material); return material;
        }
        private void Part(string name,Vector3 position,Vector3 scale,Material material)
        {
            var part=GameObject.CreatePrimitive(PrimitiveType.Sphere); part.name=name; part.layer=30;
            part.transform.SetParent(doll,false); part.transform.localPosition=position; part.transform.localScale=scale;
            Destroy(part.GetComponent<Collider>()); part.GetComponent<Renderer>().sharedMaterial=material;
        }
        private static void Light(Transform parent,Vector3 rotation,float intensity)
        {
            var go=new GameObject("StudioLight",typeof(UnityEngine.Light)); go.transform.SetParent(parent,false); go.transform.localEulerAngles=rotation;
            var light=go.GetComponent<UnityEngine.Light>(); light.type=LightType.Directional; light.intensity=intensity; light.cullingMask=1<<30;
        }
        public void Close()
        {
            CancelDrag();
            TouchInput.OnPinch-=Pinch;
            if(root!=null) { root.SetActive(false); Destroy(root); root=null; }
            inspectionCamera=null;
            if(scene.IsValid() && scene.isLoaded) SceneManager.UnloadSceneAsync(scene);
            scene=default;
            if(display!=null) display.texture=null;
            if(texture!=null) { texture.Release(); Destroy(texture); texture=null; }
            foreach(var material in materials) Destroy(material); materials.Clear(); doll=null;
            visualRoot=null; worktable=null; rotation=null; workbench=false; workbenchDetail=false; framingRadius=0;
        }
        private void OnDisable() => Close();
        private void OnDestroy() => Close();
        public void SetInputEnabled(bool value)
        { inputEnabled=value; if(!value) CancelDrag(); if(rotation!=null) rotation.SetLocked(!value); }
        private void CancelDrag() { dragging=false; pointerId=int.MinValue; velocity=Vector2.zero; }
        public void OnBeginDrag(PointerEventData data)
        {
            if(!CanReceiveInput || workbench || dragging || data.button!=PointerEventData.InputButton.Left) return;
            dragging=true; pointerId=data.pointerId; velocity=Vector2.zero;
        }
        public void OnDrag(PointerEventData data)
        {
            if(!CanReceiveInput || !dragging || data.pointerId!=pointerId) return;
            Rotate(data.delta); velocity=data.delta / Mathf.Max(.001f,Time.unscaledDeltaTime) * .2f;
        }
        public void OnEndDrag(PointerEventData data) { if(data.pointerId==pointerId) { dragging=false; pointerId=int.MinValue; } }
        public void Rotate(Vector2 delta)
        { if(!CanReceiveInput || workbench) return; angles+=new Vector2(delta.x,-delta.y)*.2f; angles.y=Mathf.Clamp(angles.y,-30,30); ApplyPose(); }
        public void Zoom(float ratio)
        {
            if(!CanReceiveInput || float.IsNaN(ratio) || float.IsInfinity(ratio) || ratio<=0) return;
            if(workbench) {
                if(rotation!=null && rotation.IsLocked) return;
                zoom=Mathf.Clamp(zoom*ratio,.75f,1);
                doll.localScale=Vector3.one*zoom;
            }
            else { zoom=Mathf.Clamp(zoom*ratio,1,2.5f); ApplyPose(); }
        }
        public void OnScroll(PointerEventData data) => Zoom(1+data.scrollDelta.y*.1f);
        private void Pinch(float ratio)
        {
            if(!CanReceiveInput || workbench) return;
            var screen=Touchscreen.current; if(screen==null) return;
            foreach(var t in screen.touches)
                if(t.press.isPressed && !RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform,t.position.ReadValue())) return;
            CancelDrag(); Zoom(ratio);
        }
        private void Update()
        {
            if(!CanReceiveInput || workbench || dragging) return;
            angles+=velocity*Time.unscaledDeltaTime; angles.y=Mathf.Clamp(angles.y,-30,30);
            velocity*=Mathf.Exp(-Time.unscaledDeltaTime*8); ApplyPose();
        }
        private void ApplyPose()
        { if(!completedTurn && Mathf.Abs(angles.x)>=359) { completedTurn=true; OnFullTurn?.Invoke(); }
          if(doll!=null) { doll.localRotation=Quaternion.Euler(angles.y,-angles.x,0); doll.localScale=Vector3.one*zoom; } }
    }
}
