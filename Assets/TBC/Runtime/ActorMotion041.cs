using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace TBC.Preview {
    internal sealed class ActorMotion041 {
        readonly Animator animator;
        readonly Dictionary<string,AnimationClip> clips=new Dictionary<string,AnimationClip>();
        PlayableGraph graph;AnimationMixerPlayable mixer;AnimationClipPlayable playable,previous;AnimationPlayableOutput output;
        AnimationClip current,prior;float elapsed,priorElapsed,fade;bool priorLoop,currentLoop;
        public ActorMotion041(Animator a){animator=a;}
        public bool Draw(string name,float dt,bool loop,float phase=-1){
            if(!animator||!animator.isHuman||!animator.avatar||!animator.avatar.isValid)return false;
            if(!clips.TryGetValue(name,out var clip)){clip=Resources.Load<AnimationClip>("Overdrive041/Motion/"+name);clips[name]=clip;}
            if(!clip||!clip.humanMotion)return false;
            if(!graph.IsValid()){
                graph=PlayableGraph.Create("Overdrive retargeted pose");
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                mixer=AnimationMixerPlayable.Create(graph,2);
                output=AnimationPlayableOutput.Create(graph,"Humanoid",animator);output.SetSourcePlayable(mixer);
                graph.Play();
            }
            if(current!=clip){
                if(previous.IsValid()){graph.Disconnect(mixer,0);graph.DestroyPlayable(previous);}
                if(playable.IsValid()){
                    graph.Disconnect(mixer,1);previous=playable;prior=current;priorElapsed=elapsed;priorLoop=currentLoop;
                    graph.Connect(previous,0,mixer,0);
                }
                playable=AnimationClipPlayable.Create(graph,clip);playable.SetApplyFootIK(name!="Freefall"&&name!="Glide");
                graph.Connect(playable,0,mixer,1);current=clip;elapsed=0;fade=previous.IsValid()&&loop&&priorLoop?.18f:0;
            }
            currentLoop=loop;dt=Mathf.Max(0,dt);elapsed+=dt;
            double at=phase>=0?Mathf.Clamp01(phase)*Mathf.Max(.01f,clip.length-.025f):loop?Mathf.Repeat(elapsed,Mathf.Max(.01f,clip.length)):Mathf.Min(elapsed,Mathf.Max(0,clip.length-.025f));
            playable.SetTime(at);
            fade=Mathf.Max(0,fade-dt);float w=fade/.18f;
            if(previous.IsValid()&&prior){priorElapsed+=dt;previous.SetTime(priorLoop?Mathf.Repeat(priorElapsed,Mathf.Max(.01f,prior.length)):Mathf.Min(priorElapsed,prior.length));}
            mixer.SetInputWeight(0,w);mixer.SetInputWeight(1,1-w);graph.Evaluate(0);
            if(fade<=0&&previous.IsValid()){graph.Disconnect(mixer,0);graph.DestroyPlayable(previous);previous=default;prior=null;}
            return true;
        }
        public void Clear(){if(graph.IsValid())graph.Destroy();current=prior=null;playable=previous=default;fade=0;}
    }
}
