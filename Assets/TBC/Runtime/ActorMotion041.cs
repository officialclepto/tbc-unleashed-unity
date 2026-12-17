using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace TBC.Preview {
    // Optional retargeted humanoid motion. Existing procedural rig fallback stays in place.
    internal sealed class ActorMotion041 {
        readonly Animator animator;
        PlayableGraph graph;AnimationClipPlayable playable;AnimationPlayableOutput output;
        AnimationClip current;float elapsed;
        public ActorMotion041(Animator a){animator=a;}
        public bool Draw(string name,float dt,bool loop,float phase=-1){
            if(!animator||!animator.isHuman||!animator.avatar||!animator.avatar.isValid)return false;
            var clip=Resources.Load<AnimationClip>("Overdrive041/Motion/"+name);
            if(!clip||!clip.humanMotion)return false;
            if(!graph.IsValid()){
                graph=PlayableGraph.Create("Overdrive retargeted pose");
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                output=AnimationPlayableOutput.Create(graph,"Humanoid",animator);
            }
            if(current!=clip){
                if(playable.IsValid()){output.SetSourcePlayable(Playable.Null);graph.DestroyPlayable(playable);}
                playable=AnimationClipPlayable.Create(graph,clip);playable.SetApplyFootIK(true);
                output.SetSourcePlayable(playable);current=clip;elapsed=0;graph.Play();
            }
            elapsed+=Mathf.Max(0,dt);
            double at=phase>=0?Mathf.Clamp01(phase)*Mathf.Max(.01f,clip.length-.025f):loop?Mathf.Repeat(elapsed,Mathf.Max(.01f,clip.length)):Mathf.Min(elapsed,Mathf.Max(0,clip.length-.025f));
            playable.SetTime(at);graph.Evaluate(0);return true;
        }
        public void Clear(){if(graph.IsValid())graph.Destroy();current=null;}
    }
}
