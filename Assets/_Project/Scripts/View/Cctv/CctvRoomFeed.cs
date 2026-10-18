using System.Collections.Generic;
using DollShop.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DollShop.View
{
    /// <summary>Low-resolution, high-angle surveillance stage driven by the live shelf state.</summary>
    public sealed class CctvRoomFeed : MonoBehaviour
    {
        private const int FeedLayer=29;
        private readonly List<Material> materials=new List<Material>();
        private readonly GameObject[] dolls=new GameObject[6], traces=new GameObject[6], doorDolls=new GameObject[6];
        private readonly GameObject[] sourcePrefabs=new GameObject[6];
        private readonly string[] modelVariants=new string[6];
        private readonly bool[] repairedStates=new bool[6];
        private ShiftSession session;
        private RawImage output;
        private RenderTexture texture;
        private Scene stageScene;
        private GameObject stage, shelves, entrance;
        private Camera feedCamera;
        private RoomId room=RoomId.SHOWROOM;
        private Material fur, dark, wood, wall, smoke;
        private static int sequence;
        public RenderTexture Texture => texture;

        public void Bind(RawImage target,ShiftSession value)
        {
            if(session!=value || output!=target) Release();
            output=target; session=value;
            if(session!=null && output!=null && isActiveAndEnabled) CreateStage();
        }
        private void OnEnable() { if(session!=null && output!=null) CreateStage(); }
        private void LateUpdate()
        {
            // Match the monitor opening, even when its UI aspect differs from the render texture.
            if(feedCamera!=null && output!=null && output.rectTransform.rect.height>0)
                feedCamera.aspect=output.rectTransform.rect.width/output.rectTransform.rect.height;
        }
        private Material MakeMaterial(Color color)
        {
            var result=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            result.color=color; result.SetFloat("_Smoothness",.12f); materials.Add(result); return result;
        }
        private void CreateStage()
        {
            if(stage!=null) return;
            stageScene=SceneManager.CreateScene("Cctv_Runtime_"+(++sequence));
            stage=new GameObject("SurveillanceStage"); SceneManager.MoveGameObjectToScene(stage,stageScene);
            stage.transform.position=new Vector3(1000,0,0);
            fur=MakeMaterial(new Color(.57f,.58f,.47f)); dark=MakeMaterial(new Color(.045f,.065f,.052f));
            wood=MakeMaterial(new Color(.29f,.33f,.27f)); wall=MakeMaterial(new Color(.42f,.46f,.38f));
            smoke=MakeMaterial(new Color(.18f,.21f,.17f));
            shelves=new GameObject("ShowroomStage"); shelves.transform.SetParent(stage.transform,false);
            entrance=new GameObject("EntranceStage"); entrance.transform.SetParent(stage.transform,false);
            BuildRoom(shelves.transform); BuildRoom(entrance.transform);
            for(int row=0;row<3;row++)
                Piece(shelves.transform,"Shelf",PrimitiveType.Cube,new Vector3(0,.15f+row*.95f,1.28f),new Vector3(4.1f,.09f,.9f),wood);
            for(int col=0;col<4;col++)
                Piece(shelves.transform,"Upright",PrimitiveType.Cube,new Vector3(-2+col*1.33f,1.15f,1.5f),new Vector3(.09f,2.3f,.8f),wood);
            for(int i=0;i<6;i++)
            {
                Vector3 position=new Vector3(-1.32f+(i%3)*1.32f,i<3?1.12f:.2f,1.1f);
                traces[i]=Piece(shelves.transform,"IncidentTrace",PrimitiveType.Sphere,position+new Vector3(.4f,.2f,-.1f),new Vector3(.5f,.4f,.4f),smoke);
            }
            Piece(entrance.transform,"DoorFrame",PrimitiveType.Cube,new Vector3(0,1.17f,1.91f),new Vector3(1.65f,2.35f,.13f),wood);
            Piece(entrance.transform,"DoorGlass",PrimitiveType.Cube,new Vector3(0,1.45f,1.81f),new Vector3(1.25f,1.35f,.1f),dark);
            Piece(entrance.transform,"Handle",PrimitiveType.Cube,new Vector3(.56f,.95f,1.69f),new Vector3(.06f,.25f,.06f),fur);
            Piece(entrance.transform,"Doormat",PrimitiveType.Cube,new Vector3(0,.025f,.4f),new Vector3(1.9f,.02f,1),wood);
            var cameraObject=new GameObject("SurveillanceCamera",typeof(Camera)); cameraObject.transform.SetParent(stage.transform,false);
            feedCamera=cameraObject.GetComponent<Camera>(); feedCamera.cullingMask=1<<FeedLayer;
            feedCamera.clearFlags=CameraClearFlags.SolidColor; feedCamera.backgroundColor=new Color(.035f,.05f,.04f);
            feedCamera.fieldOfView=54; feedCamera.nearClipPlane=.1f; feedCamera.farClipPlane=20;
            feedCamera.transform.localPosition=new Vector3(3.15f,3.15f,-3.7f);
            feedCamera.transform.LookAt(stage.transform.position+new Vector3(0,1,1));
            texture=new RenderTexture(960,540,16,RenderTextureFormat.ARGB32) { name="SurveillanceFeed",filterMode=FilterMode.Bilinear };
            texture.Create(); feedCamera.targetTexture=texture; output.texture=texture;
            var lightObject=new GameObject("SurveillanceLight",typeof(Light)); lightObject.transform.SetParent(stage.transform,false);
            var light=lightObject.GetComponent<Light>(); light.type=LightType.Point; light.range=10; light.intensity=4; light.cullingMask=1<<FeedLayer;
            lightObject.transform.localPosition=new Vector3(-1,3,-1);
            Refresh(room);
        }
        private void BuildRoom(Transform parent)
        {
            Piece(parent,"Floor",PrimitiveType.Cube,new Vector3(0,-.08f,0),new Vector3(5,.15f,4.4f),wood);
            Piece(parent,"BackWall",PrimitiveType.Cube,new Vector3(0,1.45f,2.1f),new Vector3(5,3,.12f),wall);
            Piece(parent,"SideWall",PrimitiveType.Cube,new Vector3(-2.5f,1.45f,0),new Vector3(.12f,3,4.4f),wall);
            for(int i=0;i<8;i++) Piece(parent,"FloorJoint",PrimitiveType.Cube,new Vector3(-2.1f+i*.6f,.003f,0),new Vector3(.014f,.006f,4.2f),dark);
        }
        private GameObject BuildDoll(Transform parent,Vector3 position,GameObject prefab)
        {
            var root=new GameObject("DisplayDoll"); root.layer=FeedLayer;
            root.transform.SetParent(parent,false); root.transform.localPosition=position;
            if(CreateImportedModel(root.transform,prefab)) return root;
            Piece(root.transform,"Body",PrimitiveType.Sphere,new Vector3(0,.25f,0),new Vector3(.36f,.48f,.27f),fur);
            Piece(root.transform,"Head",PrimitiveType.Sphere,new Vector3(0,.57f,0),Vector3.one*.39f,fur);
            for(int side=-1;side<=1;side+=2)
            {
                Piece(root.transform,"Ear",PrimitiveType.Sphere,new Vector3(side*.13f,.76f,0),new Vector3(.13f,.24f,.13f),fur);
                Piece(root.transform,"Eye",PrimitiveType.Sphere,new Vector3(side*.08f,.59f,-.18f),Vector3.one*.055f,dark);
                Piece(root.transform,"Arm",PrimitiveType.Sphere,new Vector3(side*.22f,.28f,0),new Vector3(.13f,.28f,.14f),fur);
                Piece(root.transform,"Foot",PrimitiveType.Sphere,new Vector3(side*.13f,.04f,-.06f),new Vector3(.18f,.14f,.25f),fur);
            }
            return root;
        }
        private static bool CreateImportedModel(Transform parent,GameObject prefab)
        {
            if(prefab==null) return false;
            var holder=new GameObject("ImportedModel").transform; holder.SetParent(parent,false);
            var model=Instantiate(prefab,holder,false);
            foreach(var animator in model.GetComponentsInChildren<Animator>(true)) animator.enabled=false;
            foreach(var animation in model.GetComponentsInChildren<Animation>(true)) animation.enabled=false;
            foreach(var collider in model.GetComponentsInChildren<Collider>(true)) collider.enabled=false;
            foreach(var child in holder.GetComponentsInChildren<Transform>(true)) child.gameObject.layer=FeedLayer;
            bool hasBounds=false; var bounds=new Bounds();
            foreach(var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                if(!renderer.enabled) continue;
                if(!hasBounds) { bounds=renderer.bounds; hasBounds=true; }
                else bounds.Encapsulate(renderer.bounds);
            }
            float height=bounds.size.y;
            if(!hasBounds || height<=.0001f || float.IsNaN(height) || float.IsInfinity(height))
            {
                holder.gameObject.SetActive(false); Destroy(holder.gameObject); return false;
            }
            // Fit all species to a shelf bay, retaining source materials and placing feet on the shelf.
            float fit=.78f/height;
            Vector3 feet=parent.InverseTransformPoint(new Vector3(bounds.center.x,bounds.min.y,bounds.center.z));
            holder.localScale=Vector3.one*fit; holder.localPosition=-feet*fit;
            return true;
        }
        private void EnsureDoll(int index,string variant,bool repaired)
        {
            string normalized=DollModelLibrary.NormalizeVariant(variant);
            if(dolls[index]!=null && doorDolls[index]!=null && modelVariants[index]==normalized && repairedStates[index]==repaired) return;
            var prefab=DollModelLibrary.LoadPrefab(variant,repaired);
            modelVariants[index]=normalized; repairedStates[index]=repaired;
            // A repair-state change need not recreate static Drive models.
            if(dolls[index]!=null && doorDolls[index]!=null && sourcePrefabs[index]==prefab) return;
            if(dolls[index]!=null) { dolls[index].SetActive(false); Destroy(dolls[index]); }
            if(doorDolls[index]!=null) { doorDolls[index].SetActive(false); Destroy(doorDolls[index]); }
            sourcePrefabs[index]=prefab;
            dolls[index]=BuildDoll(shelves.transform,new Vector3(-1.32f+(index%3)*1.32f,index<3?1.12f:.2f,1.1f),prefab);
            doorDolls[index]=BuildDoll(entrance.transform,new Vector3((index%3-1)*.65f,.03f,.65f-(index/3)*.7f),prefab);
        }
        private static GameObject Piece(Transform parent,string name,PrimitiveType shape,Vector3 position,Vector3 scale,Material material)
        {
            var piece=GameObject.CreatePrimitive(shape); piece.name=name; piece.layer=FeedLayer;
            piece.transform.SetParent(parent,false); piece.transform.localPosition=position; piece.transform.localScale=scale;
            piece.GetComponent<Renderer>().sharedMaterial=material; Destroy(piece.GetComponent<Collider>()); return piece;
        }
        public void Refresh(RoomId selected)
        {
            room=selected; if(stage==null || session==null) return;
            shelves.SetActive(room==RoomId.SHOWROOM); entrance.SetActive(room==RoomId.FRONT);
            for(int i=0;i<6;i++)
            {
                var doll=i<session.Slots.Count?session.Slots[i]:null;
                if(doll!=null) EnsureDoll(i,doll.Order.Template.variant,!doll.Damaged);
                bool wandering=doll!=null && doll.IncidentActive && doll.Order.Oddity==Oddity.Wander;
                if(dolls[i]!=null) dolls[i].SetActive(doll!=null && !wandering);
                if(doorDolls[i]!=null) doorDolls[i].SetActive(wandering && doll.ApproachStage>=2);
                traces[i].SetActive(doll!=null && doll.IncidentActive && doll.Order.Oddity!=Oddity.Wander);
                if(doll==null) continue;
                dolls[i].transform.localRotation=Quaternion.Euler(0,0,doll.Damaged?65:0);
                traces[i].transform.localScale=doll.Order.Oddity==Oddity.Fire?new Vector3(.5f,.5f,.4f):new Vector3(1.1f,.025f,.025f);
                doorDolls[i].transform.localPosition=new Vector3((i%3-1)*.65f,.03f,(doll.ApproachStage>=3?-.9f:.65f)-(i/3)*.7f);
            }
        }
        private void OnDisable() => Release();
        private void OnDestroy() => Release();
        private void Release()
        {
            if(stage!=null) { stage.SetActive(false); Destroy(stage); stage=null; }
            if(stageScene.IsValid() && stageScene.isLoaded) SceneManager.UnloadSceneAsync(stageScene);
            stageScene=default;
            if(output!=null) output.texture=null;
            if(texture!=null) { texture.Release(); Destroy(texture); texture=null; }
            foreach(var material in materials) Destroy(material); materials.Clear();
            System.Array.Clear(dolls,0,dolls.Length); System.Array.Clear(doorDolls,0,doorDolls.Length);
            System.Array.Clear(traces,0,traces.Length); System.Array.Clear(sourcePrefabs,0,sourcePrefabs.Length);
            System.Array.Clear(modelVariants,0,modelVariants.Length); System.Array.Clear(repairedStates,0,repairedStates.Length);
            shelves=null; entrance=null; feedCamera=null;
            fur=null; dark=null; wood=null; wall=null; smoke=null;
        }
    }
}
