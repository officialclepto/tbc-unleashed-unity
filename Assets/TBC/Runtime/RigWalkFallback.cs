using System.Collections.Generic;
using UnityEngine;

namespace TBC.Preview
{
    // For imported NPCs whose original rig has an idle but no walking/running clip.
    // The verified officer GLB has Hips, Left/RightUpLeg, Leg, Foot and Arm/ForeArm.
    // Two-bone stepping is synthesized on that exact skin; no mismatched animation curves,
    // no prefab changes, and no translation of the gameplay root.
    public sealed class RigWalkFallback
    {
        sealed class Leg
        {
            public Transform thigh,shin,foot;
            public Vector3 restFoot;public Quaternion restFootRotation;
            public float upper,lower;
        }
        readonly Transform root,hips,leftArm,rightArm,leftElbow,rightElbow,spine;
        readonly Leg left,right;
        readonly Dictionary<Transform,Quaternion> restRotations=new Dictionary<Transform,Quaternion>();
        Vector3 restHips;bool captured,needsRestore;
        float speed,weight,phase,stepLength,delta;
        public bool Ready=>left!=null&&right!=null;
        public RigWalkFallback(Transform model,Transform gameplayRoot){
            root=gameplayRoot;
            var bones=model.GetComponentsInChildren<Transform>(true);
            hips=Find(bones,"hips","pelvis");
            left=MakeLeg(bones,true);right=MakeLeg(bones,false);
            leftArm=Find(bones,"leftarm","leftupperarm");rightArm=Find(bones,"rightarm","rightupperarm");
            leftElbow=Find(bones,"leftforearm","leftlowerarm");rightElbow=Find(bones,"rightforearm","rightlowerarm");
            spine=Find(bones,"spine","spine02","spine2","chest");
        }
        internal static Transform Find(Transform[] bones,params string[] names){
            foreach(var name in names)foreach(var bone in bones){
                string n=bone.name.ToLowerInvariant().Replace("_","").Replace("-","").Replace(" ","").Replace(":","");
                if(n==name||n=="mixamorig"+name||n=="bip01"+name)return bone;
            }
            return null;
        }
        static Leg MakeLeg(Transform[] bones,bool isLeft){
            string side=isLeft?"left":"right";
            var a=Find(bones,side+"upleg",side+"thigh",side+"upperleg");
            var b=Find(bones,side+"leg",side+"shin",side+"lowerleg");
            var c=Find(bones,side+"foot",side+"ankle");
            if(!a||!b||!c||!b.IsChildOf(a)||!c.IsChildOf(b))return null;
            return new Leg{thigh=a,shin=b,foot=c};
        }
        void Add(Transform t){if(t&&!restRotations.ContainsKey(t))restRotations.Add(t,t.localRotation);}
        void CaptureLeg(Leg leg){
            Add(leg.thigh);Add(leg.shin);Add(leg.foot);
            leg.restFoot=root.InverseTransformPoint(leg.foot.position);
            leg.restFootRotation=Quaternion.Inverse(root.rotation)*leg.foot.rotation;
            leg.upper=Vector3.Distance(leg.thigh.position,leg.shin.position);
            leg.lower=Vector3.Distance(leg.shin.position,leg.foot.position);
        }
        void Capture(){
            Add(hips);Add(spine);Add(leftArm);Add(rightArm);Add(leftElbow);Add(rightElbow);
            CaptureLeg(left);CaptureLeg(right);
            if(hips)restHips=hips.localPosition;
            captured=true;
        }
        public void Motion(float metersPerSecond,float dt){
            speed=Mathf.Max(0,metersPerSecond);delta=Mathf.Max(0,dt);
        }
        void Restore(){
            foreach(var pair in restRotations)if(pair.Key)pair.Key.localRotation=pair.Value;
            if(hips)hips.localPosition=restHips;
        }
        public void Apply(){
            if(!Ready)return;
            // The first LateUpdate follows the original Animator evaluation, so capture the
            // natural officer idle pose, not an arbitrary T-pose.
            if(!captured)Capture();
            float desire=Mathf.Clamp01(speed/.65f);
            weight=Mathf.MoveTowards(weight,desire,delta*6);
            if(weight<.001f){
                if(needsRestore){Restore();needsRestore=false;}
                return;
            }
            if(left.upper<.03f||left.lower<.03f||right.upper<.03f||right.lower<.03f)return;
            needsRestore=true;Restore();
            stepLength=Mathf.Lerp(.38f,.82f,Mathf.Clamp01(speed/2.8f));
            // The stance travels one stepLength at the same speed as the controller.
            phase=Mathf.Repeat(phase+speed*delta*.61f/Mathf.Max(.22f,stepLength),1);
            float wave=Mathf.Sin(phase*2*Mathf.PI);
            if(hips&&hips.parent){
                float bob=(-.025f+.022f*Mathf.Cos(phase*4*Mathf.PI))*weight;
                hips.localPosition=restHips+hips.parent.InverseTransformVector(root.up*bob);
            }
            Solve(left,phase);Solve(right,Mathf.Repeat(phase+.5f,1));
            Swing(leftArm,-wave*20*weight);Swing(rightArm,wave*20*weight);
            Swing(leftElbow,-(8+Mathf.Max(0,-wave)*14)*weight);
            Swing(rightElbow,-(8+Mathf.Max(0,wave)*14)*weight);
            if(spine)spine.rotation=Quaternion.AngleAxis(wave*3.5f*weight,root.up)*spine.rotation;
        }
        void Swing(Transform bone,float degrees){
            if(bone)bone.rotation=Quaternion.AngleAxis(degrees,root.right)*bone.rotation;
        }
        void Solve(Leg leg,float cycle){
            const float stance=.61f;
            float forward,lift=0;
            if(cycle<stance)forward=Mathf.Lerp(stepLength*.5f,-stepLength*.5f,cycle/stance);
            else{
                float t=(cycle-stance)/(1-stance);
                forward=Mathf.Lerp(-stepLength*.5f,stepLength*.5f,Mathf.SmoothStep(0,1,t));
                lift=Mathf.Sin(t*Mathf.PI)*Mathf.Lerp(.08f,.18f,Mathf.Clamp01(speed/2.8f));
            }
            Vector3 goal=root.TransformPoint(leg.restFoot+new Vector3(0,lift*weight,forward*weight));
            Vector3 h=leg.thigh.position,d=goal-h;float raw=d.magnitude;
            if(raw<.001f)return;
            Vector3 line=d/raw;
            float a=leg.upper,b=leg.lower,length=Mathf.Clamp(raw,Mathf.Abs(a-b)+.001f,a+b-.001f);
            float along=(a*a+length*length-b*b)/(2*length);
            float bend=Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            Vector3 kneeForward=Vector3.ProjectOnPlane(root.forward,line);
            if(kneeForward.sqrMagnitude<.001f)kneeForward=Vector3.ProjectOnPlane(root.right,line);
            if(kneeForward.sqrMagnitude<.001f)return;
            Vector3 knee=h+line*along+kneeForward.normalized*bend;
            Vector3 ankle=h+line*length;
            Aim(leg.thigh,leg.shin.position-leg.thigh.position,knee-leg.thigh.position);
            Aim(leg.shin,leg.foot.position-leg.shin.position,ankle-leg.shin.position);
            leg.foot.rotation=root.rotation*leg.restFootRotation;
        }
        static void Aim(Transform bone,Vector3 from,Vector3 to){
            if(from.sqrMagnitude>.00001f&&to.sqrMagnitude>.00001f)
                bone.rotation=Quaternion.FromToRotation(from,to)*bone.rotation;
        }
    }
}
