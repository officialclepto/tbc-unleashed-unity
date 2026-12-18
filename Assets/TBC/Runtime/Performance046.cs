using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine.InputSystem;
#endif

namespace TBC.Preview
{
    // Build 046 Character Performance settings. A local, opt-in Resources slot.
    // No asset (or enabledForPlayer off) means the player moves exactly like 045.1.
    public sealed class Performance046 : ScriptableObject
    {
        public const string Slot=LandmarkDetail044.Prefix+"Performance046";
        public bool enabledForPlayer;
        public bool transitions=true,lean=true;
        public float blendSeconds=.16f;
        public float maxTurnLean=6f;
        public float maxPitch=4.5f;
        public float settle=.6f;
        public float recordSeconds=60f;
        public void Sanitize(){
            blendSeconds=PerformanceMath046.Clamp(PerformanceMath046.Finite(blendSeconds)?blendSeconds:.16f,.06f,.3f);
            maxTurnLean=PerformanceMath046.Clamp(PerformanceMath046.Finite(maxTurnLean)?maxTurnLean:6f,0,12f);
            maxPitch=PerformanceMath046.Clamp(PerformanceMath046.Finite(maxPitch)?maxPitch:4.5f,0,8f);
            settle=PerformanceMath046.Clamp01(PerformanceMath046.Finite(settle)?settle:.6f);
            recordSeconds=PerformanceMath046.Clamp(PerformanceMath046.Finite(recordSeconds)?recordSeconds:60f,10f,120f);
        }
    }

    // Motion sources drawn by PreviewAvatar.LatePose. A change of source is a transition.
    public enum MotionSource046 {None=0,NativeGait=1,AirClip=2,AirProcedural=3,LandClip=4,LandProcedural=5,ActionClip=6,ArmedCombat=7,Default=8}

    // Freezes the last rendered pose and crossfades out of it when the motion source
    // changes (pose-freeze transition). Native clips stay authoritative: this only
    // blends between two poses of the same rig, writes after every other system,
    // and restores untouched bones next frame. It also measures per-frame pops.
    internal sealed class PosePass046
    {
        readonly Transform[] bones;
        readonly Quaternion[] last,carry,written,before;
        readonly bool[] wrote;
        readonly Transform visual;
        Quaternion visualLastRot,visualCarryRot,visualWrittenRot,visualBeforeRot;
        Vector3 visualLastPos,visualCarryPos,visualWrittenPos,visualBeforePos;
        bool visualWrote,sampled;
        int source=-1;float age=99,duration;
        public int BoneCount=>bones.Length;
        public int Transitions{get;private set;}
        public bool Blending=>age<duration;
        public PosePass046(Animator a,Transform visual){
            this.visual=visual;
            var set=new List<Transform>();var seen=new HashSet<Transform>();
            foreach(var r in a.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
                if(r.bones==null)continue;
                foreach(var b in r.bones)if(b&&b!=a.transform&&b.IsChildOf(a.transform)&&seen.Add(b)&&set.Count<128)set.Add(b);
            }
            bones=set.ToArray();
            last=new Quaternion[bones.Length];carry=new Quaternion[bones.Length];
            written=new Quaternion[bones.Length];before=new Quaternion[bones.Length];wrote=new bool[bones.Length];
        }
        public void Restore(){
            for(int i=0;i<bones.Length;i++){
                if(wrote[i]&&bones[i]&&Quaternion.Angle(bones[i].localRotation,written[i])<.05f)bones[i].localRotation=before[i];
                wrote[i]=false;
            }
            if(visualWrote&&visual&&Quaternion.Angle(visual.localRotation,visualWrittenRot)<.05f&&(visual.localPosition-visualWrittenPos).sqrMagnitude<1e-6f){
                visual.localRotation=visualBeforeRot;visual.localPosition=visualBeforePos;
            }
            visualWrote=false;
        }
        public void Reset(){Restore();sampled=false;source=-1;age=99;duration=0;}
        // Call after every motion system has written this frame's pose.
        // Returns the largest single-bone rotation change since last frame.
        public float Apply(int src,float dt,float seconds){
            dt=Mathf.Clamp(dt,0,.1f);
            if(sampled&&source>=0&&src!=source){
                Transitions++;
                if(seconds>0){
                    Array.Copy(last,carry,last.Length);
                    visualCarryRot=visualLastRot;visualCarryPos=visualLastPos;
                    age=0;duration=seconds;
                }else{age=99;duration=0;}
            }
            source=src;
            float w=age<duration?PerformanceMath046.CarryWeight(age,duration):0;
            float maxDelta=0;
            for(int i=0;i<bones.Length;i++){
                var b=bones[i];if(!b)continue;
                if(w>0){
                    var target=b.localRotation;before[i]=target;
                    var q=Quaternion.Slerp(target,carry[i],w);
                    if(float.IsNaN(q.x)||float.IsNaN(q.w))q=target;
                    b.localRotation=q;written[i]=q;wrote[i]=true;
                }
                var final=b.localRotation;
                if(sampled){float d=Quaternion.Angle(last[i],final);if(d>maxDelta)maxDelta=d;}
                last[i]=final;
            }
            if(visual){
                if(w>0){
                    visualBeforeRot=visual.localRotation;visualBeforePos=visual.localPosition;
                    visual.localRotation=Quaternion.Slerp(visualBeforeRot,visualCarryRot,w);
                    visual.localPosition=Vector3.Lerp(visualBeforePos,visualCarryPos,w);
                    visualWrittenRot=visual.localRotation;visualWrittenPos=visual.localPosition;visualWrote=true;
                }
                visualLastRot=visual.localRotation;visualLastPos=visual.localPosition;
            }
            sampled=true;age+=dt;
            return maxDelta;
        }
    }

