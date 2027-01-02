using System;
using System.Collections.Generic;
using UnityEngine;

namespace TBC.Preview
{
    // Local sampled joint rotations. Never replace the source prefab, avatar or controller.
    public sealed class MotionBank045 : ScriptableObject
    {
        public const string Slot=LandmarkDetail044.Prefix+"MotionBank045";
        public static readonly string[] Keys={"Idle","Walk","Run","Jab","Cross","Hook","Kick","Crouch","Jump","Land"};
        [Serializable] public sealed class Take {
            public string key,source;
            public string[] paths;
            public Quaternion[] rotations;
            public int frames;
            public float length,phase;
            public bool Valid=>paths!=null&&paths.Length>=10&&paths.Length<=64&&frames>=2&&frames<=241&&rotations!=null&&rotations.Length==paths.Length*frames&&length>=.3f&&length<=8.01f;
            public Quaternion Sample(int i,float at){
                float pos=Mathf.Clamp01(at)*(frames-1);
                int a=Mathf.Min(frames-2,(int)pos);
                return Quaternion.Slerp(rotations[i*frames+a],rotations[i*frames+a+1],pos-a);
            }
        }
        public GameObject actor;
        public RuntimeAnimatorController controller;
        public bool gaitEnabled,actionsEnabled;public bool footAssist=true;
        // Legacy whole-body banks need explicit re-approval for the protected 045.1 layer.
        public int gaitSafetyRevision;
        public const int ProtectedGaitRevision=1;
        // Only these six leg roles may be modified by gait. No hip, spine, arm, neck,
        // shoulder or hand rotations, even when present in a legacy baked sample.
        public static int LegRole(string path){
            if(string.IsNullOrEmpty(path))return -1;
            string n=CleptoActions.Bone(path);
            string[][] names={new[]{"leftupleg","leftupperleg","leftthigh"},new[]{"leftleg","leftlowerleg","leftshin","leftcalf"},new[]{"leftfoot","leftankle"},
                              new[]{"rightupleg","rightupperleg","rightthigh"},new[]{"rightleg","rightlowerleg","rightshin","rightcalf"},new[]{"rightfoot","rightankle"}};
            for(int i=0;i<names.Length;i++)foreach(string name in names[i])if(n.EndsWith(name,StringComparison.Ordinal))return i;
            return -1;
        }
        public static int[] SafeLegIndices(Take take){
            if(take==null||!take.Valid)return null;
            int[] result={-1,-1,-1,-1,-1,-1};
            for(int i=0;i<take.paths.Length;i++){
                int role=LegRole(take.paths[i]);if(role<0)continue;
                if(result[role]>=0)return null;
                result[role]=i;
            }
            foreach(int i in result)if(i<0)return null;
            return result;
        }
        public bool ProtectedGaitReady{
            get{
                if(!gaitEnabled||gaitSafetyRevision!=ProtectedGaitRevision||takes==null)return false;
                return Array.Exists(takes,t=>t!=null&&t.key=="Walk"&&SafeLegIndices(t)!=null)
                    &&Array.Exists(takes,t=>t!=null&&t.key=="Run"&&SafeLegIndices(t)!=null);
            }
        }
        public float walkStride=1.55f,runStride=2.6f;
        public Take[] takes=Array.Empty<Take>();
        public bool Matches(GameObject source,Animator a)=>source&&a&&actor==source&&controller==a.runtimeAnimatorController&&takes!=null;
    }

