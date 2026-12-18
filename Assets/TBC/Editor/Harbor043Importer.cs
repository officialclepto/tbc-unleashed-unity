using System.IO;
using UnityEditor;
using UnityEngine;
namespace TBC.Preview.Editor {
    public static class Harbor043Importer {
        const string Source="Assets/TBC/LocalLandmarks043",Dest="Assets/TBC/Resources/Harbor043";
        [MenuItem("TBC Tools/Assets/Install 043 Harborline local art")]
        public static void Install(){
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            Prepare(true);
            EditorUtility.DisplayDialog("Harborline","Branding import finished. Experimental landmark generation is suspended after the 043 visual regression. Existing source assets have not been deleted.","OK");
        }
        public static void Prepare(bool replace=false){
            if(!Directory.Exists(Source))return;
            Directory.CreateDirectory(Dest+"/Brand");AssetDatabase.Refresh();
            // No automatic landmark prefab generation until each model passes visual QA.
            // Keep the old conversion source and generated prefabs untouched.
            foreach(var n in new[]{"Logo","iOS","Android","AndroidForeground","AndroidBackground"}){
                string src=Source+"/Brand/"+n+".png",dst=Dest+"/Brand/"+n+".png";
                if(File.Exists(src)&&(!File.Exists(dst)||replace)){File.Copy(src,dst,true);AssetDatabase.ImportAsset(dst,ImportAssetOptions.ForceSynchronousImport);Texture(dst,false,false,n=="Logo"?2048:1024,true);}
            }
            AssetDatabase.SaveAssets();
        }
        [MenuItem("TBC Tools/Assets/Quarantine 043 generated landmarks")]
        static void Quarantine(){
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            string from=Dest+"/Landmarks";
            if(!AssetDatabase.IsValidFolder(from)){EditorUtility.DisplayDialog("043 recovery","No generated landmark folder is present. No files changed.","OK");return;}
            if(!Directory.Exists(Source)){Directory.CreateDirectory(Source);AssetDatabase.Refresh();}
            string to=AssetDatabase.GenerateUniqueAssetPath(Source+"/QuarantinedGeneratedLandmarks");
            string error=AssetDatabase.MoveAsset(from,to);
            if(!string.IsNullOrEmpty(error)){Debug.LogError("043 quarantine: "+error);return;}
            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("043 recovery","Generated prefabs preserved at "+to+". The normal 042 environment is used; source models and branding remain in place.","OK");
        }
        static Texture2D Texture(string path,bool linear,bool normal,int max,bool icon=false){
            if(!File.Exists(path))return null;
            var i=AssetImporter.GetAtPath(path) as TextureImporter;
            if(i){
                i.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;i.sRGBTexture=!linear;
                i.maxTextureSize=max;i.mipmapEnabled=!icon;i.textureCompression=icon?TextureImporterCompression.Uncompressed:TextureImporterCompression.Compressed;i.isReadable=icon;i.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        public static void ApplyIcon(BuildTargetGroup group){
            var t=AssetDatabase.LoadAssetAtPath<Texture2D>(Dest+"/Brand/"+(group==BuildTargetGroup.iOS?"iOS":"Android")+".png");
            if(!t)return;
            // Populate platform-specific icon kinds, including iOS marketing and Android adaptive layers.
            var named=UnityEditor.Build.NamedBuildTarget.FromBuildTargetGroup(group);
            foreach(var kind in PlayerSettings.GetSupportedIconKinds(named)){
                var icons=PlayerSettings.GetPlatformIcons(named,kind);
                foreach(var icon in icons){var layers=new Texture2D[icon.maxLayerCount];for(int i=0;i<layers.Length;i++)layers[i]=t;
                    if(group==BuildTargetGroup.Android&&layers.Length==2){layers[0]=AssetDatabase.LoadAssetAtPath<Texture2D>(Dest+"/Brand/AndroidBackground.png")??t;layers[1]=AssetDatabase.LoadAssetAtPath<Texture2D>(Dest+"/Brand/AndroidForeground.png")??t;}
                    icon.SetTextures(layers);}
                PlayerSettings.SetPlatformIcons(named,kind,icons);
            }
            Debug.Log("043 mobile icon applied: "+group);
        }
        [MenuItem("TBC Tools/Assets/Bind selected living room prefab (043)")]
        static void BindRoom(){
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            var selected=Selection.activeGameObject;
            if(!selected){EditorUtility.DisplayDialog("Select room","Select a furniture-only living room prefab or grouped furniture in your imported package. Do not select the entire demo scene.","OK");return;}
            Directory.CreateDirectory(Dest+"/Interiors");AssetDatabase.Refresh();
            var path=Dest+"/Interiors/LivingRoom.prefab";
            if(File.Exists(path)&&!EditorUtility.DisplayDialog("Replace local room?",path,"Replace","Cancel"))return;
            var inst=Object.Instantiate(selected);try{inst.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);PrefabUtility.SaveAsPrefabAsset(inst,path);}finally{Object.DestroyImmediate(inst);}
            AssetDatabase.SaveAssets();
        }
    }
}
