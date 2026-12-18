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
        public float walkStride=1.55f,runStride=2.6f;
        public Take[] takes=Array.Empty<Take>();
        public bool Matches(GameObject source,Animator a)=>source&&a&&actor==source&&controller==a.runtimeAnimatorController&&takes!=null;
    }

    internal sealed class MotionPlayer045
    {
        sealed class Channel {public MotionBank045.Take take;public Transform[] joints;}
        readonly MotionBank045 bank;
        readonly bool compatible;
        public bool FootAssist=>!compatible||bank.footAssist;
        readonly Dictionary<string,Channel> channels=new Dictionary<string,Channel>();
        readonly Dictionary<Transform,Quaternion> previous=new Dictionary<Transform,Quaternion>(),applied=new Dictionary<Transform,Quaternion>();
        float cycle,idleTime,move,fast;
        public bool ReadyGait=>bank&&bank.gaitEnabled&&channels.ContainsKey("Idle")&&channels.ContainsKey("Walk")&&channels.ContainsKey("Run")&&bank.walkStride>=.8f&&bank.walkStride<=3&&bank.runStride>=1.4f&&bank.runStride<=4;
        public bool Has(string key)=>compatible&&bank&&bank.actionsEnabled&&!string.IsNullOrEmpty(key)&&channels.ContainsKey(key);
        public MotionPlayer045(Animator a,GameObject source){
            bank=Resources.Load<MotionBank045>(MotionBank045.Slot);
            if(!bank||!bank.Matches(source,a))return;compatible=true;
            foreach(var take in bank.takes){
                if(take==null||!take.Valid||string.IsNullOrEmpty(take.key))continue;
                var joints=new Transform[take.paths.Length];bool valid=true;
                for(int i=0;i<joints.Length;i++){
                    if(string.IsNullOrEmpty(take.paths[i])||!(joints[i]=a.transform.Find(take.paths[i]))){valid=false;break;}
                }
                if(valid)channels[take.key]=new Channel{take=take,joints=joints};
            }
        }
        public void Restore(){
            foreach(var p in applied)if(p.Key&&Quaternion.Angle(p.Key.localRotation,p.Value)<.06f)p.Key.localRotation=previous[p.Key];
            applied.Clear();previous.Clear();
        }
        public void Reset(){Restore();cycle=idleTime=move=fast=0;}
        void Save(Transform t){if(!previous.ContainsKey(t))previous[t]=t.localRotation;}
        void Apply(Channel ch,float at,float w){
            if(w<.001f)return;
            for(int i=0;i<ch.joints.Length;i++){
                var t=ch.joints[i];if(!t)continue;Save(t);
                t.localRotation=Quaternion.Slerp(t.localRotation,ch.take.Sample(i,at),w);applied[t]=t.localRotation;
            }
        }
        public bool Gait(float speed,float dt){
            if(!ReadyGait)return false;
            dt=Mathf.Clamp(dt,0,.075f);speed=Mathf.Clamp(speed,0,6.2f);
            move=Mathf.Lerp(move,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.07f,1.45f,speed)),1-Mathf.Exp(-dt*(speed<.1f?9:13)));
            fast=Mathf.Lerp(fast,Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.85f,5.8f,speed)),1-Mathf.Exp(-dt*9));
            cycle=Mathf.Repeat(cycle+speed*dt/Mathf.Lerp(bank.walkStride,bank.runStride,fast),1);
            var idle=channels["Idle"];var walk=channels["Walk"];var run=channels["Run"];
            idleTime=Mathf.Repeat(idleTime+dt,idle.take.length);
            // All takes were baked to the same mapped skeleton. Apply normalized blend weights.
            Apply(idle,idleTime/idle.take.length,1);
            float w=move*(1-fast),r=move*fast;
            Apply(walk,Mathf.Repeat(cycle+walk.take.phase,1),w/Mathf.Max(.001f,1-r));
            Apply(run,Mathf.Repeat(cycle+run.take.phase,1),r);
            return true;
        }
        public bool Action(string key,float phase,float weight){
            if(!Has(key)||weight<=0)return false;
            Apply(channels[key],Mathf.Clamp01(phase),Mathf.Clamp01(weight));return true;
        }
    }
}
