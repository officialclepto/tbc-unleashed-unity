using System.IO;
using UnityEditor;
using UnityEngine;

namespace TBC.Preview.Editor {
    // Explicit local clip selection; no package imports, project setting changes or downloads.
    public sealed class AssetWorkbench042 : EditorWindow {
        static readonly string[] Slots={"Freefall","Glide","Land","Idle","Walk","Run","Jab","Cross","Hook","Kick","Guard","Hit","Knockout","GetUp","Death","Elbow"};
        const string Folder="Assets/TBC/Resources/Overdrive041/Motion";
        AnimationClip clip;int slot;Vector2 scroll;
        string report="Click Audit to inspect installed game assets.";
        [MenuItem("TBC Tools/Assets/Build 042 Asset Workbench")]
        static void Open()=>GetWindow<AssetWorkbench042>("042 Asset Workbench");
        void OnGUI(){
            EditorGUILayout.LabelField("Local asset audit",EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("My Assets is your Asset Store library, not a list of imported project contents. Import selected assets only; keep the licensed source packages and generated slots local.",MessageType.Info);
            if(GUILayout.Button("Audit project resources"))Audit();
            if(GUILayout.Button("Find candidate locomotion and skydiving clips"))FindClips043();
            scroll=EditorGUILayout.BeginScrollView(scroll,GUILayout.Height(170));
            EditorGUILayout.TextArea(report,GUILayout.ExpandHeight(true));EditorGUILayout.EndScrollView();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Bind an imported humanoid motion",EditorStyles.boldLabel);
            slot=EditorGUILayout.Popup("Motion slot",slot,Slots);
            clip=(AnimationClip)EditorGUILayout.ObjectField("Source clip",clip,typeof(AnimationClip),false);
            if(clip)EditorGUILayout.LabelField("Clip",clip.length.ToString("0.00")+" seconds • "+(clip.humanMotion?"Humanoid":"Generic/legacy"));
            EditorGUILayout.HelpBox("Freefall and Glide play on valid humanoid avatars; otherwise the procedural skydiving pose is used. Preview clips in the Inspector, use an in-place animation with no root translation and test the result. Existing local clips are never replaced without asking.",MessageType.None);
            using(new EditorGUI.DisabledScope(!clip||!clip.humanMotion||clip.legacy||EditorApplication.isPlayingOrWillChangePlaymode)){
                if(GUILayout.Button("Copy clip into selected game slot"))Bind();
            }
        }
        void Audit(){
            var sb=new System.Text.StringBuilder();
            foreach(var path in new[]{"Characters/Clepto","Vehicles/Coupe","Characters/Officer","Overdrive041/Fighters/YoungWarrior","Overdrive041/Fighters/Warrior","Overdrive041/Fighters/Contender","Overdrive041/Fighters/Stoic","Overdrive041/Fighters/ReadyFighter","Overdrive041/Fighters/GlovedTitan","Atmosphere036/Tree036"}){
                var model=Resources.Load<GameObject>(path);
                sb.AppendLine(path+"  •  "+(MobileHandoff.HasGeometry(model)?"geometry found":"missing geometry"));
            }
            foreach(var key in Slots){
                var motion=Resources.Load<AnimationClip>("Overdrive041/Motion/"+key);
                sb.AppendLine(key+"  •  "+(motion&&motion.humanMotion?"humanoid clip":"procedural / existing fallback"));
            }
            report=sb.ToString();Debug.Log("Build 042 local audit\n"+report);
        }
        void FindClips043(){
            var sb=new System.Text.StringBuilder("Imported humanoid candidates (preview, then bind manually):\n");
            int count=0;
            foreach(string guid in AssetDatabase.FindAssets("t:AnimationClip")){
                string path=AssetDatabase.GUIDToAssetPath(guid);
                foreach(var asset in AssetDatabase.LoadAllAssetsAtPath(path)){
                    if(!(asset is AnimationClip c)||!c.humanMotion||c.legacy)continue;
                    string n=c.name.ToLowerInvariant();
                    if(!(n.Contains("walk")||n.Contains("run")||n.Contains("idle")||n.Contains("fall")||n.Contains("parachut")||n.Contains("glid")||n.Contains("skydive")||n.Contains("land")))continue;
                    sb.AppendLine(c.name+" — "+path);if(++count>=120)break;
                }
                if(count>=120)break;
            }
            report=sb.ToString();Debug.Log(report);
        }
        void Bind(){
            var path=Folder+"/"+Slots[slot]+".anim";
            if(AssetDatabase.GetAssetPath(clip)==path)return;
            if(File.Exists(path)&&!EditorUtility.DisplayDialog("Replace local motion?",path+"\nThe source animation will remain untouched.","Replace","Cancel"))return;
            Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
            var copy=Object.Instantiate(clip);copy.name=Slots[slot];copy.legacy=false;
            // Preserve existing file GUID and references when rebinding.
            var existing=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if(existing){EditorUtility.CopySerialized(copy,existing);EditorUtility.SetDirty(existing);DestroyImmediate(copy);}
            else AssetDatabase.CreateAsset(copy,path);
            AssetDatabase.SaveAssets();Audit();
            Debug.Log("Bound local motion "+Slots[slot]+". Test the corresponding mode before export.");
        }
    }
}