    // Movement metrics for a timed recording: the evidence for a before/after comparison.
    internal sealed class MotionRecorder046
    {
        public float Time,Distance,MaxSpeed,MaxYawRate,MaxRoll,MaxPitch,Slip;
        public int Frames,Transitions,Pops;
        public readonly float[] SourceTime=new float[9];
        public bool LayersOn;
        public float Limit=60f;
        public bool Done=>Time>=Limit;
        public string Report(string reason){
            var s=new StringBuilder();
            s.AppendLine("Twin Bridge City: Unleashed - Build 046 motion report");
            s.AppendLine("Recorded: "+DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")+" ("+reason+")");
            s.AppendLine("046 layers: "+(LayersOn?"ON":"OFF (045.1 baseline)"));
            s.AppendLine("Duration: "+Time.ToString("0.0")+" s, "+Frames+" frames, avg "+(Frames/Mathf.Max(.001f,Time)).ToString("0")+" FPS");
            s.AppendLine("Distance: "+Distance.ToString("0.0")+" m, avg speed "+(Distance/Mathf.Max(.001f,Time)).ToString("0.00")+" m/s, max "+MaxSpeed.ToString("0.00")+" m/s");
            s.AppendLine("Max turn rate: "+MaxYawRate.ToString("0")+" deg/s");
            s.AppendLine("Max body lean: roll "+MaxRoll.ToString("0.0")+" deg, pitch "+MaxPitch.ToString("0.0")+" deg");
            s.AppendLine("Motion source switches: "+Transitions);
            s.AppendLine("Pops (bone faster than 1500 deg/s outside strikes): "+Pops);
            s.AppendLine("Support-foot slip: "+(Slip*100).ToString("0.0")+" cm per meter traveled (lower is better)");
            string[] names={"none","native gait","air clip","air procedural","landing clip","landing procedural","action clip","armed combat","default"};
            s.Append("Time per source:");
            for(int i=1;i<SourceTime.Length;i++)if(SourceTime[i]>0)s.Append(" "+names[i]+" "+SourceTime[i].ToString("0.0")+"s;");
            s.AppendLine();
            s.AppendLine("Compare one recording with 046 ON against one with 046 OFF over the same route.");
            return s.ToString();
        }
    }

    // Player-only driver. Owns the 046 transition pass, body lean and recorder.
    public sealed class PlayerPerformance046
    {
        // Live A/B: true forces 045.1 motion while keeping measurement running.
        public static bool Bypass;
        public static string Status="046 inactive (no Performance046 settings found).";
        public static string LastReport="";
        static bool recordRequest,stopRequest;
        public static void RequestRecord(){recordRequest=true;}
        public static void RequestStop(){stopRequest=true;}
        public static bool Recording{get;private set;}

