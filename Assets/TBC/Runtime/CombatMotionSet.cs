using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace TBC.Preview
{
    // The editor importer creates this asset with references to the owner's FBX clips.
    public sealed class CombatMotionSet : ScriptableObject
    {
        public AnimationClip pistolIdle,pistolWalk,pistolRun,pistolCrouch,pistolCrouchWalk,pistolFire;
        public AnimationClip rifleIdle,rifleForward,rifleBackward,rifleLeft,rifleRight,rifleRun,rifleSprint,rifleCrouch,rifleCrouchWalk,rifleCrouchLeft,rifleCrouchRight;
        public AnimationClip rifleJump,rifleFall,rifleLand;
    }

    // A playable layer takes over armed locomotion only; the existing movement/melee controller
    // remains the base layer. Invalid avatar/clip combinations safely leave the old animation active.
    public sealed class CombatMotion : System.IDisposable
    {
        readonly Animator animator;
        readonly CombatMotionSet set;
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        AnimationClipPlayable current,previous;
        AnimationClip selected;
        float blend,weight,fireTime;
        bool live,armed;
        public bool Active=>live&&armed&&selected&&weight>.5f;
        public CombatMotion(Animator target)
        {
            animator=target;set=Resources.Load<CombatMotionSet>("Combat035/MotionSet");
        }
        bool Ready=>set&&animator&&animator.isHuman&&animator.avatar&&animator.avatar.isValid&&animator.runtimeAnimatorController;
        void Create()
        {
            graph=PlayableGraph.Create("TBC armed motion");
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            // Base controller is explicitly retained as an AnimatorControllerPlayable.
            mixer=AnimationMixerPlayable.Create(graph,3);
            var controller=AnimatorControllerPlayable.Create(graph,animator.runtimeAnimatorController);
            graph.Connect(controller,0,mixer,0);mixer.SetInputWeight(0,1);
            var output=AnimationPlayableOutput.Create(graph,"Combat pose",animator);
            output.SetSourcePlayable(mixer);graph.Play();live=true;
        }
        public void Shot(int slot){if(slot==1&&set&&set.pistolFire){fireTime=Mathf.Min(.24f,set.pistolFire.length);if(current.IsValid()&&selected==set.pistolFire)current.SetTime(0);}}
        public void Tick(float dt,bool equipped,int slot,Vector2 move,float speed,bool sprint,bool crouched,bool airborne)
        {
            if(!Ready||PlayerPrefs.GetInt("TBC.Combat.ClipPreview036",0)==0){if(live)Dispose();return;}
            armed=equipped;
            if(!equipped){if(live)Dispose();return;}
            if(!live)Create();
            AnimationClip next;
            bool walking=move.sqrMagnitude>.025f&&speed>.15f;
            if(slot==1)
            {
                next=fireTime>0?set.pistolFire:crouched?(walking?set.pistolCrouchWalk:set.pistolCrouch):
                    walking?(sprint?set.pistolRun:set.pistolWalk):set.pistolIdle;
                fireTime=Mathf.Max(0,fireTime-dt);
            }
            else
            {
                next=airborne?set.rifleFall:crouched?(walking?(Mathf.Abs(move.x)>Mathf.Abs(move.y)?(move.x<0?set.rifleCrouchLeft:set.rifleCrouchRight):set.rifleCrouchWalk):set.rifleCrouch):
                    !walking?set.rifleIdle:sprint?set.rifleSprint:
                    Mathf.Abs(move.x)>Mathf.Abs(move.y)?(move.x<0?set.rifleLeft:set.rifleRight):
                    move.y<-.25f?set.rifleBackward:speed>3.2f?set.rifleRun:set.rifleForward;
            }
            if(!next||!next.humanMotion){Dispose();return;}
            if(selected!=next)
            {
                if(mixer.GetInput(2).IsValid()){graph.Disconnect(mixer,2);if(previous.IsValid())graph.DestroyPlayable(previous);}
                if(current.IsValid()){graph.Disconnect(mixer,1);previous=current;graph.Connect(previous,0,mixer,2);}
                current=AnimationClipPlayable.Create(graph,next);
                current.SetApplyFootIK(true);current.SetApplyPlayableIK(false);graph.Connect(current,0,mixer,1);
                blend=0;selected=next;
            }
            weight=Mathf.MoveTowards(weight,1,dt*10);
            blend=Mathf.MoveTowards(blend,1,dt*12);
            mixer.SetInputWeight(0,1-weight);
            mixer.SetInputWeight(1,weight*(previous.IsValid()?blend:1));
            mixer.SetInputWeight(2,previous.IsValid()?weight*(1-blend):0);
            if(previous.IsValid()&&blend>=1){graph.Disconnect(mixer,2);graph.DestroyPlayable(previous);previous=default;}
        }
        public void Dispose()
        {
            if(graph.IsValid())graph.Destroy();
            live=armed=false;selected=null;current=previous=default;weight=blend=fireTime=0;
        }
    }
}
