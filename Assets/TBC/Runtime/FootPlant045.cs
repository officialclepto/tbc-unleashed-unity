using UnityEngine;

namespace TBC.Preview
{
    // Conservative foot contact correction for the player only. Two short ground probes;
    // never move the CharacterController, extend bones, or operate during combat/air/vehicles.
    internal sealed class FootPlant045
    {
        sealed class Leg {
            public Transform thigh,knee,foot;
            public Vector3 last,anchor;
            public bool sampled,locked;
            public Quaternion beforeThigh,beforeKnee,beforeFoot,afterThigh,afterKnee,afterFoot;
            public bool applied;
        }
        readonly Transform root;
        readonly Leg left,right;
        Vector3 lastRoot;bool sampledRoot;
        public FootPlant045(Animator a,Transform root){
            this.root=root;
            if(!a||a.isHuman)return; // Humanoid uses the existing foot IK.
            var bones=a.GetComponentsInChildren<Transform>(true);
            left=Find(bones,"left");right=Find(bones,"right");
        }
        static Leg Find(Transform[] bones,string side){
            Transform Bone(params string[] keys){
                foreach(var b in bones)foreach(string key in keys)
                    if(CleptoActions.Bone(b.name)==side+key)return b;
                return null;
            }
            var t=Bone("upleg","upperleg","thigh");var k=Bone("leg","lowerleg","shin","calf");var f=Bone("foot","ankle");
            return t&&k&&f&&k.IsChildOf(t)&&f.IsChildOf(k)?new Leg{thigh=t,knee=k,foot=f}:null;
        }
        static void RestoreLeg(Leg l){
            if(l==null||!l.applied)return;
            if(Quaternion.Angle(l.thigh.localRotation,l.afterThigh)<.05f)l.thigh.localRotation=l.beforeThigh;
            if(Quaternion.Angle(l.knee.localRotation,l.afterKnee)<.05f)l.knee.localRotation=l.beforeKnee;
            if(Quaternion.Angle(l.foot.localRotation,l.afterFoot)<.05f)l.foot.localRotation=l.beforeFoot;
            l.applied=false;
        }
        public void Restore(){RestoreLeg(left);RestoreLeg(right);}
        public void Reset(){
            Restore();sampledRoot=false;
            if(left!=null)left.sampled=left.locked=false;if(right!=null)right.sampled=right.locked=false;
        }
        public void Apply(float speed,float dt){
            if(left==null||right==null||dt<=0)return;
            if(sampledRoot&&Vector3.Distance(lastRoot,root.position)>.6f)Reset();
            sampledRoot=true;lastRoot=root.position;
            Plant(left,speed,dt);Plant(right,speed,dt);
        }
        void Plant(Leg l,float speed,float dt){
            Vector3 foot=l.foot.position;
            float velocity=l.sampled?Vector3.Distance(l.last,foot)/Mathf.Max(.008f,dt):9f;
            l.last=foot;l.sampled=true;
            float upper=Vector3.Distance(l.thigh.position,l.knee.position),lower=Vector3.Distance(l.knee.position,foot);
            if(upper<.12f||lower<.12f||upper+lower>1.45f){l.locked=false;return;}
            // Keep the original animated ankle height relative to sole; only correct planted contacts.
            if(!Physics.Raycast(foot+Vector3.up*.15f,Vector3.down,out var hit,.40f,~(1<<2),QueryTriggerInteraction.Ignore)
                ||hit.collider.transform.IsChildOf(root)||hit.normal.y<.82f){l.locked=false;return;}
            float height=foot.y-hit.point.y;
            if(height<-.035f||height>.155f||speed>4.2f){l.locked=false;return;}
            if(!l.locked&&velocity<.7f){l.locked=true;l.anchor=foot;}
            if(!l.locked)return;
            Vector3 goal=l.anchor;goal.y=Mathf.Max(hit.point.y+.025f,goal.y);
            float delta=Vector3.Distance(goal,foot);
            if(delta>.13f||velocity>1.6f){l.locked=false;return;}
            goal=Vector3.Lerp(foot,goal,.72f*Mathf.Clamp01(1-speed/5f));
            Vector3 hip=l.thigh.position,line=goal-hip;float d=line.magnitude;
            if(d<.001f||d>upper+lower-.006f||d<Mathf.Abs(upper-lower)+.005f)return;
            line/=d;
            Vector3 bend=Vector3.ProjectOnPlane(l.knee.position-hip,line);
            if(bend.sqrMagnitude<.0001f)return;
            float along=(upper*upper+d*d-lower*lower)/(2*d);
            Vector3 knee=hip+line*along+bend.normalized*Mathf.Sqrt(Mathf.Max(0,upper*upper-along*along));
            l.beforeThigh=l.thigh.localRotation;l.beforeKnee=l.knee.localRotation;l.beforeFoot=l.foot.localRotation;
            Quaternion footRotation=l.foot.rotation;
            l.thigh.rotation=Quaternion.FromToRotation(l.knee.position-hip,knee-hip)*l.thigh.rotation;
            l.knee.rotation=Quaternion.FromToRotation(l.foot.position-l.knee.position,goal-l.knee.position)*l.knee.rotation;
            l.foot.rotation=footRotation;
            l.afterThigh=l.thigh.localRotation;l.afterKnee=l.knee.localRotation;l.afterFoot=l.foot.localRotation;l.applied=true;
        }
    }
}