        readonly Performance046 settings;
        readonly Transform root,visual,leftFoot,rightFoot;
        readonly PosePass046 pose;
        MotionRecorder046 recorder;
        int lastFrame=-10;bool haveYaw,havePos;
        float lastYaw,yawRate,speedSmooth,accel,roll,pitch,pitchVelocity,speed;
        Vector3 lastPos,lastSupport;int lastSupportSide=-1;
        public static PlayerPerformance046 Create(Animator a,Transform root,Transform visual){
            if(!a||!root||!visual)return null;
            var s=Resources.Load<Performance046>(Performance046.Slot);
            if(!s)return null;
            s.Sanitize();
            return new PlayerPerformance046(s,a,root,visual);
        }
        PlayerPerformance046(Performance046 s,Animator a,Transform root,Transform visual){
            settings=s;this.root=root;this.visual=visual;
            pose=new PosePass046(a,visual);
            foreach(var t in a.GetComponentsInChildren<Transform>(true)){
                string n=CleptoActions.Bone(t.name);
                if(!leftFoot&&n=="leftfoot")leftFoot=t;
                if(!rightFoot&&n=="rightfoot")rightFoot=t;
            }
            Status="046 ready: "+pose.BoneCount+" bones tracked, layers "+(On?"ON":"OFF")+".";
        }
        public bool On=>!Bypass&&settings.enabledForPlayer;
        public bool Transitions=>On&&settings.transitions;
        public bool SeedGait=>Transitions;
        public int TrackedBones=>pose.BoneCount;
        public Quaternion GaitLean=>On&&settings.lean?Quaternion.Euler(pitch,0,-roll):Quaternion.identity;

        public void Reset(){pose.Reset();roll=pitch=pitchVelocity=accel=speedSmooth=yawRate=0;haveYaw=false;lastSupportSide=-1;}

        // Start of PreviewAvatar.LatePose: undo last frame's blend, update body dynamics.
        public void Begin(float groundSpeed,float dt){
            int frame=UnityEngine.Time.frameCount;
            bool contiguous=frame==lastFrame+1;lastFrame=frame;
            if(!contiguous||(havePos&&(root.position-lastPos).sqrMagnitude>4f))Reset();
            lastPos=root.position;havePos=true;
            pose.Restore();
            HotKeys();
            dt=Mathf.Clamp(dt,0,.1f);
            speed=PerformanceMath046.Finite(groundSpeed)?Mathf.Clamp(groundSpeed,0,12f):0;
            if(dt<=0)return;
            float yaw=root.eulerAngles.y;
            float rate=haveYaw?PerformanceMath046.DeltaAngle(lastYaw,yaw)/dt:0;
            lastYaw=yaw;haveYaw=true;
            yawRate=PerformanceMath046.Damp(yawRate,rate,14f,dt);
            float previous=speedSmooth;
            speedSmooth=PerformanceMath046.Damp(speedSmooth,speed,10f,dt);
            accel=PerformanceMath046.Damp(accel,PerformanceMath046.Clamp((speedSmooth-previous)/dt,-25f,25f),8f,dt);
            bool lean=On&&settings.lean;
            float rollTarget=lean?PerformanceMath046.TurnLean(yawRate,speedSmooth,settings.maxTurnLean):0;
            roll=PerformanceMath046.Damp(roll,rollTarget,9f,dt);
            float runBlend=PerformanceMath046.Clamp01((speedSmooth-2.85f)/(5.8f-2.85f));
            float pitchTarget=lean?PerformanceMath046.PitchTarget(accel,settings.maxPitch,runBlend):0;
            PerformanceMath046.Spring(ref pitch,ref pitchVelocity,pitchTarget,2.2f,Mathf.Lerp(1f,.45f,settings.settle),dt);
            float limit=settings.maxPitch*1.4f;
            if(pitch>limit||pitch<-limit){pitch=Mathf.Clamp(pitch,-limit,limit);pitchVelocity=0;}
        }

