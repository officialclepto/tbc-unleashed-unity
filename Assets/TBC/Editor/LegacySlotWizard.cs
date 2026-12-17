using System;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TBC.Preview.Editor
{
    // Optional, importer-independent calibration for the user's imported model assets.
    // A generic rig plays clips authored for that exact hierarchy, not arbitrary Mixamo rigs.
    public sealed class LegacySlotWizard : EditorWindow
    {
        static readonly string[] Labels={"Clepto (player)","Coupe (player vehicle)","Civilian 1","Civilian 2","Civilian 3","Officer","Traffic vehicle 1","Traffic vehicle 2","Traffic vehicle 3"};
        static readonly string[] Slots={"Characters/Clepto","Vehicles/Coupe","Characters/Civilian1","Characters/Civilian2","Characters/Civilian3","Characters/Officer","Vehicles/Traffic1","Vehicles/Traffic2","Vehicles/Traffic3"};
        static readonly string[] Files={"model-0","model-1","cast-0","cast-1","cast-2","flight-0","model-2","model-3","model-4"};
        int slot;GameObject source;
        bool IsCar=>slot==1||slot>=6;
        float yaw, targetHeight=1.8f;
        AnimationClip idle,walk,run,punch;
        Vector2 scroll;
        [MenuItem("TBC Tools/Legacy Models/4 - Setup model and animations")]
        public static void Open()=>GetWindow<LegacySlotWizard>("Legacy model setup");
        void OnGUI(){
            scroll=EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.HelpBox("Import your GLB/FBX first. Choose an asset, face it toward +Z, fit the preview size, and choose clips from the SAME rig. Generated prefabs are local project assets. Check rights before committing any models.",MessageType.Info);
            int newSlot=EditorGUILayout.Popup("Game slot",slot,Labels);
            if(newSlot!=slot){slot=newSlot;source=null;idle=walk=run=punch=null;yaw=0;}
            if(GUILayout.Button("Find suggested staged GLB: "+Files[slot])){
                var path="Assets/TBC/LegacyImported/"+Files[slot]+".glb";
                source=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if(!source)EditorUtility.DisplayDialog("No imported model","Select your GLB/FBX from Project manually, or install the importer and import the staged file first.","OK");
                else GuessClips();
            }
            EditorGUI.BeginChangeCheck();
            source=(GameObject)EditorGUILayout.ObjectField("Imported model",source,typeof(GameObject),false);
            if(EditorGUI.EndChangeCheck())GuessClips();
            yaw=EditorGUILayout.Slider("Model yaw correction",yaw,-180,180);
            bool car=IsCar;
            if(!car){
                targetHeight=EditorGUILayout.Slider("Height (meters)",targetHeight,1.45f,2.15f);
                EditorGUILayout.LabelField("Animation clips (optional)",EditorStyles.boldLabel);
                idle=(AnimationClip)EditorGUILayout.ObjectField("Idle",idle,typeof(AnimationClip),false);
                walk=(AnimationClip)EditorGUILayout.ObjectField("Walk",walk,typeof(AnimationClip),false);
                run=(AnimationClip)EditorGUILayout.ObjectField("Run",run,typeof(AnimationClip),false);
                punch=(AnimationClip)EditorGUILayout.ObjectField("Strike",punch,typeof(AnimationClip),false);
                EditorGUILayout.HelpBox("Use named non-legacy clips belonging to this exact model hierarchy. Idle + walk are recommended; run can reuse walk. An absent or incompatible clip is NOT automatically retargeted.",MessageType.None);
            }else EditorGUILayout.HelpBox("Fits car visual inside 1.85 m width × 4.15 m length at the existing collider. Check the front faces +Z; adjust yaw and recreate slot if necessary. Imported wheel animation is not automatic.",MessageType.None);
            EditorGUI.BeginDisabledGroup(!source||EditorApplication.isPlayingOrWillChangePlaymode);
            if(GUILayout.Button("Create calibrated preview prefab")){
                try{Create();}catch(Exception ex){Debug.LogError("Legacy model setup failed: "+ex.Message);EditorUtility.DisplayDialog("Model setup stopped",ex.Message,"OK");}
            }
            EditorGUI.EndDisabledGroup();
            EditorGUILayout.EndScrollView();
        }
        [MenuItem("TBC Tools/Legacy Models/5 - Activate imported original models")]
        public static void Activate(){
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(!EditorUtility.DisplayDialog("Activate imported originals?","This prepares missing character and vehicle slots from GLBs already imported into this project. Existing calibrated prefabs will be preserved. Model fronts, clips and textures must still be verified. Confirm you have reuse rights.","Activate","Cancel"))return;
            GetWindow<LegacySlotWizard>("Legacy model setup").Batch();
        }
        void Batch(){
            int created=0,skipped=0,missing=0;
            try{
                for(int i=0;i<Slots.Length;i++){
                    if(EditorUtility.DisplayCancelableProgressBar("Activate original models",Labels[i],(float)i/Slots.Length))break;
                    slot=i;yaw=0;targetHeight=1.8f;source=null;idle=walk=run=punch=null;
                    string prefabPath="Assets/TBC/Resources/"+Slots[i]+".prefab";
                    if(File.Exists(prefabPath)){skipped++;continue;}
                    source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TBC/LegacyImported/"+Files[i]+".glb");
                    if(!source){missing++;continue;}
                    GuessClips();
                    try{Create(false,true);created++;}
                    catch(Exception ex){missing++;Debug.LogWarning(Labels[i]+" not activated: "+ex.Message);}
                }
            }finally{EditorUtility.ClearProgressBar();}
            EditorUtility.DisplayDialog("Activation result",$"Created {created} missing model slots. Preserved {skipped} existing slots. Missing or failed: {missing}. Play to inspect facing and animations; use step 4 to correct any model.","OK");
        }
        void GuessClips(){
            idle=walk=run=punch=null;if(!source)return;
            var path=AssetDatabase.GetAssetPath(source);
            foreach(var a in AssetDatabase.LoadAllAssetsAtPath(path)){
                if(!(a is AnimationClip clip)||clip.legacy)continue;
                string n=clip.name.ToLowerInvariant();
                if(idle==null&&n.Contains("idle"))idle=clip;
                else if(walk==null&&n.Contains("walk")&&!n.Contains("back"))walk=clip;
                else if(run==null&&(n.Contains("run")||n.Contains("sprint"))&&!n.Contains("back"))run=clip;
                else if(punch==null&&(n.Contains("punch")||n.Contains("jab")||n.Contains("attack")))punch=clip;
            }
        }
        static Bounds Measure(GameObject root){
            bool any=false;Bounds b=new Bounds();
            foreach(var r in root.GetComponentsInChildren<Renderer>(true)){
                if(!(r is MeshRenderer)&&!(r is SkinnedMeshRenderer))continue;
                if(!any){b=r.bounds;any=true;}else b.Encapsulate(r.bounds);
            }
            if(!any||b.size.y<.001f)throw new InvalidOperationException("No measurable mesh in selected asset. Check GLB import.");
            return b;
        }
        void Create(bool confirm=true,bool autoAxis=false){
            if(!source||!EditorUtility.IsPersistent(source))throw new InvalidOperationException("Choose an imported Project asset, not a scene object.");
            bool car=IsCar;
            string prefabPath="Assets/TBC/Resources/"+Slots[slot]+".prefab";
            if(confirm&&!EditorUtility.DisplayDialog("Save model slot?",prefabPath+"\nThis replaces the previous slot if it exists. Your source asset is preserved. Verify permissions and calibration.","Save","Cancel"))return;
            Directory.CreateDirectory(Path.GetDirectoryName(prefabPath));
            Directory.CreateDirectory("Assets/TBC/GeneratedControllers");AssetDatabase.Refresh();
            Scene scene=EditorSceneManager.NewPreviewScene();
            GameObject root=null;
            try{
                root=new GameObject(Path.GetFileNameWithoutExtension(prefabPath));SceneManager.MoveGameObjectToScene(root,scene);
                var pivot=new GameObject("Calibration").transform;pivot.SetParent(root.transform,false);pivot.localRotation=Quaternion.Euler(0,yaw,0);
                var model=Instantiate(source,pivot);model.name="Imported model";
                model.transform.localPosition=Vector3.zero;
                // Preserve model's imported rotation/scale; fit the wrapper rather than modifying skeleton transforms.
                var b=Measure(root);
                // A width-long asset needs its long axis aligned with the vehicle collider.
                // Front vs rear still requires visual inspection; never guess an exact facing.
                if(car&&autoAxis&&b.size.x>b.size.z*1.15f){pivot.localRotation=Quaternion.Euler(0,90,0);b=Measure(root);}
                float factor=car?Mathf.Min(1.85f/Mathf.Max(.01f,b.size.x),4.15f/Mathf.Max(.01f,b.size.z)):targetHeight/b.size.y;
                if(float.IsNaN(factor)||float.IsInfinity(factor)||factor<=0)throw new InvalidOperationException("Invalid model scale.");
                pivot.localScale=Vector3.one*factor;b=Measure(root);
                pivot.position+=new Vector3(-b.center.x,(car?-.54f:0)-b.min.y,-b.center.z);
                foreach(var collider in root.GetComponentsInChildren<Collider>(true))collider.enabled=false;
                if(!car&&(idle||walk||run||punch)){
                    foreach(var clip in new[]{idle,walk,run,punch})if(clip&&clip.legacy)throw new InvalidOperationException("Legacy AnimationClip selected. Use compatible non-legacy clips with an Animator.");
                    var animator=model.GetComponentInChildren<Animator>(true);
                    if(!animator)animator=model.AddComponent<Animator>();
                    var controller=BuildController();
                    animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;
                    foreach(var legacy in model.GetComponentsInChildren<Animation>(true))legacy.enabled=false;
                }
                if(!PrefabUtility.SaveAsPrefabAsset(root,prefabPath))throw new IOException("Prefab save failed.");
                AssetDatabase.SaveAssets();Selection.activeObject=AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                Debug.Log("Saved calibrated "+Slots[slot]+". Play the scene to verify facing, textures, animation binding and collision. Source rig was NOT retargeted.");
            }finally{
                if(root)DestroyImmediate(root);
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }
        AnimatorController BuildController(){
            // A new controller avoids destructive edits to an existing user-authored controller.
            string path=AssetDatabase.GenerateUniqueAssetPath("Assets/TBC/GeneratedControllers/"+Path.GetFileName(Slots[slot])+".controller");
            var controller=AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("Speed",AnimatorControllerParameterType.Float);
            controller.AddParameter("Guard",AnimatorControllerParameterType.Bool);
            controller.AddParameter("Attack",AnimatorControllerParameterType.Float);
            controller.AddParameter("AttackPhase",AnimatorControllerParameterType.Float);
            controller.AddParameter("Down",AnimatorControllerParameterType.Bool);
            BlendTree tree;var state=controller.CreateBlendTreeInController("Locomotion",out tree,0);
            tree.blendType=BlendTreeType.Simple1D;tree.blendParameter="Speed";tree.useAutomaticThresholds=false;
            AnimationClip rest=idle?idle:walk?walk:run?run:punch;
            tree.AddChild(rest,0);
            tree.AddChild(walk?walk:rest,.5f);
            tree.AddChild(run?run:walk?walk:rest,1f);
            var machine=controller.layers[0].stateMachine;machine.defaultState=state;
            if(punch){
                var strike=machine.AddState("Strike");strike.motion=punch;
                // Attack=-1 is no strike. Return to movement when code clears the attack window.
                var go=state.AddTransition(strike);go.hasExitTime=false;go.duration=.06f;go.AddCondition(AnimatorConditionMode.Greater,-.5f,"Attack");
                var back=strike.AddTransition(state);back.hasExitTime=false;back.duration=.08f;back.AddCondition(AnimatorConditionMode.Less,-.5f,"Attack");
                var param=controller.parameters;
                for(int i=0;i<param.Length;i++)if(param[i].name=="Attack")param[i].defaultFloat=-1;
                controller.parameters=param;
            }
            EditorUtility.SetDirty(controller);return controller;
        }
    }
}
