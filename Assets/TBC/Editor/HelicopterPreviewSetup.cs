using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TBC.Preview.Editor
{
    // A visual slot only; original airframe and independently modeled rotors remain intact.
    public static class HelicopterPreviewSetup
    {
        const string Source="Assets/TBC/LegacyImported/flight-1.glb";
        const string Target="Assets/TBC/Resources/Vehicles/Helicopter.prefab";
        [MenuItem("TBC Tools/Legacy Models/6 - Activate original helicopter preview")]
        public static void Activate(){
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(File.Exists(Target)){EditorUtility.DisplayDialog("Already activated","Existing helicopter slot preserved.","OK");return;}
            var src=AssetDatabase.LoadAssetAtPath<GameObject>(Source);
            if(!src){EditorUtility.DisplayDialog("Helicopter not imported","Use Legacy Models steps 1–3 to stage/import flight-1.glb, then retry. Existing assets are preserved.","OK");return;}
            if(!EditorUtility.DisplayDialog("Activate helicopter visual?","Creates a local visual prefab using your original helicopter GLB. Confirm reuse rights. Flight controls are not yet implemented.","Activate","Cancel"))return;
            var scene=EditorSceneManager.NewPreviewScene();GameObject root=null;
            try{
                Directory.CreateDirectory(Path.GetDirectoryName(Target));AssetDatabase.Refresh();
                root=new GameObject("Helicopter");SceneManager.MoveGameObjectToScene(root,scene);
                var pivot=new GameObject("Calibration").transform;pivot.SetParent(root.transform,false);
                var model=UnityEngine.Object.Instantiate(src,pivot,false);
                if(!Find(model.transform,"Airframe")||!Find(model.transform,"Main Rotor")||!Find(model.transform,"Tail Rotor"))
                    throw new InvalidOperationException("Expected independent airframe and rotor nodes were not found. Inspect the staged helicopter.");
                var b=BoundsOf(model);
                float factor=Mathf.Min(9.8f/Mathf.Max(.001f,Mathf.Max(b.size.x,b.size.z)),3.2f/Mathf.Max(.001f,b.size.y));
                pivot.localScale=Vector3.one*factor;b=BoundsOf(model);pivot.localPosition=new Vector3(-b.center.x,-b.min.y,-b.center.z);
                foreach(var c in root.GetComponentsInChildren<Collider>(true))c.enabled=false;
                if(!PrefabUtility.SaveAsPrefabAsset(root,Target))throw new IOException("Could not save helicopter slot.");
                AssetDatabase.SaveAssets();Debug.Log("Original helicopter visual activated. Find it on the amber Poplar helipad in Build 007. Flight controls are future work.");
            }catch(Exception ex){Debug.LogError("Helicopter preview setup: "+ex.Message);}
            finally{if(root)UnityEngine.Object.DestroyImmediate(root);EditorSceneManager.ClosePreviewScene(scene);}
        }
        static Bounds BoundsOf(GameObject model){
            var renderers=model.GetComponentsInChildren<Renderer>(true);if(renderers.Length==0)throw new InvalidOperationException("No imported renderer.");
            var b=renderers[0].bounds;foreach(var r in renderers)b.Encapsulate(r.bounds);return b;
        }
        static Transform Find(Transform model,string name){
            string key=name.Replace(" ","").Replace("_","").ToLowerInvariant();
            foreach(var t in model.GetComponentsInChildren<Transform>(true))
                if(t.name.Replace(" ","").Replace("_","").ToLowerInvariant()==key)return t;
            return null;
        }
    }
}
