using System.Collections.Generic;
using UnityEngine;

namespace TBC.Preview
{
    // Preview-only upper-body strike posing on the imported player's own skeleton.
    // It never changes a prefab, animation clip, physics root or the moving legs.
    public sealed class RigStrikeFallback
    {
        sealed class Arm {public Transform upper,elbow,hand;}
        readonly Transform root,spine;
        readonly Arm left,right;
        readonly Dictionary<Transform,Quaternion> basePose=new Dictionary<Transform,Quaternion>();
        readonly Dictionary<Transform,Quaternion> applied=new Dictionary<Transform,Quaternion>();
        int move=-1;float phase;bool guard;
        public bool Ready=>left!=null&&right!=null;
        public RigStrikeFallback(Transform model,Transform root){
            this.root=root;
            var bones=model.GetComponentsInChildren<Transform>(true);
            left=GetArm(bones,"left");right=GetArm(bones,"right");
            spine=RigWalkFallback.Find(bones,"chest","spine2","spine02","spine");
        }
        // This last layer follows both sockets while preserving the animation below it.
        // Unwind before StreetMotion restores its own layer, including on rigs without an Animator.
        readonly Quaternion[] priorGrip=new Quaternion[4],lastGrip=new Quaternion[4];
        bool fitted;
        Transform Joint(int index)=>index==0?right.upper:index==1?right.elbow:index==2?left.upper:left.elbow;
        public void RestoreGrip(){
            if(!fitted)return;
            for(int i=0;i<4;i++){
                var t=Joint(i);
                if(t&&Quaternion.Angle(t.localRotation,lastGrip[i])<.05f)t.localRotation=priorGrip[i];
            }
            fitted=false;
        }
        static float Reach(Arm a)=>Vector3.Distance(a.upper.position,a.elbow.position)+Vector3.Distance(a.elbow.position,a.hand.position);
        public void FitGrip(Quaternion view,int slot,float reload,float raise,float kick){
            if(!Ready)return;
            float length=Reach(right),other=Reach(left);
            if(Mathf.Min(length,other)<.22f)return;
            for(int i=0;i<4;i++)priorGrip[i]=Joint(i).localRotation;
            var middle=(left.upper.position+right.upper.position)*.5f;
            float reach=slot==1?.77f:slot==2?.60f:.51f;
            var offset=slot==1?new Vector3(-.052f,-.017f,.029f):
                slot==4?new Vector3(-.055f,.012f,.17f):new Vector3(-.032f,.014f,slot==2?.127f:.203f);
            var target=middle+root.right*length*(slot==4?.30f:.185f)
                +view*new Vector3(0,-.11f-.135f*reload-.12f*raise,reach*length-kick*.033f);
            // Keep both grips within reach on shorter arms. Release the front grip during the reload.
            var support=view*offset;
            var extra=target+support-left.upper.position;
            target-=(extra-Vector3.ClampMagnitude(extra,other*.975f))*(1-reload);
            Solve(right,1,target);
            var handGoal=right.hand.position+support;
            var low=middle-root.right*.13f-root.up*.36f+root.forward*.21f;
            Solve(left,-1,Vector3.Lerp(handGoal,low,reload*reload));
            for(int i=0;i<4;i++)lastGrip[i]=Joint(i).localRotation;
            fitted=true;
        }
        static Arm GetArm(Transform[] bones,string side){
            var a=RigWalkFallback.Find(bones,side+"arm",side+"upperarm");
            var b=RigWalkFallback.Find(bones,side+"forearm",side+"lowerarm");
            var c=RigWalkFallback.Find(bones,side+"hand",side+"wrist");
            return a&&b&&c&&b.IsChildOf(a)&&c.IsChildOf(b)?new Arm{upper=a,elbow=b,hand=c}:null;
        }
        public void Set(int attack,float progress,bool guarded=false){move=attack;phase=Mathf.Clamp01(progress);guard=guarded;}
        void RestorePrevious(){
            // Animator normally replaces last frame's pose. Restore only if it didn't.
            foreach(var pair in applied)if(pair.Key&&Quaternion.Angle(pair.Key.localRotation,pair.Value)<.05f)
                pair.Key.localRotation=basePose[pair.Key];
            applied.Clear();basePose.Clear();
        }
        void Save(Transform t){if(t&&!basePose.ContainsKey(t))basePose[t]=t.localRotation;}
        public void Apply(){
            if(!Ready)return;
            RestorePrevious();
            if(move<0&&!guard)return;
            Save(spine);Save(left.upper);Save(left.elbow);Save(left.hand);Save(right.upper);Save(right.elbow);Save(right.hand);
            float windup=Mathf.Clamp01(phase/.16f),returnWeight=Mathf.Clamp01((1-phase)/.25f);
            float weight=guard?1:Mathf.Min(windup,returnWeight);
            float extension=phase<.38f?Mathf.SmoothStep(0,1,Mathf.InverseLerp(.10f,.38f,phase)):1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.38f,.83f,phase));
            if(move<0)extension=0;bool hitLeft=move%2==0;
            if(spine)spine.rotation=Quaternion.AngleAxis((hitLeft?1:-1)*extension*weight*(move==2?37f:move==3?26f:19f),root.up)*spine.rotation;
            PoseArm(left,-1,move>=0&&hitLeft,extension,weight,move);
            PoseArm(right,1,move>=0&&!hitLeft,extension,weight,move);
            foreach(var pair in basePose)applied[pair.Key]=pair.Key.localRotation;
        }
        void PoseArm(Arm arm,int side,bool strike,float extension,float weight,int attack){
            bool hook=attack==2,uppercut=attack==3;
            Vector3 shoulder=arm.upper.position,elbow=arm.elbow.position,hand=arm.hand.position;
            float upper=Vector3.Distance(shoulder,elbow),lower=Vector3.Distance(elbow,hand);
            float reach=upper+lower;if(reach<.1f)return;
            Vector3 guard=shoulder+root.forward*reach*.34f+root.up*reach*.10f-root.right*side*reach*.12f;
            Vector3 end=shoulder+root.forward*reach*(hook?.77f:.94f)+root.up*reach*(uppercut?.45f:.05f)-root.right*side*reach*(hook?.53f:.12f);
            Vector3 arc=hook?root.right*side*reach*.42f*Mathf.Sin(extension*Mathf.PI):uppercut?-root.up*reach*.28f*Mathf.Sin(extension*Mathf.PI):Vector3.zero;
            Vector3 goal=Vector3.Lerp(hand,strike?Vector3.Lerp(guard,end,extension)+arc:guard,weight);
            Solve(arm,side,goal);
        }
        void Solve(Arm arm,int side,Vector3 goal){
            Vector3 shoulder=arm.upper.position,elbow=arm.elbow.position,hand=arm.hand.position;
            float upper=Vector3.Distance(shoulder,elbow),lower=Vector3.Distance(elbow,hand);
            float reach=upper+lower;
            if(Mathf.Min(upper,lower)<.005f)return;
            Vector3 line=goal-shoulder;float raw=line.magnitude;if(raw<.001f)return;line/=raw;
            float d=Mathf.Clamp(raw,Mathf.Abs(upper-lower)+.001f,reach-.001f);
            float along=(upper*upper+d*d-lower*lower)/(2*d);
            float bend=Mathf.Sqrt(Mathf.Max(0,upper*upper-along*along));
            Vector3 pole=Vector3.ProjectOnPlane(-root.up+root.right*side*.55f,line);
            if(pole.sqrMagnitude<.0001f)return;
            Vector3 knee=shoulder+line*along+pole.normalized*bend;
            Aim(arm.upper,arm.elbow.position-arm.upper.position,knee-arm.upper.position);
            Aim(arm.elbow,arm.hand.position-arm.elbow.position,shoulder+line*d-arm.elbow.position);
        }
        static void Aim(Transform bone,Vector3 a,Vector3 b){
            if(a.sqrMagnitude>.00001f&&b.sqrMagnitude>.00001f)bone.rotation=Quaternion.FromToRotation(a,b)*bone.rotation;
        }
    }
}