    internal sealed class MotionPlayer045
    {
        sealed class Channel {public MotionBank045.Take take;public Transform[] joints;public int[] legs;}
        readonly MotionBank045 bank;
        readonly bool compatible,allowActions;
        public bool FootAssist=>!compatible||bank.footAssist;
        readonly Dictionary<string,Channel> channels=new Dictionary<string,Channel>();
        readonly Dictionary<Transform,Quaternion> previous=new Dictionary<Transform,Quaternion>(),applied=new Dictionary<Transform,Quaternion>();
        float move,fast;
        readonly Quaternion[] legPose=new Quaternion[6];
        readonly bool protectedGait;
        const float MaxLegDifference=48f;
        public bool ReadyGait=>protectedGait;
        public bool Has(string key)=>compatible&&allowActions&&bank&&bank.actionsEnabled&&!string.IsNullOrEmpty(key)&&channels.ContainsKey(key);
        public MotionPlayer045(Animator a,GameObject source){
            bank=Resources.Load<MotionBank045>(MotionBank045.Slot);
            if(!bank||!bank.Matches(source,a))return;compatible=true;allowActions=a.isHuman;
            foreach(var take in bank.takes){
                if(take==null||!take.Valid||string.IsNullOrEmpty(take.key))continue;
                var joints=new Transform[take.paths.Length];bool valid=true;
                for(int i=0;i<joints.Length;i++){
                    if(string.IsNullOrEmpty(take.paths[i])||!(joints[i]=a.transform.Find(take.paths[i]))){valid=false;break;}
                }
                if(valid)channels[take.key]=new Channel{take=take,joints=joints,legs=MotionBank045.SafeLegIndices(take)};
            }
            if(bank.ProtectedGaitReady&&channels.TryGetValue("Walk",out var walk)&&channels.TryGetValue("Run",out var run)&&walk.legs!=null&&run.legs!=null){
                bool same=true;
                for(int i=0;i<6;i++)same&=walk.joints[walk.legs[i]]==run.joints[run.legs[i]];
                for(int side=0;side<=3;side+=3){
                    var thigh=walk.joints[walk.legs[side]];var shin=walk.joints[walk.legs[side+1]];var foot=walk.joints[walk.legs[side+2]];
                    same&=shin.IsChildOf(thigh)&&foot.IsChildOf(shin);
                }
                protectedGait=same;
            }
        }
        public void Restore(){
            foreach(var p in applied)if(p.Key&&Quaternion.Angle(p.Key.localRotation,p.Value)<.06f)p.Key.localRotation=previous[p.Key];
            applied.Clear();previous.Clear();
        }
        public void Reset(){Restore();move=fast=0;}
        void Save(Transform t){if(!previous.ContainsKey(t))previous[t]=t.localRotation;}
        void Apply(Channel ch,float at,float w){
            if(w<.001f)return;
            for(int i=0;i<ch.joints.Length;i++){
                var t=ch.joints[i];if(!t)continue;Save(t);
                t.localRotation=Quaternion.Slerp(t.localRotation,ch.take.Sample(i,at),w);applied[t]=t.localRotation;
            }
        }
        // The 044 native animation must already have evaluated this frame. Idle and
        // every joint above the thighs remain entirely native. A bad retarget never
        // replaces the base pose, and a large mismatch drops the entire leg layer.
        public bool Gait(float speed,float dt,float nativeCycle){
            if(!ReadyGait)return false;
            dt=Mathf.Clamp(dt,0,.075f);speed=Mathf.Clamp(speed,0,6.2f);
            move=Mathf.Lerp(move,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.15f,1.45f,speed)),1-Mathf.Exp(-dt*10));
            fast=Mathf.Lerp(fast,Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.85f,5.8f,speed)),1-Mathf.Exp(-dt*9));
            if(speed<.15f||move<.01f)return false;
            var walk=channels["Walk"];var run=channels["Run"];
            float wp=Mathf.Repeat(nativeCycle+walk.take.phase,1),rp=Mathf.Repeat(nativeCycle+run.take.phase,1);
            float maxDifference=0;
            for(int i=0;i<6;i++){
                var joint=walk.joints[walk.legs[i]];
                legPose[i]=Quaternion.Slerp(walk.take.Sample(walk.legs[i],wp),run.take.Sample(run.legs[i],rp),fast);
                // Check all six BEFORE applying any rotation. Preserve native timing and
                // prevent extreme local offsets or partially modified leg chains.
                float difference=Quaternion.Angle(joint.localRotation,legPose[i]);
                if(float.IsNaN(difference)||difference>MaxLegDifference)return false;
                maxDifference=Mathf.Max(maxDifference,difference);
            }
            // Fade to zero before hitting the guard, rather than popping to the base.
            float weight=move*.45f*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(28f,MaxLegDifference,maxDifference)));
            if(weight<.001f)return false;
            for(int i=0;i<6;i++){
                Transform t=walk.joints[walk.legs[i]];
                Save(t);t.localRotation=Quaternion.Slerp(t.localRotation,legPose[i],weight);applied[t]=t.localRotation;
            }
            return true;
        }
        public bool Action(string key,float phase,float weight){
            if(!Has(key)||weight<=0)return false;
            Apply(channels[key],Mathf.Clamp01(phase),Mathf.Clamp01(weight));return true;
        }
    }
}
