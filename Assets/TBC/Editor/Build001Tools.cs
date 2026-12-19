using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TBC.Preview.Editor
{
    public static class Build001Tools
    {
        const string ScenePath="Assets/Scenes/Build001.unity";
        const string SurveyScenePath="Assets/Scenes/Build033PortHuron.unity";
        const string EdisonScenePath="Assets/Scenes/Build003Edison.unity";
        [MenuItem("TBC Tools/Open Build 045 - Motion & Detail",priority=0)]
        public static void OpenSurvey(){
            if(EditorApplication.isPlayingOrWillChangePlaymode||!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            PortAssetSetup.Prepare();Harbor043Importer.Prepare();
            EditorSceneManager.OpenScene(SurveyScenePath);
        }
        // Same scene and runtime as 045.1; also opens the opt-in 046 Performance Director.
        [MenuItem("TBC Tools/Open Build 046 - Character Performance",priority=0)]
        public static void OpenSurvey046(){OpenSurvey();PerformanceDirector046.Open();}
        // Same scene and runtime; also opens the opt-in 047 City Look window (and 046 next to it).
        [MenuItem("TBC Tools/Open Build 047 - City Look",priority=0)]
        public static void OpenSurvey047(){OpenSurvey();PerformanceDirector046.Open();CityLookDirector047.Open();}
        [MenuItem("TBC Tools/Open Build 030 scene (shared current runtime)",priority=11)]
        public static void OpenSurvey030(){if(!EditorApplication.isPlayingOrWillChangePlaymode&&EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene("Assets/Scenes/Build030PortHuron.unity");}
        [MenuItem("TBC Tools/Open Build 027 scene (shared current runtime)",priority=10)]
        public static void OpenSurvey027(){if(!EditorApplication.isPlayingOrWillChangePlaymode&&EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene("Assets/Scenes/Build027PortHuron.unity");}
        [MenuItem("TBC Tools/Open Build 024 scene (shared current runtime)",priority=9)]
        public static void OpenSurvey024(){if(!EditorApplication.isPlayingOrWillChangePlaymode&&EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene("Assets/Scenes/Build024PortHuron.unity");}
        [MenuItem("TBC Tools/Open Build 021 scene (shared current runtime)",priority=8)]
        public static void OpenSurvey021(){if(!EditorApplication.isPlayingOrWillChangePlaymode&&EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene("Assets/Scenes/Build021PortHuron.unity");}
        [MenuItem("TBC Tools/Open Build 018 scene (shared current runtime)",priority=7)]
        public static void OpenSurvey018(){if(!EditorApplication.isPlayingOrWillChangePlaymode&&EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene("Assets/Scenes/Build018PortHuron.unity");}
        [MenuItem("TBC Tools/Open Build 015 scene (shared current runtime)",priority=6)]
        public static void OpenSurvey015(){if(!EditorApplication.isPlayingOrWillChangePlaymode&&EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene("Assets/Scenes/Build015PortHuron.unity");}
        [MenuItem("TBC Tools/Open Build 012 scene (shared current runtime)",priority=5)]
        public static void OpenSurvey012(){if(!EditorApplication.isPlayingOrWillChangePlaymode&&EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene("Assets/Scenes/Build012PortHuron.unity");}
        [MenuItem("TBC Tools/Open Build 009 - North Shore & Skyline",priority=3)]
        public static void OpenDowntown()=>Open();
        [MenuItem("TBC Tools/Open Build 003 - Edison survey drive",priority=4)]
        public static void OpenEdison(){if(!EditorApplication.isPlayingOrWillChangePlaymode&&EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(EdisonScenePath);}
        [MenuItem("TBC Tools/Open Build 001",priority=1)]
        public static void Open(){
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(ScenePath);
        }
        [MenuItem("TBC Tools/Validate Build 001",priority=2)]
        public static void Validate(){
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)==null)throw new System.Exception("Missing Build 001 scene.");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(EdisonScenePath)==null||Resources.Load<TextAsset>("Geography/EdisonCenterline")==null)throw new System.Exception("Missing Build 003 Edison scene or source data.");
            if(Resources.Load<Material>("PreviewSurface")==null)throw new System.Exception("Missing preview material.");
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(SurveyScenePath)==null||Resources.Load<TextAsset>("Geography/PortHuronRoads")==null||Resources.Load<TextAsset>("Geography/OuterRoads")==null)throw new System.Exception("Missing Build 033 survey scene or road graph.");
            Debug.Log("Build 033 scenes, GIS road graph, Edison source data and material are present. Unity Play test required.");
        }
        [MenuItem("TBC Tools/Build Android test APK",priority=20)]
        public static void Android(){Build(BuildTarget.Android,MobileHandoff.AndroidPath);}
        [MenuItem("TBC Tools/Export iOS Xcode project",priority=21)]
        public static void IOS(){if(Build(BuildTarget.iOS,MobileHandoff.IOSPath))MobileHandoff.MarkExport();}
        static bool Build(BuildTarget target,string output){
            if(EditorApplication.isPlayingOrWillChangePlaymode){Debug.LogError("Stop Play before building.");return false;}
            Validate();
            if(!BuildPipeline.IsBuildTargetSupported(BuildPipeline.GetBuildTargetGroup(target),target))throw new System.Exception("Install the "+target+" build module in Unity Hub.");
            if(EditorUserBuildSettings.activeBuildTarget!=target){
                if(Application.isBatchMode)throw new System.Exception("Run Unity with -buildTarget "+target+" before using executeMethod.");
                EditorUtility.DisplayDialog("Switch build target","In Build Profiles switch to "+target+", then run this menu again.","OK");return false;
            }
            Harbor043Importer.Prepare();
            if(!MobileHandoff.Preflight())return false;
            if(target==BuildTarget.iOS&&Directory.Exists(output)&&Directory.GetFileSystemEntries(output).Length>0){
                if(Application.isBatchMode)throw new IOException("Move prior iOS export directory before building: "+output);
                EditorUtility.DisplayDialog("Previous export exists","Move the existing Builds/Build045/iOS folder out of the way before exporting again. The old export is preserved.","OK");return false;
            }
            PortAssetSetup.Prepare();Harbor043Importer.Prepare();
            // Keep preview identity separate without committing the entire PlayerSettings template.
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.FromBuildTargetGroup(BuildPipeline.GetBuildTargetGroup(target)), MobileHandoff.BundleId);
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            Harbor043Importer.ApplyIcon(BuildPipeline.GetBuildTargetGroup(target));
            PlayerSettings.bundleVersion="0.45.1";
            PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
            PlayerSettings.SplashScreen.show=false;PlayerSettings.SplashScreen.showUnityLogo=false;
            if(target==BuildTarget.Android){
                EditorUserBuildSettings.buildAppBundle=false;
                PlayerSettings.Android.bundleVersionCode=451;
            }
            if(target==BuildTarget.iOS){
                PlayerSettings.iOS.buildNumber="451";
                PlayerSettings.iOS.sdkVersion=iOSSdkVersion.DeviceSDK;
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Native preview target: "+target+" | "+Application.unityVersion+" | "+MobileHandoff.BundleId);
            var opts=new BuildPlayerOptions{scenes=new[]{SurveyScenePath,ScenePath,EdisonScenePath},target=target,locationPathName=output,options=target==BuildTarget.iOS?BuildOptions.None:BuildOptions.Development};
            var report=BuildPipeline.BuildPlayer(opts);
            if(report.summary.result!=BuildResult.Succeeded)throw new System.Exception("Build failed: "+report.summary.result);
            Debug.Log("Build succeeded: "+Path.GetFullPath(output)+" ("+report.summary.totalSize+" bytes)");
            if(target==BuildTarget.Android&&!Application.isBatchMode)EditorUtility.RevealInFinder(Path.GetFullPath(output));
            return true;
        }
        [MenuItem("TBC Tools/Assets/Save selected prefab as Clepto")]
        static void SaveClepto()=>SaveSlot("Characters/Clepto");
        [MenuItem("TBC Tools/Assets/Save selected prefab as TP")]
        static void SaveTP()=>SaveSlot("Characters/TP");
        [MenuItem("TBC Tools/Assets/Save selected prefab as Coupe")]
        static void SaveCoupe()=>SaveSlot("Vehicles/Coupe");
        [MenuItem("TBC Tools/Assets/Save selected prefab as Civilian 1")]
        static void SaveCivilian()=>SaveSlot("Characters/Civilian1");
        static void SaveSlot(string slot){
            var selected=Selection.activeGameObject;
            if(selected==null){EditorUtility.DisplayDialog("Select imported model","Select a calibrated model or prefab in the Hierarchy (root at feet, facing +Z).","OK");return;}
            string path="Assets/TBC/Resources/"+slot+".prefab";
            if(File.Exists(path)&&!EditorUtility.DisplayDialog("Replace preview asset?",path,"Replace","Cancel"))return;
            Directory.CreateDirectory(Path.GetDirectoryName(path));AssetDatabase.Refresh();
            var temp=Object.Instantiate(selected);temp.name=Path.GetFileNameWithoutExtension(path);temp.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            try{PrefabUtility.SaveAsPrefabAsset(temp,path);}finally{Object.DestroyImmediate(temp);}
            AssetDatabase.SaveAssets();Debug.Log("Saved preview asset to "+path+". Configure imported Animator parameters before gameplay.");
        }
    }
}
