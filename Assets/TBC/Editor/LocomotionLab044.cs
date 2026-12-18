using UnityEngine;
using UnityEditor;
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;

namespace TBC.Preview.Editor
{
    public sealed class LocomotionLab044 : EditorWindow
    {
        static string PathName=>"Assets/TBC/Resources/"+LocomotionSet044.Slot+".asset";
        AnimationClip idle,walk,run;
        float walkStride=1.55f,runStride=2.6f;
        bool native;
        string status="";
        Vector2 scroll;
        const string PlayerPath="Assets/TBC/Resources/Characters/Clepto.prefab";
        [MenuItem("TBC Tools/Assets/044 Locomotion Lab")]
        static void Open()=>GetWindow<LocomotionLab044>("044 Locomotion Lab");
        void OnEnable(){
            var old=AssetDatabase.LoadAssetAtPath<LocomotionSet044>(PathName);
            if(old){idle=old.idle;walk=old.walk;run=old.run;walkStride=old.walkStride;runStride=old.runStride;native=old.nativeRig;}
        }
        static bool Usable(string n){
            foreach(string term in new[]{"__preview__","preview","back","strafe","left","right","turn","crouch","combat","fight","pistol","rifle","aim","jump","fall","start","stop","attack","shoot","reload","punch","kick","death","knock","hurt","block","guard","sprintstart"})
                if(n.Contains(term))return false;
            return true;
        }
        static AnimationClip Find(List<AnimationClip> candidates,string key){
            return candidates.Where(c=>c.name.ToLowerInvariant().Contains(key))
                .OrderByDescending(c=>{string n=c.name.ToLowerInvariant();return (n.Contains("forward")?8:0)+(n.Contains("humanm")?4:0)+(n.Contains("inplace")?2:0)+(c.isLooping?1:0);})
                .ThenBy(c=>c.name,StringComparer.Ordinal).FirstOrDefault();
        }
        void Suggest(){
            native=false;
            var candidates=new List<AnimationClip>();
            var paths=new HashSet<string>();
            foreach(var filter in new[]{"t:AnimationClip","t:Model"})foreach(var guid in AssetDatabase.FindAssets(filter)){
                string path=AssetDatabase.GUIDToAssetPath(guid),low=path.ToLowerInvariant();
                if(!(low.Contains("kevin iglesias")||low.Contains("human basic motions")||low.Contains("humanbasicmotions"))||!paths.Add(path))continue;
                foreach(var item in AssetDatabase.LoadAllAssetsAtPath(path))
                    if(item is AnimationClip c&&LocomotionSet044.ValidClip(c)&&Usable(c.name.ToLowerInvariant()))candidates.Add(c);
            }
            idle=Find(candidates,"idle");walk=Find(candidates,"walk");run=Find(candidates,"run")??Find(candidates,"jog");
            status=candidates.Count+" humanoid clips found. Requires a valid humanoid Clepto avatar; preview actual forward looping in-place clips.";
        }
        static HashSet<string> Sources(){
            var paths=new HashSet<string>(AssetDatabase.GetDependencies(PlayerPath,true).Where(path=>{
                string ext=Path.GetExtension(path).ToLowerInvariant();
                return ext==".glb"||ext==".gltf"||ext==".fbx"||ext==".anim"||ext==".controller"||ext==".overridecontroller";
            }));
            var set=AssetDatabase.LoadAssetAtPath<LocomotionSet044>(PathName);
            // Previously baked copies are also allowed, but only from the same actor/controller.
            if(set&&set.nativeRig){
                foreach(var clip in new[]{set.idle,set.walk,set.run})if(clip)paths.Add(AssetDatabase.GetAssetPath(clip));
            }
            return paths;
        }
        static Dictionary<string,EditorCurveBinding[]> Tracks(AnimationClip clip,Animator avatar){
            var result=new Dictionary<string,EditorCurveBinding[]>();
            if(!LocomotionSet044.ValidNativeClip(clip)||!LocomotionSet044.ValidNativeAnimator(avatar))return result;
            var bones=new HashSet<Transform>();
            foreach(var mesh in avatar.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                foreach(var bone in mesh.bones)if(bone)bones.Add(bone);
            foreach(var b in AnimationUtility.GetCurveBindings(clip)){
                if(b.type!=typeof(Transform)||string.IsNullOrEmpty(b.path)||!b.propertyName.StartsWith("m_LocalRotation.",StringComparison.Ordinal))continue;
                var t=avatar.transform.Find(b.path);
                if(!t||!bones.Contains(t))continue;
                int axis="xyzw".IndexOf(b.propertyName[b.propertyName.Length-1]);if(axis<0)continue;
                if(!result.TryGetValue(b.path,out var bindings))result.Add(b.path,bindings=new EditorCurveBinding[4]);
                bindings[axis]=b;
            }
            foreach(string path in result.Keys.ToArray())
                if(result[path].Any(b=>string.IsNullOrEmpty(b.propertyName)))result.Remove(path);
            return result;
        }
        static bool LegTracks(IEnumerable<string> paths){
            var names=paths.Select(CleptoActions.Bone).ToArray();
            bool Side(string side)=>names.Count(n=>n.StartsWith(side,StringComparison.Ordinal)&&(n.Contains("leg")||n.Contains("thigh")||n.Contains("foot")||n.Contains("calf")||n.Contains("shin")))>=2;
            return Side("left")&&Side("right");
        }
        static bool NativeOK(AnimationClip clip,Animator avatar,HashSet<string> sources,bool moving){
            if(!clip||!sources.Contains(AssetDatabase.GetAssetPath(clip))||!Usable(clip.name.ToLowerInvariant()))return false;
            var tracks=Tracks(clip,avatar);
            return tracks.Count>=6&&(!moving||LegTracks(tracks.Keys));
        }
        void NativeSuggestions(Animator avatar){
            native=true;idle=walk=run=null;
            if(!LocomotionSet044.ValidNativeAnimator(avatar)){status="No active generic Animator/controller in Clepto prefab. Use Rig report.";return;}
            var sources=Sources();var candidates=new List<AnimationClip>();
            foreach(string path in sources)foreach(var item in AssetDatabase.LoadAllAssetsAtPath(path))
                if(item is AnimationClip c&&NativeOK(c,avatar,sources,false))candidates.Add(c);
            idle=Find(candidates,"idle");
            var moving=candidates.Where(c=>LegTracks(Tracks(c,avatar).Keys)).ToList();
            walk=Find(moving,"walk");run=Find(moving,"run")??Find(moving,"jog");
            status=candidates.Count+" native same-rig candidates. "+(idle&&walk&&run?"Preview all three before enabling.":"Missing "+(!idle?"idle ":"")+(!walk?"walk ":"")+(!run?"run ":"")+"— original movement stays active. Use Rig report.");
        }
        void Report(GameObject prefab,Animator avatar){
            if(!prefab){status="Clepto prefab is missing.";return;}
            string report="Clepto: "+AssetDatabase.GetAssetPath(prefab)+"\nAnimator: "+(avatar?avatar.name:"none");
            if(avatar)report+="\nAvatar: "+(avatar.avatar?avatar.avatar.name:"none")+" | Human: "+avatar.isHuman+" | Valid: "+(avatar.avatar&&avatar.avatar.isValid)+"\nController: "+(avatar.runtimeAnimatorController?avatar.runtimeAnimatorController.name:"none");
            var sources=Sources();var names=new List<string>();
            foreach(string path in sources)foreach(var item in AssetDatabase.LoadAllAssetsAtPath(path)){
                if(item is AnimationClip c&&Usable(c.name.ToLowerInvariant())){
                    var tracks=Tracks(c,avatar);
                    names.Add(c.name+" ["+(c.humanMotion?"humanoid":c.legacy?"legacy":"generic")+", matched rotations "+tracks.Count+", both legs "+LegTracks(tracks.Keys)+"]");
                }
            }
            report+="\nNative/linked clips:\n"+(names.Count==0?"None found":string.Join("\n",names.Distinct().OrderBy(n=>n)))+"\n";
            if(avatar){
                var bones=new HashSet<string>();foreach(var mesh in avatar.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    foreach(var bone in mesh.bones)if(bone)bones.Add(bone.name);
                report+="\nSkinned bone names: "+string.Join(", ",bones.OrderBy(n=>n));
            }
            Debug.Log(report);EditorGUIUtility.systemCopyBuffer=report;status="Rig report copied to clipboard and Unity Console. Paste it into chat for rig-specific retargeting.";
        }
        static AnimationClip Bake(AnimationClip source,Animator avatar,HashSet<string> allPaths){
            var clip=new AnimationClip{name=source.name,frameRate=source.frameRate,wrapMode=WrapMode.Loop};
            foreach(var pair in Tracks(source,avatar)){
                allPaths.Add(pair.Key);
                foreach(var binding in pair.Value)AnimationUtility.SetEditorCurve(clip,binding,AnimationUtility.GetEditorCurve(source,binding));
            }
            clip.EnsureQuaternionContinuity();
            var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=true;AnimationUtility.SetAnimationClipSettings(clip,settings);
            if(!LocomotionSet044.ValidNativeClip(clip)){DestroyImmediate(clip);throw new InvalidOperationException("Invalid native rotation-only clip: "+source.name);}
            return clip;
        }
        void Enable(GameObject prefab,Animator avatar){
            Directory.CreateDirectory(Path.GetDirectoryName(PathName));AssetDatabase.Refresh();
            var set=AssetDatabase.LoadAssetAtPath<LocomotionSet044>(PathName);
            var a=idle;var b=walk;var c=run;var paths=new HashSet<string>();
            if(native){
                // Only clone local joint rotations. No position, scale, controller or source changes.
                var baked=new[]{Bake(idle,avatar,paths),Bake(walk,avatar,paths),Bake(run,avatar,paths)};
                string folder=Path.GetDirectoryName(PathName)+"/NativeGait";
                Directory.CreateDirectory(folder);AssetDatabase.Refresh();
                for(int i=0;i<baked.Length;i++)AssetDatabase.CreateAsset(baked[i],AssetDatabase.GenerateUniqueAssetPath(folder+"/"+new[]{"Idle","Walk","Run"}[i]+".anim"));
                a=baked[0];b=baked[1];c=baked[2];
            }
            if(!set){set=CreateInstance<LocomotionSet044>();AssetDatabase.CreateAsset(set,PathName);}
            set.idle=a;set.walk=b;set.run=c;set.walkStride=walkStride;set.runStride=runStride;set.nativeRig=native;
            set.nativeActor=native?prefab:null;set.nativeController=native?avatar.runtimeAnimatorController:null;set.nativePaths=native?paths.ToArray():null;set.enabledForPlayer=true;
            EditorUtility.SetDirty(set);AssetDatabase.SaveAssets();status="Enabled for next Play. Original model and controller preserved. Disable immediately if animation distorts or slides.";
        }
        void OnGUI(){
            scroll=EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.HelpBox("Choose humanoid clips only for a valid humanoid avatar, or same-rig native animations for a generic Clepto Animator. Native copies use joint rotations only. Both are opt-in and reversible.",MessageType.Info);
            var prefab=Resources.Load<GameObject>("Characters/Clepto");
            var avatar=prefab?prefab.GetComponentInChildren<Animator>(true):null;
            if(GUILayout.Button("Find suggestions in Human Basic Motions"))Suggest();
            if(GUILayout.Button("Find native Clepto idle / walk / run"))NativeSuggestions(avatar);
            if(GUILayout.Button("Copy Clepto rig report"))Report(prefab,avatar);
            EditorGUILayout.LabelField("Mode",native?"Original rig (generic)":"Humanoid");
            idle=(AnimationClip)EditorGUILayout.ObjectField("Idle",idle,typeof(AnimationClip),false);
            walk=(AnimationClip)EditorGUILayout.ObjectField("Walk forward",walk,typeof(AnimationClip),false);
            run=(AnimationClip)EditorGUILayout.ObjectField("Run forward",run,typeof(AnimationClip),false);
            walkStride=EditorGUILayout.Slider("Walk cycle meters",walkStride,.8f,3);
            runStride=EditorGUILayout.Slider("Run cycle meters",runStride,1.4f,4);
            bool valid=false;
            if(idle&&walk&&run&&idle!=walk&&walk!=run&&idle!=run){
                if(native){
                    // Revalidate on click as well; avoid rescanning the asset database during every repaint.
                    valid=LocomotionSet044.ValidNativeAnimator(avatar)&&LocomotionSet044.ValidNativeClip(idle)&&LocomotionSet044.ValidNativeClip(walk)&&LocomotionSet044.ValidNativeClip(run);
                }else valid=LocomotionSet044.ValidAvatar(avatar)&&LocomotionSet044.ValidClip(idle)&&LocomotionSet044.ValidClip(walk)&&LocomotionSet044.ValidClip(run);
            }
            EditorGUILayout.LabelField("Clepto rig",LocomotionSet044.ValidAvatar(avatar)?"Valid humanoid":LocomotionSet044.ValidNativeAnimator(avatar)?"Generic — use native or report":"No compatible Animator; preserve original");
            using(new EditorGUI.DisabledScope(!valid||EditorApplication.isPlayingOrWillChangePlaymode)){
                if(GUILayout.Button("Enable selected clips for free roam")){
                    var sources=native?Sources():null;
                    if(native&&(!NativeOK(idle,avatar,sources,false)||!NativeOK(walk,avatar,sources,true)||!NativeOK(run,avatar,sources,true)))status="Rejected: all three native clips must be linked to Clepto and match his skinned bone rotations (both legs for walk/run). Nothing changed.";
                    else if(EditorUtility.DisplayDialog("Enable local animation?","Confirm all three clips are forward/in-place and loop correctly. Test movement before exporting. Disable below to restore original movement.","Enable","Cancel")){
                        try{Enable(prefab,avatar);}catch(Exception e){status="Could not enable: "+e.Message;Debug.LogException(e);}
                    }
                }
            }
            using(new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode)){
                if(GUILayout.Button("Disable — restore original movement")){
                    var set=AssetDatabase.LoadAssetAtPath<LocomotionSet044>(PathName);
                    if(set){set.enabledForPlayer=false;EditorUtility.SetDirty(set);AssetDatabase.SaveAssets();}
                    status="Original movement will be used next Play.";
                }
            }
            EditorGUILayout.HelpBox(status,MessageType.None);
            EditorGUILayout.EndScrollView();
        }
    }
}
