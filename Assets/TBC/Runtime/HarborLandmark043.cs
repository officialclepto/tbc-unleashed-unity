using UnityEngine;
namespace TBC.Preview {
    internal static class HarborLandmark043 {
        // Do not introduce raw mesh colliders: local facade art is visual, with a conservative ground-level box.
        public static bool Place(string slot,Transform root,Vector3 size,bool solid=false,bool stretch=false){
            // 043 recovery: original converted models failed live visual QA. Keep them on disk,
            // not in the city. A later per-model approval must explicitly restore placement.
            return false;
        }
        public static bool Fit(GameObject prefab,Transform root,Vector3 size,bool solid=false,bool stretch=false){
            if(!prefab)return false;
            var model=Object.Instantiate(prefab,root,false);
            model.transform.localPosition=Vector3.zero;model.transform.localRotation=Quaternion.identity;
            foreach(var c in model.GetComponentsInChildren<Collider>(true))c.enabled=false;
            Bounds b=new Bounds();bool found=false;
            foreach(var renderer in model.GetComponentsInChildren<Renderer>(true)){
                if(!renderer.enabled)continue;
                var bounds=renderer.localBounds;
                for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2){
                    var p=root.InverseTransformPoint(renderer.transform.TransformPoint(bounds.center+Vector3.Scale(bounds.extents,new Vector3(x,y,z))));
                    if(!found){b=new Bounds(p,Vector3.zero);found=true;}else b.Encapsulate(p);
                }
            }
            if(!found||b.size.x<.001f||b.size.y<.001f||b.size.z<.001f){Object.Destroy(model);return false;}
            var f=new Vector3(size.x/b.size.x,size.y/b.size.y,size.z/b.size.z);
            if(!stretch)f=Vector3.one*Mathf.Min(f.x,f.y,f.z);
            model.transform.localScale=Vector3.Scale(model.transform.localScale,f);
            model.transform.localPosition=-Vector3.Scale(new Vector3(b.center.x,b.min.y,b.center.z),f);
            if(solid){
                var col=root.gameObject.AddComponent<BoxCollider>();
                var fit=Vector3.Scale(b.size,f);
                col.size=new Vector3(fit.x*.89f,Mathf.Min(3.5f,fit.y),fit.z*.89f);
                col.center=Vector3.up*col.size.y*.5f;
            }
            return true;
        }
    }
}
