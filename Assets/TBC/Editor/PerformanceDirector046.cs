using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace TBC.Preview.Editor
{
    // Build 046 Character Performance Director. Creates and edits one local settings
    // asset; never edits the Clepto prefab, controller, clips, 044 set or 045 bank.
    public sealed class PerformanceDirector046 : EditorWindow
    {
        static string PathName=>"Assets/TBC/Resources/"+Performance046.Slot+".asset";
        Vector2 scroll;string status="046 layers are off until you enable them. Off = exact 045.1 motion.";
        [MenuItem("TBC Tools/Assets/046 Performance Director")]
        public static void Open()=>GetWindow<PerformanceDirector046>("046 Performance");
        static Performance046 Settings()=>AssetDatabase.LoadAssetAtPath<Performance046>(PathName);
        static GameObject Player()=>Resources.Load<GameObject>("Characters/Clepto");
        void OnInspectorUpdate(){if(EditorApplication.isPlaying)Repaint();}
        void OnGUI(){
            scroll=EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.HelpBox("046 adds three opt-in layers on top of the protected 045.1 motion: smooth transitions between motion systems (no pose snaps), body lean into turns with a burst and settle on starts and stops, and a motion recorder for before/after comparison. Clips, rig, controller, combat timing and the 045 leg layer are unchanged.",MessageType.Info);
            var s=Settings();
            bool playing=EditorApplication.isPlayingOrWillChangePlaymode;
            using(new EditorGUI.DisabledScope(playing)){
                if(!s){
                    if(GUILayout.Button("Enable 046 performance layers",GUILayout.Height(28)))Create(true);
                    if(GUILayout.Button("Create 046 settings with layers OFF (measure the 045.1 baseline)"))Create(false);
                }else{
                    EditorGUI.BeginChangeCheck();
                    bool on=EditorGUILayout.Toggle("046 layers enabled",s.enabledForPlayer);
                    bool tr=EditorGUILayout.Toggle("Smooth transitions",s.transitions);
                    float blend=EditorGUILayout.Slider("Transition time (s)",s.blendSeconds,.06f,.3f);
                    bool lean=EditorGUILayout.Toggle("Body lean and settle",s.lean);
                    float roll=EditorGUILayout.Slider("Max turn lean (deg)",s.maxTurnLean,0,12);
                    float pitch=EditorGUILayout.Slider("Max start/stop pitch (deg)",s.maxPitch,0,8);
                    float settle=EditorGUILayout.Slider("Stop settle bounce",s.settle,0,1);
                    float seconds=EditorGUILayout.Slider("Recording length (s)",s.recordSeconds,10,120);
                    if(EditorGUI.EndChangeCheck()){
                        Undo.RecordObject(s,"046 performance settings");
                        s.enabledForPlayer=on;s.transitions=tr;s.blendSeconds=blend;s.lean=lean;s.maxTurnLean=roll;s.maxPitch=pitch;s.settle=settle;s.recordSeconds=seconds;
                        s.Sanitize();Save(s);status="Saved. Takes effect next Play.";
                    }
                    if(GUILayout.Button("Reset tuning to 046 defaults")){Undo.RecordObject(s,"046 defaults");s.transitions=s.lean=true;s.blendSeconds=.16f;s.maxTurnLean=6f;s.maxPitch=4.5f;s.settle=.6f;s.recordSeconds=60f;Save(s);status="046 defaults restored.";}
                    if(s.enabledForPlayer&&GUILayout.Button("Turn 046 off (back to exact 045.1 motion)",GUILayout.Height(24))){Undo.RecordObject(s,"046 off");s.enabledForPlayer=false;Save(s);status="046 layers off. Metrics stay available for a baseline recording.";}
                }
            }
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Play-mode comparison",EditorStyles.boldLabel);
            using(new EditorGUI.DisabledScope(!EditorApplication.isPlaying||!s)){
                EditorGUILayout.HelpBox(PlayerPerformance046.Status,MessageType.None);
                EditorGUILayout.BeginHorizontal();
                if(GUILayout.Button(PlayerPerformance046.Bypass?"A/B: showing 045.1 (F6)":"A/B: showing 046 (F6)"))PlayerPerformance046.Bypass=!PlayerPerformance046.Bypass;
                if(GUILayout.Button(PlayerPerformance046.Recording?"Stop recording (F7)":"Record motion (F7)")){if(PlayerPerformance046.Recording)PlayerPerformance046.RequestStop();else PlayerPerformance046.RequestRecord();}
                EditorGUILayout.EndHorizontal();
            }
            if(!EditorApplication.isPlaying&&PlayerPerformance046.Bypass){PlayerPerformance046.Bypass=false;}
            using(new EditorGUI.DisabledScope(string.IsNullOrEmpty(PlayerPerformance046.LastReport))){
                EditorGUILayout.BeginHorizontal();
                if(GUILayout.Button("Copy last motion report"))EditorGUIUtility.systemCopyBuffer=PlayerPerformance046.LastReport;
                if(GUILayout.Button("Open reports folder")){string dir=Path.Combine(Application.persistentDataPath,"TBC046");Directory.CreateDirectory(dir);EditorUtility.RevealInFinder(dir);}
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.Space();
            if(GUILayout.Button("Copy rig report")){EditorGUIUtility.systemCopyBuffer=RigReport();status="Rig report copied to the clipboard.";}
            EditorGUILayout.HelpBox(status,MessageType.None);
            EditorGUILayout.EndScrollView();
        }
        static void Save(Performance046 s){EditorUtility.SetDirty(s);AssetDatabase.SaveAssets();}
        void Create(bool enabled){
            Directory.CreateDirectory(Path.GetDirectoryName(PathName));AssetDatabase.Refresh();
            var s=CreateInstance<Performance046>();s.enabledForPlayer=enabled;s.Sanitize();
            AssetDatabase.CreateAsset(s,PathName);AssetDatabase.SaveAssets();
            status=enabled?"046 layers enabled for the next Play. Turn off here any time.":"046 settings created with layers OFF.";
        }
        static string RigReport(){
            var b=new StringBuilder();
            b.AppendLine("Build 046 rig report (read-only)");
            var p=Player();
            if(!p){b.AppendLine("Characters/Clepto prefab: MISSING");return b.ToString();}
            var a=p.GetComponentInChildren<Animator>(true);
            b.AppendLine("Clepto prefab: "+p.name+" | Animator: "+(a?a.name:"missing"));
            if(a){
                b.AppendLine("Rig type: "+(a.isHuman?"Humanoid":"Generic")+" | avatar valid: "+(a.avatar&&a.avatar.isValid)+" | controller: "+(a.runtimeAnimatorController?a.runtimeAnimatorController.name:"none"));
                int skinned=0,bones=0;
                foreach(var r in p.GetComponentsInChildren<SkinnedMeshRenderer>(true)){skinned++;bones+=r.bones!=null?r.bones.Length:0;}
                b.AppendLine("Skinned meshes: "+skinned+" | bone references: "+bones);
                string left=null,right=null;
                foreach(var t in a.GetComponentsInChildren<Transform>(true)){string n=CleptoActions.Bone(t.name);if(left==null&&n=="leftfoot")left=t.name;if(right==null&&n=="rightfoot")right=t.name;}
                b.AppendLine("Feet for slip metric: "+(left??"not found")+" / "+(right??"not found"));
                var native=Resources.Load<LocomotionSet044>(LocomotionSet044.Slot);
                b.AppendLine("044 native gait: "+(native&&native.Compatible(a,p)?"ready":"not ready (046 lean needs it)"));
                var bank=Resources.Load<MotionBank045>(MotionBank045.Slot);
                b.AppendLine("045 protected leg layer: "+(bank&&bank.Matches(p,a)&&bank.ProtectedGaitReady?"enabled":"off"));
            }
            var s=Settings();
            b.AppendLine("046 settings: "+(s?(s.enabledForPlayer?"ON":"present, OFF")+" | transitions "+s.transitions+" "+s.blendSeconds.ToString("0.00")+"s | lean "+s.lean+" roll "+s.maxTurnLean.ToString("0.0")+" pitch "+s.maxPitch.ToString("0.0")+" settle "+s.settle.ToString("0.00"):"not created (exact 045.1)"));
            return b.ToString();
        }
    }
}
