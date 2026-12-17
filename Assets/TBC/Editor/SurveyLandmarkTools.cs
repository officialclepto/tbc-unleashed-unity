using System.IO;
using UnityEditor;
using UnityEngine;

namespace TBC.Preview.Editor
{
    public static class SurveyLandmarkTools
    {
        [MenuItem("TBC Tools/Build 015 Landmarks/Save selected as Poplar home")]
        static void Home()=>Save("PoplarHouse");
        [MenuItem("TBC Tools/Build 015 Landmarks/Save selected as Sperry")]
        static void Cinema()=>Save("Sperry");
        [MenuItem("TBC Tools/Build 015 Landmarks/Save selected as McMorran")]
        static void Arena()=>Save("McMorran");
        [MenuItem("TBC Tools/Build 015 Landmarks/Save selected as Edison statue")]
        static void Edison()=>Save("EdisonStatue");
        [MenuItem("TBC Tools/Build 015 Landmarks/Save selected as Lighthouse")]
        static void Lighthouse()=>Save("Lighthouse");
        [MenuItem("TBC Tools/Build 015 Landmarks/Save selected as DoubleTree")]
        static void Hotel()=>Save("DoubleTree");
        [MenuItem("TBC Tools/Build 015 Landmarks/Save selected as Edison depot")]
        static void Depot()=>Save("EdisonDepot");
        [MenuItem("TBC Tools/Build 015 Landmarks/Save selected as Twin bridges")]
        static void Bridge()=>Save("BlueWaterBridge");
        static void Save(string name){
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            var selection=Selection.activeGameObject;
            if(!selection){EditorUtility.DisplayDialog("Select calibrated model","Select your owned landmark in Hierarchy with scale in metres, origin at ground center, facing +Z.","OK");return;}
            string path="Assets/TBC/Resources/Landmarks/"+name+".prefab";
            if(File.Exists(path)){EditorUtility.DisplayDialog("Slot already installed","Existing owner landmark preserved. Rename/back up if you explicitly want to replace it.","OK");return;}
            if(!EditorUtility.DisplayDialog("Save local landmark?","Use only your own or appropriately licensed model. This changes your local Unity project and does not upload it.","Save","Cancel"))return;
            Directory.CreateDirectory(Path.GetDirectoryName(path));AssetDatabase.Refresh();
            var go=Object.Instantiate(selection);go.name=name;go.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            try{PrefabUtility.SaveAsPrefabAsset(go,path);}finally{Object.DestroyImmediate(go);}
            AssetDatabase.SaveAssets();
        }
    }
}
