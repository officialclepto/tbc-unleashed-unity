using UnityEngine;

namespace TBC.Preview
{
    // Arcade flight. Calibrated owner's prefab remains untouched; colliders belong to the runtime rig.
    public sealed class PreviewHelicopter
    {
        public readonly Transform Root;
        readonly Transform visual,main,tail;
        readonly Quaternion mainBase,tailBase;
        readonly Vector3 initial;
        readonly Vector2 lower,upper;readonly float ceiling,cruise;readonly System.Func<Vector3,bool> unsafeLanding;
        readonly BoxCollider body;
        readonly Rigidbody rigid;
        readonly RaycastHit[] hits=new RaycastHit[24];
        readonly Collider[] overlaps=new Collider[24];
        Vector3 velocity;
        float spin,heading;
        public float Altitude=>Mathf.Max(0,Root.position.y-initial.y);
        public float Speed=>new Vector2(velocity.x,velocity.z).magnitude;
        public bool Landed=>Altitude<.35f&&Speed<1.2f;
        public PreviewHelicopter(PreviewStage s,Vector3 position,Vector2? lower=null,Vector2? upper=null,float ceiling=52f,float cruise=18f,System.Func<Vector3,bool> unsafeLanding=null){
            this.lower=lower??new Vector2(-121,-54);this.upper=upper??new Vector2(106,NorthDistrict.North-5);this.ceiling=ceiling;this.cruise=cruise;this.unsafeLanding=unsafeLanding;
            initial=position+Vector3.up*.16f;
            Root=s.Group("Flyable helicopter",initial);Root.gameObject.layer=2;
            visual=s.Group("Flight visual",Vector3.zero,Root);
            var prefab=Resources.Load<GameObject>("Vehicles/Helicopter");
            if(prefab){
                var model=Object.Instantiate(prefab,visual,false);
                foreach(var c in model.GetComponentsInChildren<Collider>(true))c.enabled=false;
                main=Find(model.transform,"mainrotor");tail=Find(model.transform,"tailrotor");
            }else{
                var paint=new Color(.15f,.21f,.25f);
                s.Part("Cabin",PrimitiveType.Sphere,new Vector3(0,1.1f,.6f),new Vector3(2.0f,1.75f,3.8f),paint,false,visual);
                s.Part("Windshield",PrimitiveType.Sphere,new Vector3(0,1.28f,1.35f),new Vector3(1.81f,1.28f,2.55f),new Color(.10f,.29f,.35f),false,visual);
                s.Box("Tail boom",new Vector3(0,1.35f,-2.3f),new Vector3(.43f,.44f,3.5f),paint,false,visual);
                s.Box("Tail fin",new Vector3(0,1.9f,-4.1f),new Vector3(.22f,1.45f,.9f),paint,false,visual);
                foreach(float x in new[]{-.87f,.87f})s.Box("Landing skid",new Vector3(x,.13f,.2f),new Vector3(.14f,.19f,3.5f),paint,false,visual);
                main=s.Group("Main Rotor",new Vector3(0,2.3f,.4f),visual);
                s.Box("Blade",Vector3.zero,new Vector3(8.7f,.07f,.20f),paint,false,main);
                s.Box("Blade",Vector3.zero,new Vector3(.20f,.07f,8.7f),paint,false,main);
                tail=s.Group("Tail Rotor",new Vector3(.21f,1.9f,-4.2f),visual);
                s.Box("Tail blade",Vector3.zero,new Vector3(.07f,1.4f,.14f),paint,false,tail);
            }
            if(main)mainBase=main.localRotation;if(tail)tailBase=tail.localRotation;
            body=Root.gameObject.AddComponent<BoxCollider>();body.center=new Vector3(0,1.14f,-.5f);body.size=new Vector3(2.2f,2.2f,6.8f);
            // Kinematic body provides physical contact for the player/car, while the sweep prevents flying through buildings.
            rigid=Root.gameObject.AddComponent<Rigidbody>();rigid.isKinematic=true;rigid.useGravity=false;
        }
        static Transform Find(Transform parent,string name){
            foreach(var t in parent.GetComponentsInChildren<Transform>(true))if(t.name.Replace(" ","").Replace("_","").ToLowerInvariant()==name)return t;
            return null;
        }
        public bool ExitPoint(out Vector3 point){
            point=Root.position+Root.right*2.15f;point.y=.16f;
            if(!Landed||unsafeLanding!=null&&unsafeLanding(Root.position))return false;
            return !Physics.CheckCapsule(point+Vector3.up*.34f,point+Vector3.up*1.45f,.31f,~(1<<2),QueryTriggerInteraction.Ignore);
        }
        public void Reset(){Root.SetPositionAndRotation(initial,Quaternion.identity);velocity=Vector3.zero;heading=0;visual.localRotation=Quaternion.identity;}
        public void Tick(bool active,Vector2 move,bool climb,bool descend,float dt){
            if(!active){velocity=Vector3.zero;visual.localRotation=Quaternion.Slerp(visual.localRotation,Quaternion.identity,dt*5);return;}
            heading+=move.x*75f*dt;
            var rot=Quaternion.Euler(0,heading,0);
            var nextVelocity=rot*Vector3.forward*(move.y*cruise)+Vector3.up*((climb?1:0)-(descend?1:0))*6f;
            if(Altitude<.35f&&!climb){nextVelocity.x=nextVelocity.z=0;}
            velocity=Vector3.MoveTowards(velocity,nextVelocity,dt*12);
            var p=Root.position;
            var target=p+velocity*dt;
            target.x=Mathf.Clamp(target.x,lower.x,upper.x);target.z=Mathf.Clamp(target.z,lower.y,upper.y);
            target.y=Mathf.Clamp(target.y,initial.y,ceiling);
            if(unsafeLanding!=null&&unsafeLanding(target))target.y=Mathf.Max(target.y,4f);
            Vector3 displacement=target-p;
            // Sweep the cabin against world geometry, and reject a blocked rotation/landing.
            int count=displacement.sqrMagnitude>.000001f?Physics.BoxCastNonAlloc(p+Root.rotation*body.center,body.size*.48f,displacement.normalized,hits,Root.rotation,displacement.magnitude,~(1<<2),QueryTriggerInteraction.Ignore):0;
            bool clear=true;
            for(int i=0;i<count;i++)if(hits[i].collider&&(Mathf.Abs(hits[i].normal.y)<.75f || velocity.y<0&&hits[i].point.y>.15f)){clear=false;break;}
            if(clear){
                int n=Physics.OverlapBoxNonAlloc(target+rot*body.center,body.size*.47f,overlaps,rot,~(1<<2),QueryTriggerInteraction.Ignore);
                for(int i=0;i<n;i++)if(overlaps[i]&&overlaps[i].bounds.max.y>.12f){clear=false;break;}
            }
            if(clear){Root.SetPositionAndRotation(target,rot);if(target.y<=initial.y+.01f&&velocity.y<0)velocity.y=0;}
            else {velocity=Vector3.zero;heading=Root.eulerAngles.y;}
            visual.localRotation=Quaternion.Slerp(visual.localRotation,Quaternion.Euler(move.y*8f,0,-move.x*13f),dt*4);
            spin=(spin+dt*1550f)%360;
            if(main)main.localRotation=mainBase*Quaternion.AngleAxis(spin,Vector3.up);
            if(tail)tail.localRotation=tailBase*Quaternion.AngleAxis(spin*2,Vector3.right);
        }
    }
}
