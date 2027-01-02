using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

namespace TBC.Preview.Editor
{
    // Uses only a temporary transform hierarchy in a preview scene. Original Meshy
    // assets, source motions, controller and prefab are never retargeted in place.
    public sealed class MotionStudio045 : EditorWindow
    {
        static string PathName=>"Assets/TBC/Resources/"+MotionBank045.Slot+".asset";
        AnimationClip idle,walk,run,action;
        int actionIndex;
        float walkStride=1.55f,runStride=2.6f;
        bool tryTPose;
        string status="Find gait suggestions, then bake a local candidate. Nothing is enabled automatically.";
        Vector2 scroll;
        static readonly string[] Actions={"Jab","Cross","Hook","Kick","Crouch","Jump","Land"};
        [MenuItem("TBC Tools/Assets/045 Motion Studio")]
        static void Open()=>GetWindow<MotionStudio045>("045 Motion Studio");
        static GameObject Player()=>Resources.Load<GameObject>("Characters/Clepto");
        static MotionBank045 Bank()=>AssetDatabase.LoadAssetAtPath<MotionBank045>(PathName);
        void OnEnable(){var b=Bank();if(b){walkStride=b.walkStride;runStride=b.runStride;}}
        static bool ClipOK(AnimationClip c)=>c&&c.humanMotion&&!c.legacy&&c.length>=.3f&&c.length<=8f&&!c.name.ToLowerInvariant().Contains("preview");
        static bool Forward(string n){
            foreach(string stop in new[]{"back","left","right","strafe","turn","crouch","combat","fight","shoot","start","stop","jump","aim","attack","reload"})
                if(n.Contains(stop))return false;
            return true;
        }
        static string Canon(string s)=>new string(CleptoActions.Bone(s).Where(char.IsLetterOrDigit).ToArray());
        void Suggest(){
            var candidates=new List<AnimationClip>();var scanned=new HashSet<string>();
            foreach(string filter in new[]{"t:AnimationClip","t:Model"})foreach(string guid in AssetDatabase.FindAssets(filter)){
                string path=AssetDatabase.GUIDToAssetPath(guid),n=path.ToLowerInvariant();
                if(!(n.Contains("kevin iglesias")||n.Contains("human basic motions")||n.Contains("humanbasicmotions"))||!scanned.Add(path))continue;
                foreach(var item in AssetDatabase.LoadAllAssetsAtPath(path))if(item is AnimationClip c&&ClipOK(c)&&Forward(c.name.ToLowerInvariant()))candidates.Add(c);
            }
            AnimationClip Pick(string key)=>candidates.Where(c=>c.name.ToLowerInvariant().Contains(key)).OrderByDescending(c=>{
                var n=c.name.ToLowerInvariant();return (n.Contains("forward")?8:0)+(n.Contains("humanm")?4:0)+(c.isLooping?2:0)+(n.Contains("inplace")?1:0);
            }).ThenBy(c=>c.name).FirstOrDefault();
            idle=Pick("idle");walk=Pick("walk");run=Pick("run")??Pick("jog");status=candidates.Count+" humanoid candidates. Preview and choose the actual looping forward clips. Gait is not enabled.";
        }
        void OnGUI(){
            scroll=EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.HelpBox("045.1 protects the original 044 pose: optional samples can affect six leg joints only while moving. Idle, hips, spine and arms stay native. Existing banks need explicit re-approval; no source asset is edited.",MessageType.Info);
            var actor=Player();var animator=actor?actor.GetComponentInChildren<Animator>(true):null;
            var bank=Bank();bool compatible=bank&&bank.Matches(actor,animator);
            EditorGUILayout.LabelField("Clepto source",animator?animator.name:"Missing Animator");
            using(new EditorGUI.DisabledScope(!animator||EditorApplication.isPlayingOrWillChangePlaymode)){
                if(GUILayout.Button("Find humanoid gait suggestions"))Suggest();
                idle=(AnimationClip)EditorGUILayout.ObjectField("Idle",idle,typeof(AnimationClip),false);
                walk=(AnimationClip)EditorGUILayout.ObjectField("Walk forward",walk,typeof(AnimationClip),false);
                run=(AnimationClip)EditorGUILayout.ObjectField("Run forward",run,typeof(AnimationClip),false);
                EditorGUILayout.HelpBox("Stride length and phase follow the enabled 044 native gait. Adjust cycles in 044 Locomotion Lab.",MessageType.None);
                tryTPose=EditorGUILayout.ToggleLeft("Try temporary T-pose alignment if needed",tryTPose);
                if(GUILayout.Button("Check temporary humanoid mapping"))Run(()=>{using(var rig=new TemporaryRig(animator,tryTPose))status="Valid temporary human avatar. Mapped "+rig.Joints.Length+" joints. Original avatar unchanged.";});
                using(new EditorGUI.DisabledScope(!ClipOK(idle)||!ClipOK(walk)||!ClipOK(run)||idle==walk||walk==run||idle==run)){
                    if(GUILayout.Button("Bake gait candidate (does not enable)"))Run(()=>{
                        if(!EditorUtility.DisplayDialog("Bake three new gait samples?","Use forward, looping, in-place humanoid clips only. This replaces only the 045 gait candidate. Only leg rotations may be blended into 044 movement.","Bake","Cancel"))return;
                        MotionBank045.Take[] takes;
                        using(var rig=new TemporaryRig(animator,tryTPose))takes=new[]{rig.Bake("Idle",idle),rig.Bake("Walk",walk),rig.Bake("Run",run)};
                        Store(actor,animator,takes,true);
                    });
                }
                EditorGUILayout.Space(8);
                EditorGUILayout.LabelField("Optional action motion",EditorStyles.boldLabel);
                actionIndex=EditorGUILayout.Popup("Game action",actionIndex,Actions);
                action=(AnimationClip)EditorGUILayout.ObjectField("Humanoid source clip",action,typeof(AnimationClip),false);
                EditorGUILayout.HelpBox("Full-body action samples are blocked on generic rigs after the 045 arm-pose issue; original combat animations remain active. Humanoid rigs may opt in after visual testing.",MessageType.None);
                using(new EditorGUI.DisabledScope(!animator||!animator.isHuman||!ClipOK(action))){
                    if(GUILayout.Button("Bake selected action candidate"))Run(()=>{
                        if(!EditorUtility.DisplayDialog("Bake action?","Only the selected 045 action sample will be replaced. It stays disabled until activated.","Bake","Cancel"))return;
                        MotionBank045.Take take;
                        using(var rig=new TemporaryRig(animator,tryTPose))take=rig.Bake(Actions[actionIndex],action);
                        Store(actor,animator,new[]{take},false);
                    });
                }
                bank=Bank();compatible=bank&&bank.Matches(actor,animator);
                if(animator){
                    bool assist=!compatible||bank.footAssist;
                    bool change=EditorGUILayout.ToggleLeft("Generic foot contact assist",assist);
                    if(change!=assist)Run(()=>{
                        var local=Bank();
                        if(local&&!local.Matches(actor,animator))throw new InvalidOperationException("Existing bank belongs to another rig.");
                        if(!local){Directory.CreateDirectory(Path.GetDirectoryName(PathName));AssetDatabase.Refresh();local=CreateInstance<MotionBank045>();local.actor=actor;local.controller=animator.runtimeAnimatorController;AssetDatabase.CreateAsset(local,PathName);}
                        local.footAssist=change;Save(local);status="Foot assist setting saved for next Play/export.";
                    });
                }
                if(compatible){
                    EditorGUILayout.LabelField("Baked slots",string.Join(", ",bank.takes.Where(t=>t!=null&&t.Valid).Select(t=>t.key)),EditorStyles.wordWrappedLabel);
                    var native=Resources.Load<LocomotionSet044>(LocomotionSet044.Slot);
                    bool nativeReady=native&&native.Compatible(animator,actor);
                    bool gaitReady=new[]{"Walk","Run"}.All(k=>bank.takes.Any(t=>t!=null&&t.key==k&&MotionBank045.SafeLegIndices(t)!=null));
                    bool gaitActive=bank.gaitEnabled&&bank.gaitSafetyRevision==MotionBank045.ProtectedGaitRevision;
                    bool actionsReady=animator&&animator.isHuman&&bank.takes.Any(t=>t!=null&&t.Valid&&Actions.Contains(t.key));
                    if(!nativeReady)EditorGUILayout.HelpBox("Enable the working native clips in 044 Locomotion Lab before enabling the protected 045 leg layer.",MessageType.Warning);
                    if(bank.gaitEnabled&&!gaitActive)EditorGUILayout.HelpBox("The old full-body gait is blocked. Re-enable to approve leg-only mode; no rebake is needed.",MessageType.Info);
                    using(new EditorGUI.DisabledScope(!gaitActive&&(!gaitReady||!nativeReady))){
                        if(GUILayout.Button(gaitActive?"Disable 045 gait — return to 044":"Enable protected 045 leg gait")){
                            bank.gaitEnabled=!gaitActive;bank.gaitSafetyRevision=MotionBank045.ProtectedGaitRevision;Save(bank);status=bank.gaitEnabled?"Protected 045 leg layer enabled. Arms, hips and idle remain 044. Large mismatches use 044 unchanged.":"044 gait restored for next Play.";
                        }
                    }
                    using(new EditorGUI.DisabledScope(!actionsReady)){
                        if(GUILayout.Button(bank.actionsEnabled?"Disable 045 action samples":"Enable 045 action samples for next Play")){bank.actionsEnabled=!bank.actionsEnabled;Save(bank);status="Action selection saved; test each action before export.";}
                    }
                }
                if(GUILayout.Button("Copy rig diagnostics"))Run(()=>{
                    string report=animator.name+" | original humanoid="+animator.isHuman+" | avatar="+(animator.avatar?animator.avatar.name:"none")+"\n";
                    var bones=new HashSet<string>();foreach(var skin in animator.GetComponentsInChildren<SkinnedMeshRenderer>(true))foreach(var b in skin.bones)if(b)bones.Add(b.name);
                    report+=string.Join(", ",bones.OrderBy(b=>b));EditorGUIUtility.systemCopyBuffer=report;Debug.Log(report);status="Rig diagnostics copied to clipboard.";
                });
            }
            EditorGUILayout.HelpBox(status,MessageType.None);
            EditorGUILayout.EndScrollView();
        }
        void Run(Action operation){try{operation();}catch(Exception e){status="No source asset changed: "+e.Message;Debug.LogWarning("045 Motion Studio: "+e.Message);}finally{EditorUtility.ClearProgressBar();}}
        static void Save(MotionBank045 b){EditorUtility.SetDirty(b);AssetDatabase.SaveAssets();}
        void Store(GameObject actor,Animator a,MotionBank045.Take[] additions,bool gait){
            var bank=Bank();
            if(bank&&!bank.Matches(actor,a))throw new InvalidOperationException("Existing 045 bank belongs to a different rig/controller. Preserve that file separately before creating a new bank.");
            if(!bank){Directory.CreateDirectory(Path.GetDirectoryName(PathName));AssetDatabase.Refresh();bank=CreateInstance<MotionBank045>();bank.actor=actor;bank.controller=a.runtimeAnimatorController;AssetDatabase.CreateAsset(bank,PathName);}
            var keys=new HashSet<string>(additions.Select(t=>t.key));
            var merged=bank.takes.Where(t=>t!=null&&!keys.Contains(t.key)).Concat(additions).ToArray();
            bank.takes=merged;
            if(gait){bank.gaitEnabled=false;bank.gaitSafetyRevision=0;bank.walkStride=walkStride;bank.runStride=runStride;}else bank.actionsEnabled=false;
            Save(bank);status="Candidate baked: "+string.Join(", ",additions.Select(t=>t.key))+". Review in Play after enabling. Source and 044 clips unchanged.";
        }
        sealed class TemporaryRig : IDisposable
        {
            readonly Scene scene;
            readonly GameObject root;
            readonly Animator animator;
            Avatar avatar;
            readonly Dictionary<HumanBodyBones,Transform> mapped=new Dictionary<HumanBodyBones,Transform>();
            public Transform[] Joints{get;private set;}
            string[] paths;
            Vector3[] basePos,baseScale;Quaternion[] baseRot;
            public TemporaryRig(Animator source,bool align){
                scene=EditorSceneManager.NewPreviewScene();
                try{
                    if(!source)throw new InvalidOperationException("No source Animator.");
                    root=new GameObject(source.name);SceneManager.MoveGameObjectToScene(root,scene);
                    // Copy just skinned bones and their ancestors, no renderer, gameplay component or source Animator.
                    var included=new HashSet<Transform>();included.Add(source.transform);
                    var skinned=new HashSet<Transform>();
                    foreach(var skin in source.GetComponentsInChildren<SkinnedMeshRenderer>(true))foreach(var b in skin.bones){
                        if(!b||!b.IsChildOf(source.transform))continue;
                        skinned.Add(b);for(var p=b;p&&p!=source.transform;p=p.parent)included.Add(p);
                    }
                    if(skinned.Count<15||included.Count>512)throw new InvalidOperationException("Missing or unusually large skinned skeleton.");
                    var copies=new Dictionary<Transform,Transform>{{source.transform,root.transform}};
                    void Copy(Transform from,Transform to){
                        foreach(Transform child in from){
                            if(!included.Contains(child))continue;
                            var copy=new GameObject(child.name).transform;copy.SetParent(to,false);
                            copy.localPosition=child.localPosition;copy.localRotation=child.localRotation;copy.localScale=child.localScale;
                            copies[child]=copy;Copy(child,copy);
                        }
                    }
                    Copy(source.transform,root.transform);
                    var all=copies.Values.ToArray();
                    if(all.GroupBy(t=>t.name).Any(g=>g.Count()>1))throw new InvalidOperationException("Duplicate skeleton names; use rig diagnostics for manual mapping.");
                    Transform Find(params string[] names){
                        foreach(string name in names){
                            var exact=skinned.Where(b=>Canon(b.name)==Canon(name)).ToArray();
                            if(exact.Length==1)return copies[exact[0]];
                            if(exact.Length>1)continue;
                            var suffix=skinned.Where(b=>Canon(b.name).EndsWith(Canon(name),StringComparison.Ordinal)).ToArray();
                            if(suffix.Length==1)return copies[suffix[0]];
                        }
                        return null;
                    }
                    void Bind(HumanBodyBones bone,params string[] aliases){var t=Find(aliases);if(t&&!mapped.ContainsValue(t))mapped.Add(bone,t);}
                    Bind(HumanBodyBones.Hips,"hips","pelvis");Bind(HumanBodyBones.Spine,"spine","spine01");Bind(HumanBodyBones.Chest,"spine1","chest","spine02");Bind(HumanBodyBones.UpperChest,"spine2","upperchest","spine03");
                    Bind(HumanBodyBones.Neck,"neck");Bind(HumanBodyBones.Head,"head");
                    foreach(bool left in new[]{true,false}){
                        string s=left?"left":"right";
                        Bind(left?HumanBodyBones.LeftUpperLeg:HumanBodyBones.RightUpperLeg,s+"upleg",s+"upperleg",s+"thigh");
                        Bind(left?HumanBodyBones.LeftLowerLeg:HumanBodyBones.RightLowerLeg,s+"leg",s+"lowerleg",s+"shin",s+"calf");
                        Bind(left?HumanBodyBones.LeftFoot:HumanBodyBones.RightFoot,s+"foot",s+"ankle");
                        Bind(left?HumanBodyBones.LeftToes:HumanBodyBones.RightToes,s+"toebase",s+"toes");
                        Bind(left?HumanBodyBones.LeftShoulder:HumanBodyBones.RightShoulder,s+"shoulder",s+"clavicle");
                        Bind(left?HumanBodyBones.LeftUpperArm:HumanBodyBones.RightUpperArm,s+"arm",s+"upperarm");
                        Bind(left?HumanBodyBones.LeftLowerArm:HumanBodyBones.RightLowerArm,s+"forearm",s+"lowerarm");
                        Bind(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand,s+"hand",s+"wrist");
                    }
                    var human=new List<HumanBone>();
                    for(int i=0;i<HumanTrait.BoneCount;i++){
                        string name=HumanTrait.BoneName[i];var humanBone=mapped.Keys.FirstOrDefault(k=>Canon(k.ToString())==Canon(name));
                        // FirstOrDefault may be Hips, so explicitly compare the humanoid role.
                        if(Canon(humanBone.ToString())==Canon(name)&&mapped.TryGetValue(humanBone,out var joint)){
                            var h=new HumanBone{humanName=name,boneName=joint.name,limit=new HumanLimit{useDefaultValues=true}};human.Add(h);
                        }else if(HumanTrait.RequiredBone(i))throw new InvalidOperationException("Required bone could not be mapped: "+name);
                    }
                    Avatar Build(){
                        var skeleton=root.GetComponentsInChildren<Transform>(true).Select(t=>new SkeletonBone{name=t.name,position=t.localPosition,rotation=t.localRotation,scale=t.localScale}).ToArray();
                        return AvatarBuilder.BuildHumanAvatar(root,new HumanDescription{human=human.ToArray(),skeleton=skeleton,upperArmTwist=.5f,lowerArmTwist=.5f,upperLegTwist=.5f,lowerLegTwist=.5f,armStretch=.03f,legStretch=.03f,feetSpacing=0,hasTranslationDoF=false});
                    }
                    avatar=Build();
                    if((!avatar||!avatar.isValid||!avatar.isHuman)&&align){
                        if(avatar)UnityEngine.Object.DestroyImmediate(avatar);
                        void Straighten(HumanBodyBones first,HumanBodyBones next,Vector3 direction){
                            if(mapped.TryGetValue(first,out var a)&&mapped.TryGetValue(next,out var b)&&(b.position-a.position).sqrMagnitude>.0001f)
                                a.rotation=Quaternion.FromToRotation(b.position-a.position,direction)*a.rotation;
                        }
                        foreach(bool l in new[]{true,false}){
                            var u=l?HumanBodyBones.LeftUpperArm:HumanBodyBones.RightUpperArm;var f=l?HumanBodyBones.LeftLowerArm:HumanBodyBones.RightLowerArm;var hand=l?HumanBodyBones.LeftHand:HumanBodyBones.RightHand;
                            Vector3 direction=Vector3.right*(mapped[u].position.x>=mapped[HumanBodyBones.Hips].position.x?1:-1);
                            Straighten(u,f,direction);Straighten(f,hand,direction);
                            var leg=l?HumanBodyBones.LeftUpperLeg:HumanBodyBones.RightUpperLeg;var knee=l?HumanBodyBones.LeftLowerLeg:HumanBodyBones.RightLowerLeg;var foot=l?HumanBodyBones.LeftFoot:HumanBodyBones.RightFoot;
                            Straighten(leg,knee,Vector3.down);Straighten(knee,foot,Vector3.down);
                        }
                        avatar=Build();
                    }
                    if(!avatar||!avatar.isValid||!avatar.isHuman)throw new InvalidOperationException("Unity rejected the temporary humanoid avatar. Copy diagnostics; keep 044 locomotion.");
                    animator=root.AddComponent<Animator>();animator.avatar=avatar;animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                    animator.Rebind();
                    foreach(var kv in mapped)if(animator.GetBoneTransform(kv.Key)!=kv.Value)throw new InvalidOperationException("Unexpected humanoid mapping: "+kv.Key);
                    Joints=mapped.Values.OrderBy(t=>AnimationUtility.CalculateTransformPath(t,root.transform),StringComparer.Ordinal).ToArray();
                    paths=Joints.Select(t=>AnimationUtility.CalculateTransformPath(t,root.transform)).ToArray();
                    if(paths.Any(p=>string.IsNullOrEmpty(p)||!source.transform.Find(p)))throw new InvalidOperationException("A baked path would not bind to Clepto.");
                    basePos=all.Select(t=>t.localPosition).ToArray();baseRot=all.Select(t=>t.localRotation).ToArray();baseScale=all.Select(t=>t.localScale).ToArray();
                    skeletonOrder=all;
                }catch{Dispose();throw;}
            }
            readonly Transform[] skeletonOrder;
            public MotionBank045.Take Bake(string key,AnimationClip clip){
                if(!ClipOK(clip))throw new InvalidOperationException("Select a valid humanoid clip between .3 and 8 seconds.");
                for(int i=0;i<skeletonOrder.Length;i++){skeletonOrder[i].localPosition=basePos[i];skeletonOrder[i].localRotation=baseRot[i];skeletonOrder[i].localScale=baseScale[i];}
                animator.Rebind();
                int frames=Mathf.Clamp(Mathf.CeilToInt(clip.length*30)+1,2,241);
                var rotations=new Quaternion[Joints.Length*frames];
                var graph=PlayableGraph.Create("TBC 045 isolated sample");
                float phase=0,best=float.MaxValue;bool moving=key=="Walk"||key=="Run";
                try{
                    graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                    var play=AnimationClipPlayable.Create(graph,clip);play.SetApplyFootIK(false);play.SetApplyPlayableIK(false);
                    AnimationPlayableOutput.Create(graph,"Preview skeleton",animator).SetSourcePlayable(play);graph.Play();
                    for(int f=0;f<frames;f++){
                        if(EditorUtility.DisplayCancelableProgressBar("Bake local "+key,clip.name,(float)f/frames))throw new OperationCanceledException("Cancelled.");
                        play.SetTime(Mathf.Min(clip.length-.001f,clip.length*f/(frames-1)));graph.Evaluate(0);
                        for(int j=0;j<Joints.Length;j++){
                            var q=Joints[j].localRotation;
                            float mag=q.x*q.x+q.y*q.y+q.z*q.z+q.w*q.w;
                            if(float.IsNaN(mag)||float.IsInfinity(mag)||mag<.5f||mag>1.5f)throw new InvalidOperationException("Invalid sampled bone rotation.");
                            rotations[j*frames+f]=q.normalized;
                        }
                        if(moving){
                            var hips=mapped[HumanBodyBones.Hips].position;var foot=mapped[HumanBodyBones.LeftFoot].position-hips;
                            float score=foot.y-.22f*foot.z;
                            if(score<best){best=score;phase=(float)f/(frames-1);}
                        }
                    }
                    if(key!="Idle"){
                        float motion=0;
                        for(int j=0;j<Joints.Length;j++)for(int f=1;f<frames;f++)motion=Mathf.Max(motion,Quaternion.Angle(rotations[j*frames],rotations[j*frames+f]));
                        if(motion<8f)throw new InvalidOperationException("Sampled action is nearly static; no candidate saved.");
                    }
                    return new MotionBank045.Take{key=key,source=clip.name,paths=(string[])paths.Clone(),frames=frames,length=clip.length,phase=phase,rotations=rotations};
                }finally{graph.Destroy();EditorUtility.ClearProgressBar();}
            }
            public void Dispose(){if(scene.IsValid())EditorSceneManager.ClosePreviewScene(scene);if(avatar)UnityEngine.Object.DestroyImmediate(avatar);}
        }
    }
}
