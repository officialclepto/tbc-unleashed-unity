using UnityEngine;
using UnityEngine.Rendering;

namespace TBC.Preview
{
    // Only verified, owner-local, pre-fitted visual meshes. Collision and road geometry remain in SurveyWaterfront.
    public static class BridgeDetail048
    {
        public const string Prefix="Harbor043/Approved/Bridge048/";
        public static string Slot(bool arch)=>Prefix+(arch?"Arch":"Truss");
        public static float Width(bool arch)=>arch?12.3f:9.8f;
        public static int Budget(bool arch,bool near)=>arch?(near?54000:14000):(near?78000:19000);
        public static bool Finite(float f)=>!float.IsNaN(f)&&!float.IsInfinity(f);
        public static bool ValidBounds(Bounds b,bool arch){
            var min=b.min;var max=b.max;float edge=Width(arch)*.5f+1.04f;
            return Finite(min.x)&&Finite(min.y)&&Finite(min.z)&&Finite(max.x)&&Finite(max.y)&&Finite(max.z)
                &&min.x>=-.1f&&min.x<3&&max.x>307&&max.x<=310.1f
                &&min.y>=-.2f&&min.y<3&&max.y>40&&max.y<60
                &&min.z>=-edge&&min.z<-Width(arch)*.43f&&max.z>Width(arch)*.43f&&max.z<=edge;
        }
        public static bool Valid(GameObject prefab,bool arch){
            if(!prefab||prefab.transform.childCount!=2||prefab.GetComponentsInChildren<Collider>(true).Length!=0)return false;
            if(prefab.GetComponentsInChildren<MonoBehaviour>(true).Length!=0)return false;
            var lod=prefab.GetComponent<LODGroup>();if(!lod||lod.lodCount!=2)return false;
            var lods=lod.GetLODs();
            for(int i=0;i<2;i++){
                var child=prefab.transform.Find(i==0?"Near":"Distance");if(!child||child.childCount!=0)return false;
                var f=child.GetComponent<MeshFilter>();var r=child.GetComponent<MeshRenderer>();
                if(!f||!f.sharedMesh||!r||!r.sharedMaterial||!r.sharedMaterial.mainTexture||!r.sharedMaterial.shader||!r.sharedMaterial.shader.isSupported)return false;
                var mesh=f.sharedMesh;
                if(mesh.subMeshCount!=1||mesh.GetTopology(0)!=MeshTopology.Triangles||mesh.GetIndexCount(0)/3>Budget(arch,i==0)||!ValidBounds(mesh.bounds,arch))return false;
                if(child.localPosition.sqrMagnitude>.0001f||Quaternion.Angle(child.localRotation,Quaternion.identity)>.1f||(child.localScale-Vector3.one).sqrMagnitude>.0001f)return false;
                if(lods[i].renderers.Length!=1||lods[i].renderers[0]!=r)return false;
                if(r.shadowCastingMode!=ShadowCastingMode.Off)return false;
            }
            return true;
        }
        public static GameObject Load(bool arch){
            var prefab=Resources.Load<GameObject>(Slot(arch));
            if(!Valid(prefab,arch)){if(prefab)Debug.LogWarning("048 bridge: invalid "+Slot(arch)+"; using original structure.");return null;}
            return prefab;
        }
        public static void Place(GameObject approved,Transform root,float z){
            if(!approved)return;
            var instance=Object.Instantiate(approved,root,false);
            instance.name=approved.name+" (048 owner art)";
            instance.transform.localPosition=new Vector3(0,0,z);
            instance.transform.localRotation=Quaternion.identity;
            instance.transform.localScale=Vector3.one;
        }
    }
}
