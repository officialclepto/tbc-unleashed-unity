using System;
using UnityEngine;

namespace TBC.Preview
{
    // Original web assets 1, 3 and 4 were exported as separate display parts.
    // Reconstruct their precise part roles from the user's original buildCar() layout.
    // This operates only on new runtime instances; imported GLBs and saved prefabs are untouched.
    public static class LegacyVehicleVisual
    {
        static readonly int[][] WheelIds={new[]{0,2,3,4},new int[0],new[]{1,2,3,4},new[]{3,4,5,6}};
        public static bool TryBuild(GameObject source,Transform parent,int variant,PreviewStage stage,out Transform[] steering,out Transform[] rolling,out float radius,out Transform facingBody)
        {
            steering=null;rolling=null;radius=.33f;facingBody=null;
            if(!source||variant<0||variant>3||variant==1)return false;
            int bodyId=variant==0?1:variant==2?0:12;
            var body=FindPart(source,bodyId);if(!body)return false;
            // Recognize the legacy model by both its named body and source wheel set.
            int found=0;foreach(int id in WheelIds[variant])if(FindPart(source,id))found++;
            if(found<2)return false;
            var assembly=new GameObject("Assembled original vehicle").transform;assembly.SetParent(parent,false);
            try{
                float length=variant==0?4.15f:4.10f;
                float width=variant==0?1.84f:1.82f;
                float dia=variant==0?.68f:variant==2?.70f:.69f;
                radius=dia*.5f;float floor=-.50f;
                if(variant==0){
                    // Original shell: 4.68 long, 2.06 wide, 1.26 tall; scale to preview collider.
                    // Owner's Build 005 playtest confirms this body faced -Z, while
                    // W drives toward +Z. Flip ONLY the body; leave axles and physics aligned.
                    facingBody=Fit(body,assembly,"Crimson body",new Vector3(width,1.12f,length),new Vector3(0,floor+.70f,0),0,0,-90);
                }else if(variant==2){
                    Fit(body,assembly,"Pickup body",new Vector3(width,1.50f,length),new Vector3(0,floor+.85f,0),0,90,-90);
                }else{
                    // The sedan's original shell was authored as a mirrored side and shared base.
                    var side=Fit(body,assembly,"Sedan side",new Vector3(1.15f,1.15f,length),new Vector3(.25f,floor+.77f,0),-90,0,90);
                    var other=UnityEngine.Object.Instantiate(side,assembly,false);other.name="Sedan mirrored side";
                    other.localPosition=new Vector3(-.25f,side.localPosition.y,0);
                    var scale=other.localScale;scale.x=-scale.x;other.localScale=scale;
                    var lower=FindPart(source,11);
                    if(lower)Fit(lower,assembly,"Sedan lower body",new Vector3(1.68f,.49f,4.07f),new Vector3(0,floor+.40f,0),0,0,90);
                    stage.Box("Sedan cabin glazing",new Vector3(0,floor+1.00f,-.14f),new Vector3(1.23f,.40f,1.56f),new Color(.11f,.19f,.23f),false,assembly);
                }
                steering=new Transform[4];rolling=new Transform[4];
                int[] order={0,2,1,3};
                for(int j=0;j<4;j++){
                    int k=order[j];
                    float axleX=j%2==0?-.79f:.79f, axleZ=j<2?-1.30f:1.33f;
                    var pivot=new GameObject("Steer "+k).transform;pivot.SetParent(assembly,false);pivot.localPosition=new Vector3(axleX,floor+radius,axleZ);
                    var roll=new GameObject("Axle "+k).transform;roll.SetParent(pivot,false);
                    var wheel=FindPart(source,WheelIds[variant][j]);
                    if(wheel)Fit(wheel,roll,"Original wheel",new Vector3(.27f,dia,dia),Vector3.zero,90,0,90);
                    else{
                        // Allow a missing wheel mesh to be replaced without discarding the real body.
                        var tire=stage.Part("Replacement tire",PrimitiveType.Cylinder,Vector3.zero,new Vector3(dia,.135f,dia),new Color(.03f,.035f,.04f),false,roll);
                        tire.transform.localEulerAngles=new Vector3(0,0,90);
                    }
                    steering[k]=pivot;rolling[k]=roll;
                }
                foreach(var c in assembly.GetComponentsInChildren<Collider>(true))c.enabled=false;
                Debug.Log("TBC original vehicle assembled: "+variant+" (body "+body.name+", "+found+" source wheels).");
                return true;
            }catch(Exception ex){
                assembly.gameObject.SetActive(false);UnityEngine.Object.Destroy(assembly.gameObject);steering=rolling=null;facingBody=null;
                Debug.LogWarning("Could not assemble legacy vehicle "+variant+": "+ex.Message+"; using calibrated slot instead.");
                return false;
            }
        }
        static Transform FindPart(GameObject source,int id){
            string key="modelpart"+id;
            foreach(var t in source.GetComponentsInChildren<Transform>(true)){
                string name=t.name.Replace("_","").Replace("-","").Replace(" ","").ToLowerInvariant();
                if(name==key)return t;
            }
            return null;
        }
        static Transform Fit(Transform part,Transform parent,string name,Vector3 size,Vector3 position,float xRotation,float zRotation,float yaw){
            var fitted=new GameObject(name).transform;fitted.SetParent(parent,false);
            var offset=new GameObject("Center imported mesh").transform;offset.SetParent(fitted,false);
            var orientation=new GameObject("Convert source axis").transform;orientation.SetParent(offset,false);orientation.localRotation=Quaternion.Euler(0,yaw,0);
            var clone=UnityEngine.Object.Instantiate(part.gameObject,orientation,false);clone.SetActive(true);
            clone.transform.localPosition=Vector3.zero;
            // X rotation is retained by the glTFast X reflection; Z rotation changes sign.
            Vector3 e=clone.transform.localEulerAngles;e.x=xRotation;if(Mathf.Abs(zRotation)>.01f)e.z=zRotation;
            clone.transform.localEulerAngles=e;
            Bounds b=Measure(fitted);
            if(b.size.x<.001f||b.size.y<.001f||b.size.z<.001f)throw new InvalidOperationException("Empty part "+part.name);
            offset.localPosition=-b.center;
            fitted.localScale=new Vector3(size.x/b.size.x,size.y/b.size.y,size.z/b.size.z);
            fitted.localPosition=position;
            return fitted;
        }
        // Local mesh bounds, not world AABBs. Independent of the car's spawn rotation.
        static Bounds Measure(Transform root){
            bool any=false;Bounds result=new Bounds();
            foreach(var mf in root.GetComponentsInChildren<MeshFilter>(true)){
                if(!mf.sharedMesh)continue;
                var b=mf.sharedMesh.bounds;var m=root.worldToLocalMatrix*mf.transform.localToWorldMatrix;
                for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2){
                    var v=m.MultiplyPoint3x4(b.center+Vector3.Scale(b.extents,new Vector3(x,y,z)));
                    if(!any){result=new Bounds(v,Vector3.zero);any=true;}else result.Encapsulate(v);
                }
            }
            if(!any)throw new InvalidOperationException("No static mesh renderer found.");
            return result;
        }
    }
}
