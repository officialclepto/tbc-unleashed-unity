using UnityEngine;
using System;
using System.Collections.Generic;

namespace TBC.Preview
{
    // Rotations only. No root motion, avatar scale, imported controllers or prefabs are modified.
    [PreferBinarySerialization]
    public sealed class CleptoActions : ScriptableObject
    {
        [Serializable] public sealed class Take {
            public string key;
            public int frames;
            public string[] bones;
            public Quaternion[] rotations;
        }
        public GameObject actor;
        public Take[] takes;
        public static string Bone(string path){
            string n=path.Substring(path.LastIndexOf('/')+1).ToLowerInvariant();
            return n.Replace("mixamorig","").Replace(":","").Replace("_","").Replace("-","").Replace(" ","");
        }
        public static bool IsLimb(string name){
            return name.StartsWith("spine",StringComparison.Ordinal)||name=="chest"||name=="neck"||name=="head"
                ||name.StartsWith("left",StringComparison.Ordinal)||name.StartsWith("right",StringComparison.Ordinal);
        }
        public static string ActionName(string raw){
            string n=Bone(raw);
            foreach(string key in new[]{"block1","runandshoot","runningreloadinplace","spartankick","runfast","jumpwitharmsopen","punchcombo"})
                if(n.EndsWith(key,StringComparison.Ordinal))return key;
            return null;
        }
    }

    // Sample the imported upper body over a working locomotion controller. When
    // a controller is culled or missing, restore the clean pose before blending again.
    sealed class StreetMotion
    {
        sealed class Channel {public CleptoActions.Take take;public Transform[] targets;public bool[] legs;}
        readonly Dictionary<string,Channel> layers=new Dictionary<string,Channel>();
        readonly Dictionary<Transform,Quaternion> clean=new Dictionary<Transform,Quaternion>(),last=new Dictionary<Transform,Quaternion>();
        float aimWeight,guardWeight,sprintWeight,step,jumpAge,evadeSide,impact,lean;
        bool inAir;float reload,aimPitch;readonly Transform chest,root;
        public bool Has(string key)=>layers.ContainsKey(key);
        public StreetMotion(GameObject prefab,Transform model,Transform root){
            this.root=root;
            var bones=new Dictionary<string,Transform>();
            foreach(var t in model.GetComponentsInChildren<Transform>(true))bones[CleptoActions.Bone(t.name)]=t;
            if(!bones.TryGetValue("spine2",out var upper))bones.TryGetValue("spine02",out upper);
            chest=upper;
            var bank=Resources.Load<CleptoActions>("PortHuronBakes/CleptoActions");
            if(!bank||bank.actor!=prefab||bank.takes==null)return;
            foreach(var take in bank.takes){
                if(take==null||take.bones==null||take.frames<2||take.rotations==null||take.frames*take.bones.Length!=take.rotations.Length)continue;
                var ch=new Channel{take=take,targets=new Transform[take.bones.Length],legs=new bool[take.bones.Length]};
                int count=0;
                for(int i=0;i<take.bones.Length;i++){
                    string n=take.bones[i];if(!bones.TryGetValue(n,out var t))continue;
                    ch.targets[i]=t;count++;
                    ch.legs[i]=n.Contains("leg")||n.Contains("foot")||n.Contains("toe")||n.Contains("thigh");
                }
                if(count>=6)layers[take.key]=ch;
            }
        }
        public void State(float dt,float speed,bool sprint,bool armed,bool guarding,bool airborne,float reloadPhase,float pitch,float side,float hurt,float kick){
            step=Mathf.Repeat(step+speed*dt/2.5f,1);
            sprintWeight=Mathf.MoveTowards(sprintWeight,sprint?1:0,dt*6);
            aimWeight=Mathf.MoveTowards(aimWeight,armed?1:0,dt*8);
            guardWeight=Mathf.MoveTowards(guardWeight,guarding?1:0,dt*9);
            reload=reloadPhase;aimPitch=pitch;evadeSide=Mathf.Lerp(evadeSide,side,1-Mathf.Exp(-dt*17));
            jumpAge=airborne?jumpAge+dt:0;inAir=airborne;
            impact=hurt;lean=kick;
        }
        void Save(Transform t){if(t&&!clean.ContainsKey(t))clean.Add(t,t.localRotation);}
        void Blend(string key,float progress,float weight,bool full=false){
            if(weight<.002f||!layers.TryGetValue(key,out var ch))return;
            int n=ch.take.frames;
            float frame=Mathf.Clamp01(progress)*(n-1);
            int a=Mathf.Min(n-2,(int)frame);float t=frame-a;
            for(int i=0;i<ch.targets.Length;i++){
                var target=ch.targets[i];if(!target||(!full&&ch.legs[i]))continue;
                Save(target);int offset=i*n+a;
                var q=Quaternion.Slerp(ch.take.rotations[offset],ch.take.rotations[offset+1],t);
                target.localRotation=Quaternion.Slerp(target.localRotation,q,weight);
            }
        }
        public void Restore(){
            foreach(var entry in last)if(entry.Key&&Quaternion.Angle(entry.Value,entry.Key.localRotation)<.05f)entry.Key.localRotation=clean[entry.Key];
            last.Clear();clean.Clear();
        }
        public void Apply(int move,float progress){
            Blend("runfast",step,sprintWeight*.7f,true);
            if(inAir)Blend("jumpwitharmsopen",.26f+Mathf.Clamp01(jumpAge/.57f)*.36f,Mathf.Clamp01(jumpAge*9)*.76f,true);
            if(move<0)Blend("block1",.285f,guardWeight*.82f);
            if(move==3){
                // Right-foot extension of the original 1.4s clip peaks around 0.57s.
                Blend("spartankick",progress,Mathf.Clamp01(Mathf.Min(progress*8,(1-progress)*5)),true);
            }else if(move==2){
                Blend("punchcombo",.36f+progress*.41f,.52f*Mathf.Sin(progress*Mathf.PI));
            }
            Blend("runandshoot",step,aimWeight);
            if(reload>0)Blend("runningreloadinplace",reload,Mathf.Clamp01(Mathf.Min(reload,1-reload)*9));
            if(chest){
                Save(chest);
                chest.rotation=Quaternion.AngleAxis(-evadeSide*16,root.forward)*
                    Quaternion.AngleAxis(aimWeight*Mathf.Clamp(aimPitch,-28,36)*.72f-impact*14-lean*5,root.right)*chest.rotation;
            }
            foreach(var e in clean)last[e.Key]=e.Key.localRotation;
        }
    }
}
