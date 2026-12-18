using UnityEngine;

namespace TBC.Preview
{
    // Isolated owner artwork, not the old automatic Harbor043 conversion route.
    public static class LandmarkDetail044
    {
        public const string Prefix="Harbor043/Approved/City044/";
        public static string Slot(string name)=>Prefix+name+"/Building";
        public static bool Known(string name)=>name=="Sperry"||name=="McMorran"||name=="Bank";
        public static bool ValidBounds(Bounds b,string name){
            if(!Known(name))return false;
            Vector3 expected=name=="Sperry"?new Vector3(1,.609f,.698f):name=="McMorran"?new Vector3(1,.493f,.739f):new Vector3(1,.750f,.914f);
            return (b.size-expected).sqrMagnitude<.0064f&&Mathf.Abs(b.min.y)<.035f&&Mathf.Abs(b.center.x)<.035f&&Mathf.Abs(b.center.z)<.035f;
        }
        public static bool Valid(GameObject prefab,string name){
            if(!prefab||!Known(name)||!prefab.GetComponent<LODGroup>())return false;
            var near=prefab.transform.Find("Near");var mid=prefab.transform.Find("Distance");
            if(!near||!mid||prefab.transform.childCount!=2)return false;
            foreach(var child in new[]{near,mid}){
                var f=child.GetComponent<MeshFilter>();var r=child.GetComponent<MeshRenderer>();
                if(!f||!f.sharedMesh||!ValidBounds(f.sharedMesh.bounds,name)||!r||!r.sharedMaterial||!r.sharedMaterial.mainTexture
                    ||child.localPosition.sqrMagnitude>.0001f||Quaternion.Angle(child.localRotation,Quaternion.identity)>.1f
                    ||(child.localScale-Vector3.one).sqrMagnitude>.0001f)return false;
            }
            return true;
        }
        public static bool TryPlace(string name,Transform site,Vector3 maxSize,SurveyRoadNetwork net){
            var prefab=Resources.Load<GameObject>(Slot(name));
            if(!Valid(prefab,name))return false;
            var b=prefab.transform.Find("Near").GetComponent<MeshFilter>().sharedMesh.bounds;
            var size=b.size;
            float scale=Mathf.Min(maxSize.x/size.x,maxSize.y/size.y,maxSize.z/size.z);
            size*=scale;
            // Match the existing road-facing marker and footprint; never reshape the street network.
            for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++){
                var p=site.TransformPoint(new Vector3(x*size.x*.5f,0,z*size.z*.5f));
                if(!net.InBounds(p)||net.InWater(p)||net.Clearance(p)<.5f)return false;
            }
            var model=Object.Instantiate(prefab,site,false);
            model.transform.localPosition=Vector3.up*.055f;
            model.transform.localRotation=Quaternion.identity;
            model.transform.localScale=Vector3.one*scale;
            // A single modest exterior collider; gameplay marker stays outside it.
            var col=site.gameObject.AddComponent<BoxCollider>();
            col.center=Vector3.up*1.7f;
            col.size=new Vector3(size.x*.90f,3.4f,size.z*.90f);
            return true;
        }
    }
}
