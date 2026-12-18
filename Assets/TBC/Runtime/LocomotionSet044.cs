using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace TBC.Preview
{
    // Local, opt-in clip binding. Never replaces the original controller or source model.
    public sealed class LocomotionSet044 : ScriptableObject
    {
        public const string Slot=LandmarkDetail044.Prefix+"Locomotion";
        public bool enabledForPlayer,nativeRig;
        public GameObject nativeActor;
        public RuntimeAnimatorController nativeController;
        public string[] nativePaths;
        public AnimationClip idle,walk,run;
        public float walkStride=1.55f,runStride=2.6f;
        public static bool ValidClip(AnimationClip c)=>c&&c.humanMotion&&!c.legacy&&c.length>=.3f;
        public static bool ValidNativeClip(AnimationClip c)=>c&&!c.humanMotion&&!c.legacy&&c.length>=.3f;
        public bool Ready=>enabledForPlayer&&(nativeRig?ValidNativeClip(idle)&&ValidNativeClip(walk)&&ValidNativeClip(run):ValidClip(idle)&&ValidClip(walk)&&ValidClip(run))&&idle!=walk&&walk!=run&&idle!=run&&walkStride>=.8f&&walkStride<=3f&&runStride>=1.4f&&runStride<=4f;
        public static bool ValidAvatar(Animator a)=>a&&a.isHuman&&a.avatar&&a.avatar.isValid&&a.runtimeAnimatorController;
        public static bool ValidNativeAnimator(Animator a)=>a&&!a.isHuman&&a.runtimeAnimatorController;
        public bool Compatible(Animator a,GameObject source){
            if(!Ready)return false;
            if(!nativeRig)return ValidAvatar(a);
            if(!ValidNativeAnimator(a)||!source||nativeActor!=source||nativeController!=a.runtimeAnimatorController||nativePaths==null||nativePaths.Length<6)return false;
            foreach(string path in nativePaths)if(string.IsNullOrEmpty(path)||!a.transform.Find(path))return false;
            return true;
        }
    }
    internal sealed class Locomotion044
    {
        readonly Animator animator;
        readonly LocomotionSet044 set;
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        AnimationClipPlayable idle,walk,run;
        float cycle,idleTime,move,fast;
        public Locomotion044(Animator a,GameObject source){animator=a;set=Resources.Load<LocomotionSet044>(LocomotionSet044.Slot);Ready=set&&set.Compatible(a,source);}
        public bool Ready{get;}
        public float Cycle=>cycle;
        AnimationClipPlayable Add(AnimationClip clip,int index){
            var p=AnimationClipPlayable.Create(graph,clip);
            if(set.nativeRig)p.SetApplyFootIK(false);else p.SetApplyFootIK(true);p.SetApplyPlayableIK(false);graph.Connect(p,0,mixer,index);return p;
        }
        public bool Draw(float speed,float dt){
            if(!Ready){Stop();return false;}
            if(!graph.IsValid()){
                graph=PlayableGraph.Create("044 local gait");
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                mixer=AnimationMixerPlayable.Create(graph,3);
                idle=Add(set.idle,0);walk=Add(set.walk,1);run=Add(set.run,2);
                AnimationPlayableOutput.Create(graph,"Local gait",animator).SetSourcePlayable(mixer);
                animator.applyRootMotion=false;graph.Play();
            }
            dt=Mathf.Clamp(dt,0,.075f);speed=Mathf.Clamp(speed,0,6.2f);
            float smoothing=1-Mathf.Exp(-dt*(speed<.1f?9:13));
            move=Mathf.Lerp(move,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,1.5f,speed)),smoothing);
            fast=Mathf.Lerp(fast,Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.85f,5.8f,speed)),smoothing);
            // Ground distance advances the gait cycle instead of input magnitude.
            cycle=Mathf.Repeat(cycle+speed*dt/Mathf.Lerp(set.walkStride,set.runStride,fast),1);
            idleTime=Mathf.Repeat(idleTime+dt,set.idle.length);
            idle.SetTime(idleTime);walk.SetTime(cycle*set.walk.length);run.SetTime(cycle*set.run.length);
            mixer.SetInputWeight(0,1-move);mixer.SetInputWeight(1,move*(1-fast));mixer.SetInputWeight(2,move*fast);
            graph.Evaluate(0);return true;
        }
        public void Stop(){if(graph.IsValid())graph.Destroy();move=fast=cycle=idleTime=0;}
        // Build 046 opt-in only: when the gait restarts after a jump, crouch or strike,
        // begin at the blend matching current speed instead of ramping up from idle.
        // Does nothing while the graph is running; 045.1 never calls it.
        public void Seed(float speed){
            if(!Ready||graph.IsValid()||!PerformanceMath046.Finite(speed))return;
            speed=Mathf.Clamp(speed,0,6.2f);
            move=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,1.5f,speed));
            fast=Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.85f,5.8f,speed));
        }
    }
}
