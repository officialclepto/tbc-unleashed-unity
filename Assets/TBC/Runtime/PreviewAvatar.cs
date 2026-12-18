using System.Collections.Generic;
using UnityEngine;

namespace TBC.Preview
{
    // Imported, calibrated prefabs take priority. Articulated placeholder only when none is installed.
    public sealed class PreviewAvatar
    {
        public readonly Transform Root;
        readonly Transform visual,leftArm,rightArm,leftElbow,rightElbow,leftLeg,rightLeg,leftKnee,rightKnee,torso;
        readonly Animator animator;
        readonly CombatMotion combat;
        public void CombatState(float dt,bool armed,int slot,Vector2 input,float speed,bool sprint,bool crouch,bool air)=>combat?.Tick(dt,armed,slot,input,speed,sprint,crouch,air);
        public void CombatShot(int slot)=>combat?.Shot(slot);
        public void ReleaseCombat(){perf046?.Reset();foot045?.Reset();motion045?.Reset();locomotion044?.Stop();combat?.Dispose();motion041?.Clear();played041=false;}
        Transform weaponHand;
        public Vector3 WeaponHandPosition=>weaponHand?weaponHand.position:Root.TransformPoint(new Vector3(.27f,1.06f,.31f));
        readonly Animation legacy;
        readonly RigWalkFallback proceduralWalk;
        readonly RigStrikeFallback proceduralStrike;
        readonly StreetMotion street;
        readonly BodyMotion040 bodyMotion;
        readonly Locomotion044 locomotion044;
        readonly FootPlant045 foot045;
        readonly MotionPlayer045 motion045;
        // Build 046: opt-in transition blending, body lean and motion metrics (player only).
        readonly PlayerPerformance046 perf046;
        public string Performance046Status=>perf046!=null?PlayerPerformance046.Status:"046 off";
        int stanceFrame045=-2;bool grounded045,free045;
        float airAge045,landingAge045,low045;
        public void Stance045(bool free,bool grounded,bool crouched,float dt){
            bool contiguous=stanceFrame045==Time.frameCount-1;
            if(!contiguous||!free){airAge045=landingAge045=low045=0;}
            else if(grounded&&!grounded045&&airAge045>.12f)landingAge045=.28f;
            airAge045=free&&!grounded?(contiguous?airAge045:0)+dt:0;
            landingAge045=Mathf.Max(0,landingAge045-dt);
            low045=Mathf.MoveTowards(low045,free&&grounded&&crouched?1:0,dt*5);
            free045=free;grounded045=grounded;stanceFrame045=Time.frameCount;
        }
        int walkFrame044=-1;float walkSpeed044;
        public void WalkState044(bool eligible,float speed){
            walkFrame044=eligible?Time.frameCount:-1;walkSpeed044=speed;
            if(!eligible)locomotion044?.Stop();
        }
        ActorMotion041 motion041;bool gymMotion041,played041,knocked041;float motionDt041;string motionKey041;bool motionLoop041;float motionProgress041=-1;
        public void GymMotion041(bool active){gymMotion041=active;if(!active){motion041?.Clear();played041=false;}}
        bool air0411,airFree0411;float airBank0411,airDive0411,airTime0411,airBlend0411,landing0411;
        public void AirPose0411(bool free,Vector2 steering,float dt){
            Pose(0,dt,false);
            air0411=true;airFree0411=free;landing0411=0;
            airTime0411+=dt;airBank0411=Mathf.Lerp(airBank0411,steering.x,1-Mathf.Exp(-dt*5));
            airDive0411=Mathf.Lerp(airDive0411,steering.y,1-Mathf.Exp(-dt*5));
            airBlend0411=Mathf.Lerp(airBlend0411,free?1:0,1-Mathf.Exp(-dt*3.5f));
        }
        public void EndAir0411(bool landed=false){
            if(air0411&&played041){motion041?.Clear();played041=false;}
            air0411=false;airBlend0411=airBank0411=airDive0411=airTime0411=0;
            bodyMotion?.Restore();visual.localRotation=Quaternion.identity;visual.localPosition=Vector3.zero;
            landing0411=landed?.55f:0;
        }
        void RenderAir0411(){
            float flutter=Mathf.Sin(airTime0411*4.5f)*.07f;
            var tilt=Quaternion.Euler(airBlend0411*(72+airDive0411*13)+(1-airBlend0411)*6,0,-airBank0411*(airFree0411?25:14)+flutter*18);
            visual.localRotation=tilt;
            visual.localPosition=Vector3.up*.91f-tilt*(Vector3.up*.91f);
            if(imported){bodyMotion?.Air(visual,airFree0411,airBank0411,flutter);return;}
            if(!torso)return;
            torso.localRotation=Quaternion.Euler(airFree0411?-7:3,0,0);
            leftArm.localRotation=Quaternion.Euler(0,0,airFree0411?-82:-148);
            rightArm.localRotation=Quaternion.Euler(0,0,airFree0411?82:148);
            leftElbow.localRotation=Quaternion.Euler(-35,0,0);rightElbow.localRotation=Quaternion.Euler(-35,0,0);
            leftLeg.localRotation=Quaternion.Euler(airFree0411?10:-18,0,-12);
            rightLeg.localRotation=Quaternion.Euler(airFree0411?10:-18,0,12);
            leftKnee.localRotation=Quaternion.Euler(35+airBank0411*8,0,0);rightKnee.localRotation=Quaternion.Euler(35-airBank0411*8,0,0);
        }
        float downBlend,poseHurt,poseKick,restrain; bool restrainOfficer;
        public void React(float amount=1)=>poseHurt=Mathf.Max(poseHurt,amount);
        public void Restraint(float fraction,bool officer=false){restrain=Mathf.Clamp01(fraction);restrainOfficer=officer;}
        public bool ProceduralKick=>true;
        int motionMove=-1;float motionPhase;
        public bool KickClip=>street!=null&&street.Has("spartankick");
        public void StreetState(float dt,float speed,bool sprint,bool armed,bool guarding,bool airborne,float reload,float pitch,float side,float hurt,float recoil){
            street?.State(dt,speed,sprint,armed,guarding,airborne,reload,pitch,side,hurt,recoil);
        }
        string legacyIdle,legacyWalk,legacyRun,legacyStrike,playingLegacy;
        readonly Dictionary<string,int> floats=new Dictionary<string,int>();
        readonly Dictionary<string,int> bools=new Dictionary<string,int>();
        readonly bool imported;
        float phase,gait;
        public bool HasImportedModel=>imported;
        public PreviewAvatar(PreviewStage stage,Transform parent,Color shirt,string resource,bool mma=false){
            Root=parent;visual=stage.Group("Visual",Vector3.zero,parent);
            var prefab=Resources.Load<GameObject>(resource);
            if(prefab!=null){
                imported=true;
                var model=Object.Instantiate(prefab,visual);model.transform.localPosition=Vector3.zero;model.transform.localRotation=Quaternion.identity;
                foreach(var c in model.GetComponentsInChildren<Collider>())c.enabled=false;
                if(resource.StartsWith("Overdrive041/Fighters/"))FighterMesh042.HideHelpers(model);
                if(resource=="Characters/Clepto")street=new StreetMotion(prefab,model.transform,Root);
                animator=model.GetComponentInChildren<Animator>();
                if(resource=="Characters/Clepto"){combat=new CombatMotion(animator);locomotion044=new Locomotion044(animator,prefab);motion045=new MotionPlayer045(animator,prefab);foot045=new FootPlant045(animator,Root);perf046=PlayerPerformance046.Create(animator,Root,visual);}
                if(animator&&animator.isHuman&&animator.avatar&&animator.avatar.isValid)weaponHand=animator.GetBoneTransform(HumanBodyBones.RightHand);
                if(!weaponHand)foreach(var bone in model.GetComponentsInChildren<Transform>(true)){string n=bone.name.ToLowerInvariant().Replace("_","").Replace(" ","");if(n.EndsWith("righthand")||n.EndsWith("handr")){weaponHand=bone;break;}}
                if(animator&&animator.runtimeAnimatorController){
                    animator.applyRootMotion=false;animator.updateMode=AnimatorUpdateMode.Normal;
                    foreach(var p in animator.parameters){
                        if(p.type==AnimatorControllerParameterType.Float)floats[p.name]=p.nameHash;
                        if(p.type==AnimatorControllerParameterType.Bool)bools[p.name]=p.nameHash;
                    }
                }
                legacy=model.GetComponentInChildren<Animation>();
                if(legacy&&(!animator||!animator.runtimeAnimatorController)){
                    foreach(AnimationState state in legacy){
                        string n=state.name.ToLowerInvariant();
                        if(legacyIdle==null&&n.Contains("idle"))legacyIdle=state.name;
                        else if(legacyWalk==null&&n.Contains("walk")&&!n.Contains("back"))legacyWalk=state.name;
                        else if(legacyRun==null&&(n.Contains("run")||n.Contains("sprint"))&&!n.Contains("back"))legacyRun=state.name;
                        else if(legacyStrike==null&&(n.Contains("punch")||n.Contains("jab")||n.Contains("attack")))legacyStrike=state.name;
                    }
                }
                // The original officer has only Idle_11, unlike the three civilian GLBs.
                // Identify missing locomotion without changing the owner's working Clepto controller.
                bool animatorMoves=false;
                if(animator&&animator.runtimeAnimatorController&&floats.ContainsKey("Speed")){
                    foreach(var clip in animator.runtimeAnimatorController.animationClips)
                        if(clip&&IsLocomotionClip(clip.name)){animatorMoves=true;break;}
                }
                bool legacyMoves=legacy&&(legacyWalk!=null||legacyRun!=null);
                if(resource!="Characters/Clepto"&&!animatorMoves&&!legacyMoves){
                    proceduralWalk=new RigWalkFallback(model.transform,Root);
                    if(proceduralWalk.Ready)Debug.Log(resource+": using procedural rig walking (no locomotion clip).");
                    else Debug.LogWarning(resource+": no compatible legs found for procedural walk.");
                }
                if(resource.StartsWith("Characters/")||resource.StartsWith("Cast040/")||resource.StartsWith("Overdrive041/Fighters/")){
                    proceduralStrike=new RigStrikeFallback(model.transform,Root);
                    if(proceduralStrike.Ready)Debug.Log(resource+": procedural upper-body strike enabled; existing movement clips preserved.");
                    else Debug.LogWarning(resource+": compatible arm chains not found; using existing strike clips.");
                }
                bodyMotion=new BodyMotion040(visual,Root);return;
            }
            Color skin=new Color(.67f,.46f,.35f),pants=new Color(.06f,.075f,.10f);
            torso=stage.Group("Chest",new Vector3(0,1.04f,0),visual);
            stage.Part("Torso",PrimitiveType.Capsule,new Vector3(0,.25f,0),new Vector3(.44f,.35f,.28f),mma?skin:shirt,false,torso);
            stage.Part("Shoulders",PrimitiveType.Sphere,new Vector3(0,.44f,0),new Vector3(.51f,.23f,.27f),mma?skin:shirt,false,torso);
            stage.Part("Neck",PrimitiveType.Cylinder,new Vector3(0,.53f,0),new Vector3(.11f,.065f,.11f),skin,false,torso);
            stage.Part("Head",PrimitiveType.Sphere,new Vector3(0,.67f,0),new Vector3(.225f,.267f,.22f),skin,false,torso);
            stage.Part("Hair",PrimitiveType.Sphere,new Vector3(0,.76f,-.016f),new Vector3(.233f,.12f,.226f),new Color(.075f,.06f,.045f),false,torso);
            stage.Part("Nose",PrimitiveType.Sphere,new Vector3(0,.66f,.108f),new Vector3(.044f,.065f,.047f),skin,false,torso);
            leftArm=Arm(stage,torso,-.27f,skin,shirt,out var le);leftElbow=le;
            rightArm=Arm(stage,torso,.27f,skin,shirt,out var re);rightElbow=re;weaponHand=re.Find("Hand");
            leftLeg=Leg(stage,visual,-.12f,pants,out var lk);leftKnee=lk;
            rightLeg=Leg(stage,visual,.12f,pants,out var rk);rightKnee=rk;
        }
        static Transform Arm(PreviewStage s,Transform parent,float x,Color skin,Color c,out Transform elbow){
            var a=s.Group("Shoulder",new Vector3(x,.43f,0),parent);
            s.Part("Upper arm sleeve",PrimitiveType.Capsule,new Vector3(0,-.105f,0),new Vector3(.155f,.15f,.15f),c,false,a);
            elbow=s.Group("Elbow",new Vector3(0,-.25f,0),a);
            s.Part("Forearm",PrimitiveType.Capsule,new Vector3(0,-.115f,0),new Vector3(.112f,.13f,.115f),skin,false,elbow);
            s.Part("Hand",PrimitiveType.Sphere,new Vector3(0,-.255f,.012f),new Vector3(.115f,.14f,.10f),skin,false,elbow);
            return a;
        }
        static Transform Leg(PreviewStage s,Transform parent,float x,Color c,out Transform knee){
            var l=s.Group("Hip",new Vector3(x,.94f,0),parent);
            s.Part("Thigh",PrimitiveType.Capsule,new Vector3(0,-.20f,0),new Vector3(.208f,.245f,.212f),c,false,l);
            knee=s.Group("Knee",new Vector3(0,-.43f,0),l);
            s.Part("Shin",PrimitiveType.Capsule,new Vector3(0,-.19f,0),new Vector3(.16f,.23f,.16f),c,false,knee);
            s.Box("Shoe",new Vector3(0,-.43f,.065f),new Vector3(.19f,.125f,.32f),new Color(.81f,.82f,.82f),false,knee);
            return l;
        }
        static bool IsLocomotionClip(string name){string n=name.ToLowerInvariant();return (n.Contains("walk")||n.Contains("run")||n.Contains("sprint"))&&!n.Contains("back");}
        public void Pose(float speed,float delta,bool guard=false,int move=-1,float progress=0,bool knocked=false,float metersPerSecond=-1){
            air0411=false;landing0411=Mathf.Max(0,landing0411-delta*(speed>.3f||move>=0?4:1));
            motionMove=move;motionPhase=progress;motionDt041=delta;knocked041=knocked;
            motionKey041=knocked?(gymMotion041?"Knockout":"Death"):move>=0?(move==3?"Kick":move==2?"Hook":move==1?"Cross":"Jab"):poseHurt>.4f?"Hit":guard?"Guard":speed>.14f?"Walk":"Idle";
            motionLoop041=!knocked&&move<0&&poseHurt<=.4f;motionProgress041=move>=0?progress:-1;
            downBlend=Mathf.MoveTowards(downBlend,knocked?1:0,delta*(knocked?2.05f:5));
            poseHurt=Mathf.MoveTowards(poseHurt,0,delta*3.2f);
            poseKick=move==3&&!KickClip&&!knocked?Mathf.Sin(Mathf.Clamp01(progress)*Mathf.PI):0;
            float fall=Mathf.SmoothStep(0,1,downBlend);
            var collapse=Quaternion.Euler(0,0,88*fall);
            Vector3 fallOffset=Vector3.up*Mathf.Lerp(.88f,.24f,fall)-collapse*(Vector3.up*.88f);
            gait=Mathf.MoveTowards(gait,Mathf.Clamp01(speed),delta*5);
            if(imported){
                visual.localRotation=Quaternion.Slerp(visual.localRotation,collapse*Quaternion.Euler(10*poseHurt+restrain*18,0,0),delta*12);
                visual.localPosition=Vector3.Lerp(visual.localPosition,fallOffset+Vector3.down*(restrain*.28f),delta*12);
                proceduralWalk?.Motion(metersPerSecond>=0?metersPerSecond:speed*3.5f,delta);
                proceduralStrike?.Set(move==3?-1:move,progress,guard&&!knocked);
                int clipMove=proceduralStrike!=null&&proceduralStrike.Ready?-1:move;
                if(animator&&animator.runtimeAnimatorController){SetFloat("Speed",knocked?0:gait);SetBool("Guard",guard);SetFloat("Attack",clipMove);SetFloat("AttackPhase",progress);SetBool("Down",knocked);}
                else if(legacy){
                    string clip=clipMove>=0&&legacyStrike!=null?legacyStrike:gait>.72f?legacyRun??legacyWalk??legacyIdle:gait>.12f?legacyWalk??legacyRun??legacyIdle:legacyIdle??legacyWalk??legacyRun;
                    if(clip!=null&&clip!=playingLegacy){legacy[clip].wrapMode=clip==legacyStrike?WrapMode.Once:WrapMode.Loop;legacy.CrossFade(clip,.12f);playingLegacy=clip;}
                    if(clip!=null)legacy[clip].speed=knocked?0:1;
                }
                return;
            }
            if(!torso)return;
            phase+=delta*Mathf.Lerp(3f,12.5f,gait);
            float gaitWave=Mathf.Sin(phase),opposite=-gaitWave;
            float stepAmplitude=Mathf.Lerp(0,43,gait),bob=Mathf.Abs(gaitWave)*.025f*gait;
            leftLeg.localRotation=Quaternion.Euler(gaitWave*stepAmplitude,0,-1);
            rightLeg.localRotation=Quaternion.Euler(opposite*stepAmplitude,0,1);
            leftKnee.localRotation=Quaternion.Euler(Mathf.Max(0,-gaitWave)*gait*49f,0,0);
            rightKnee.localRotation=Quaternion.Euler(Mathf.Max(0,-opposite)*gait*49f,0,0);
            float guardAngle=guard?-42:-5;
            float snap=move>=0?Mathf.Sin(Mathf.Clamp01(progress)*Mathf.PI):0;
            bool left=move==0||move==2;
            leftArm.localRotation=Quaternion.Euler(guardAngle-gaitWave*gait*32-(left?57*snap:0),left?-13*snap:0,-10);
            rightArm.localRotation=Quaternion.Euler(guardAngle+gaitWave*gait*32-(!left?57*snap:0),!left?13*snap:0,10);
            leftElbow.localRotation=Quaternion.Euler(Mathf.Lerp(guard?-90:-12,-4,left?snap:0),0,0);
            rightElbow.localRotation=Quaternion.Euler(Mathf.Lerp(guard?-90:-12,-4,!left?snap:0),0,0);
            torso.localRotation=Quaternion.Euler(gait*7,(left?-1:1)*snap*23+gaitWave*gait*5,opposite*gait*1.6f);
            if(poseKick>0){rightLeg.localRotation=Quaternion.Euler(-88*poseKick,0,4);rightKnee.localRotation=Quaternion.Euler(32*poseKick,0,0);}
            if(knocked){leftLeg.localRotation=Quaternion.Euler(-20*fall,0,-8);rightLeg.localRotation=Quaternion.Euler(-42*fall,0,12);leftKnee.localRotation=Quaternion.Euler(35*fall,0,0);rightKnee.localRotation=Quaternion.Euler(65*fall,0,0);}
            if(restrain>0){leftLeg.localRotation=Quaternion.Euler(-57*restrain,0,0);rightLeg.localRotation=Quaternion.Euler(-70*restrain,0,0);leftKnee.localRotation=Quaternion.Euler(82*restrain,0,0);rightKnee.localRotation=Quaternion.Euler(92*restrain,0,0);}
            visual.localPosition=fallOffset+Vector3.up*(bob-restrain*.30f);
            visual.localRotation=Quaternion.Slerp(visual.localRotation,collapse*Quaternion.Euler(10*poseHurt+restrain*18,0,0),delta*12);
        }
        public void FitWeapon(Quaternion view,int slot,float reload,float raise,float kick){
            if(combat==null||!combat.Active)proceduralStrike?.FitGrip(view,slot,reload,raise,kick);
        }
        public void LatePose(){
            // 046 runs around the unchanged 045.1 pose pipeline: undo its own blend first,
            // then crossfade/measure after every system has written the final pose.
            perf046?.Begin(walkSpeed044,motionDt041);
            var source=LatePoseSource();
            perf046?.End(source,motionMove>=0&&!knocked041,knocked041,motionDt041);
        }
        MotionSource046 LatePoseSource(){
            foot045?.Restore();motion045?.Restore();
            bodyMotion?.Restore();proceduralStrike?.RestoreGrip();
            street?.Restore();
            bool customWalk=(locomotion044!=null&&locomotion044.Ready)&&walkFrame044==Time.frameCount&&!air0411&&!gymMotion041&&!knocked041&&landing0411<=0&&landingAge045<=0&&low045<=.01f&&motionMove<0&&restrain<=0&&poseHurt<.1f&&downBlend<.05f&&!(combat!=null&&combat.Active);
            if(customWalk){
                if(played041){motion041?.Clear();played041=false;}
                // 046 (opt-in): resume at the speed-matched blend, not from idle, after an interruption.
                if(perf046!=null&&perf046.SeedGait)locomotion044.Seed(walkSpeed044);
                bool drawn=locomotion044.Draw(walkSpeed044,motionDt041);
                if(drawn){
                    // Never substitute 045 for the reliable native gait. The protected
                    // optional leg overlay is evaluated AFTER 044; the arms stay native.
                    if(motion045!=null&&motion045.ReadyGait)motion045.Gait(walkSpeed044,motionDt041,locomotion044.Cycle);
                    visual.localPosition=Vector3.zero;visual.localRotation=perf046!=null?perf046.GaitLean:Quaternion.identity;
                    if(motion045==null||motion045.FootAssist)foot045?.Apply(walkSpeed044,motionDt041);
                    return MotionSource046.NativeGait;
                }
            }
            foot045?.Reset();motion045?.Reset();locomotion044?.Stop();
            if(air0411){
                if(animator){
                    if(motion041==null)motion041=new ActorMotion041(animator);
                    if(motion041.Draw(airFree0411?"Freefall":"Glide",motionDt041,true)){
                        visual.localPosition=Vector3.zero;
                        visual.localRotation=Quaternion.Euler(0,0,-airBank0411*12);
                        played041=true;return MotionSource046.AirClip;
                    }
                }
                if(played041){motion041?.Clear();played041=false;}RenderAir0411();return MotionSource046.AirProcedural;
            }
            if(landing0411>0&&animator&&!(combat!=null&&combat.Active)){
                if(motion041==null)motion041=new ActorMotion041(animator);
                if(motion041.Draw("Land",motionDt041,false,1-landing0411/.55f)){played041=true;return MotionSource046.LandClip;}
            }
            if(landing0411>0){
                if(played041){motion041?.Clear();played041=false;}
                float cushion=Mathf.Sin(Mathf.Clamp01(landing0411/.55f)*Mathf.PI);
                visual.localPosition=Vector3.down*(.18f*cushion);
                visual.localRotation=Quaternion.Euler(12*cushion,0,0);
                if(imported)bodyMotion?.Landing042(cushion);
                else if(torso){
                    leftLeg.localRotation=rightLeg.localRotation=Quaternion.Euler(-25*cushion,0,0);
                    leftKnee.localRotation=rightKnee.localRotation=Quaternion.Euler(50*cushion,0,0);
                }
                return MotionSource046.LandProcedural;
            }
            if((gymMotion041||knocked041||motionMove>=0&&restrain<=0&&!(combat!=null&&combat.Active))&&animator&&!string.IsNullOrEmpty(motionKey041)&&!(motionMove>=0&&motion045!=null&&motion045.Has(motionKey041))){
                if(motion041==null)motion041=new ActorMotion041(animator);
                if(motion041.Draw(motionKey041,motionDt041,motionLoop041,motionProgress041)){
                    visual.localPosition=Vector3.zero;visual.localRotation=Quaternion.identity;played041=true;return MotionSource046.ActionClip;
                }
            }
            if(played041){motion041?.Clear();played041=false;}
            if(combat!=null&&combat.Active)return MotionSource046.ArmedCombat;
            proceduralWalk?.Apply();proceduralStrike?.Apply();street?.Apply(motionMove,motionPhase);bodyMotion?.Apply(downBlend,poseHurt,poseKick,restrain,restrainOfficer);
            // Optional local action layer only on the matching Clepto rig. Gameplay hit timing remains unchanged.
            if(motionMove>=0&&!knocked041&&restrain<=0){
                float envelope=Mathf.SmoothStep(0,1,Mathf.Min(motionPhase/.12f,(1-motionPhase)/.18f));
                motion045?.Action(motionKey041,motionPhase,envelope);
            }else if(free045&&stanceFrame045==Time.frameCount&&!knocked041&&restrain<=0&&poseHurt<.1f){
                if(!grounded045){
                    motion045?.Action("Jump",Mathf.Clamp01(airAge045/.65f),Mathf.Clamp01(airAge045*8));
                }else if(landingAge045>0){
                    float w=Mathf.Sin(Mathf.PI*(1-landingAge045/.28f));
                    if(motion045==null||!motion045.Action("Land",1-landingAge045/.28f,w))bodyMotion?.Landing042(w*.55f);
                    visual.localPosition+=Vector3.down*(w*.065f);
                }else if(low045>.01f){
                    if(motion045==null||!motion045.Action("Crouch",Mathf.Clamp01(low045*.88f),low045))bodyMotion?.Crouch045(low045);
                    visual.localPosition+=Vector3.down*(low045*.12f);
                }
            }
            return MotionSource046.Default;
        }
        void SetFloat(string name,float value){if(floats.TryGetValue(name,out int id))animator.SetFloat(id,value);}
        void SetBool(string name,bool value){if(bools.TryGetValue(name,out int id))animator.SetBool(id,value);}
    }
}