        // End of PreviewAvatar.LatePose, after every motion system and foot correction.
        public void End(MotionSource046 source,bool strikeEntry,bool knocked,float dt){
            dt=Mathf.Clamp(dt,0,.1f);
            float seconds=Transitions?PerformanceMath046.BlendSeconds(settings.blendSeconds,strikeEntry,knocked):0;
            int before=pose.Transitions;
            float maxDelta=pose.Apply((int)source,dt,seconds);
            if(recorder!=null)Record(source,strikeEntry||source==MotionSource046.ActionClip||source==MotionSource046.ArmedCombat,pose.Transitions-before,maxDelta,dt);
            if(!Recording)Status="046 "+(On?"ON":"OFF (045.1 motion)")+" | source "+source+" | lean "+roll.ToString("0.0")+"/"+pitch.ToString("0.0")+" deg"+(pose.Blending?" | blending":"");
        }

        void Record(MotionSource046 source,bool strike,int switches,float maxDelta,float dt){
            var r=recorder;
            if(dt<=0)return;
            r.Frames++;r.Time+=dt;r.Transitions+=switches;
            int s=(int)source;if(s>=0&&s<r.SourceTime.Length)r.SourceTime[s]+=dt;
            float step=speed*dt;r.Distance+=step;r.MaxSpeed=Mathf.Max(r.MaxSpeed,speed);
            r.MaxYawRate=Mathf.Max(r.MaxYawRate,Mathf.Abs(yawRate));
            var lean=GaitLean.eulerAngles;
            r.MaxRoll=Mathf.Max(r.MaxRoll,Mathf.Abs(Mathf.DeltaAngle(0,lean.z)));
            r.MaxPitch=Mathf.Max(r.MaxPitch,Mathf.Abs(Mathf.DeltaAngle(0,lean.x)));
            if(!strike&&PerformanceMath046.IsPop(maxDelta,dt))r.Pops++;
            if(leftFoot&&rightFoot&&source==MotionSource046.NativeGait){
                int side=leftFoot.position.y<=rightFoot.position.y?0:1;
                var foot=side==0?leftFoot.position:rightFoot.position;
                if(foot.y-root.position.y<.12f&&side==lastSupportSide){
                    var slide=foot-lastSupport;slide.y=0;r.Slip+=slide.magnitude;
                }
                lastSupportSide=foot.y-root.position.y<.12f?side:-1;lastSupport=foot;
            }else lastSupportSide=-1;
            Status="Recording 046 metrics: "+r.Time.ToString("0")+" / "+r.Limit.ToString("0")+" s";
            if(r.Done)Finish("time limit");
        }

        void HotKeys(){
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var k=Keyboard.current;
            if(k!=null&&k.f6Key.wasPressedThisFrame){Bypass=!Bypass;Debug.Log("Build 046: "+(Bypass?"A/B -> 045.1 motion (046 layers bypassed).":"A/B -> 046 layers active."));}
            if(k!=null&&k.f7Key.wasPressedThisFrame){if(Recording)stopRequest=true;else recordRequest=true;}
#endif
            if(stopRequest){stopRequest=false;recordRequest=false;if(recorder!=null)Finish("stopped");}
            if(recordRequest){
                recordRequest=false;
                recorder=new MotionRecorder046{LayersOn=On,Limit=settings.recordSeconds};
                lastSupportSide=-1;Recording=true;
                Debug.Log("Build 046: recording motion metrics for "+settings.recordSeconds.ToString("0")+" s ("+(On?"046 ON":"045.1 baseline")+"). Press F7 to stop early.");
            }
        }

        void Finish(string reason){
            if(recorder==null)return;
            var r=recorder;recorder=null;Recording=false;
            r.Slip=r.Slip/Mathf.Max(1f,r.Distance);
            LastReport=r.Report(reason);
            string path="";
            try{
                string dir=Path.Combine(Application.persistentDataPath,"TBC046");
                Directory.CreateDirectory(dir);
                path=Path.Combine(dir,"motion-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+(r.LayersOn?"-046on":"-046off")+".txt");
                File.WriteAllText(path,LastReport);
            }catch(Exception e){Debug.LogWarning("Build 046: could not save motion report ("+e.Message+").");path="";}
            try{GUIUtility.systemCopyBuffer=LastReport;}catch(Exception){}
            Status="046 report saved"+(path.Length>0?" to "+path:"")+" and copied to clipboard.";
            Debug.Log("Build 046 motion report"+(path.Length>0?" saved to "+path:"")+"\n"+LastReport);
        }
    }
}
