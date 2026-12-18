using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;

namespace TBC.Preview.Editor
{
    public sealed class LocomotionLab044 : EditorWindow
    {
        static string PathName=>"Assets/TBC/Resources/"+LocomotionSet044.Slot+".asset";
        AnimationClip idle,walk,run;
        float walkStride=1.55f,runStride=2.6f;
        string status="";
        [MenuItem("TBC Tools/Assets/044 Locomotion Lab")]
        static void Open()=>GetWindow<LocomotionLab044>("044 Locomotion Lab");
        void OnEnable(){
            var old=AssetDatabase.LoadAssetAtPath<LocomotionSet044>(PathName);
            if(old){idle=old.idle;walk=old.walk;run=old.run;walkStride=old.walkStride;runStride=old.runStride;}
        }
        static bool Usable(string n){
            foreach(string term in new[]{"back","strafe","left","right","turn","crouch","combat","fight","pistol","rifle","aim","jump","fall","start","stop","attack","sprintstart"})
                if(n.Contains(term))return false;
            return true;
        }
        void Suggest(){
            var candidates=new List<AnimationClip>();
            var paths=new HashSet<string>();
            foreach(var filter in new[]{"t:AnimationClip","t:Model"})foreach(var guid in AssetDatabase.FindAssets(filter)){
                string path=AssetDatabase.GUIDToAssetPath(guid),low=path.ToLowerInvariant();
                if(!(low.Contains("kevin iglesias")||low.Contains("human basic motions")||low.Contains("humanbasicmotions"))||!paths.Add(path))continue;
                foreach(var item in AssetDatabase.LoadAllAssetsAtPath(path))
                    if(item is AnimationClip c&&LocomotionSet044.ValidClip(c)&&Usable(c.name.ToLowerInvariant()))candidates.Add(c);
            }
            AnimationClip Find(string key){foreach(var c in candidates)if(c.name.ToLowerInvariant().Contains(key))return c;return null;}
            if(!idle)idle=Find("idle");if(!walk)walk=Find("walk");if(!run)run=Find("run")??Find("jog");
            status=candidates.Count+" compatible clips found. Inspect/play each suggestion; select forward, looping, in-place clips only.";
        }
        void OnGUI(){
            EditorGUILayout.HelpBox("Optional free-roam motion for Clepto. The current rig and locomotion stay unchanged until you enable all three compatible clips. Use forward, looping, in-place clips.",MessageType.Info);
            if(GUILayout.Button("Find suggestions in Human Basic Motions"))Suggest();
            idle=(AnimationClip)EditorGUILayout.ObjectField("Idle",idle,typeof(AnimationClip),false);
            walk=(AnimationClip)EditorGUILayout.ObjectField("Walk forward",walk,typeof(AnimationClip),false);
            run=(AnimationClip)EditorGUILayout.ObjectField("Run forward",run,typeof(AnimationClip),false);
            walkStride=EditorGUILayout.Slider("Walk cycle meters",walkStride,.8f,3);
            runStride=EditorGUILayout.Slider("Run cycle meters",runStride,1.4f,4);
            var prefab=Resources.Load<GameObject>("Characters/Clepto");
            var avatar=prefab?prefab.GetComponentInChildren<Animator>(true):null;
            bool valid=LocomotionSet044.ValidAvatar(avatar)&&LocomotionSet044.ValidClip(idle)&&LocomotionSet044.ValidClip(walk)&&LocomotionSet044.ValidClip(run)&&idle!=walk&&walk!=run&&idle!=run;
            EditorGUILayout.LabelField("Clepto rig",LocomotionSet044.ValidAvatar(avatar)?"Valid humanoid":"Not a compatible humanoid; preserve original");
            using(new EditorGUI.DisabledScope(!valid||EditorApplication.isPlayingOrWillChangePlaymode)){
                if(GUILayout.Button("Enable selected clips for free roam")&&EditorUtility.DisplayDialog("Enable local animation?","Confirm all three clips are forward/in-place and loop correctly. Test walking and running before exporting. Disable below to restore the original movement.","Enable","Cancel")){
                    Directory.CreateDirectory(System.IO.Path.GetDirectoryName(PathName));AssetDatabase.Refresh();
                    var set=AssetDatabase.LoadAssetAtPath<LocomotionSet044>(PathName);
                    if(!set){set=CreateInstance<LocomotionSet044>();AssetDatabase.CreateAsset(set,PathName);}
                    set.idle=idle;set.walk=walk;set.run=run;set.walkStride=walkStride;set.runStride=runStride;set.enabledForPlayer=true;
                    EditorUtility.SetDirty(set);AssetDatabase.SaveAssets();status="Enabled for next Play. Original model and controller preserved.";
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
        }
    }
}
