using System.IO;
using UnityEditor;
using UnityEngine;
namespace TBC.Preview.Editor {
    public static class Harbor043Importer {
        const string Source="Assets/TBC/LocalLandmarks043",Dest="Assets/TBC/Resources/Harbor043";
        static readonly string[] Names={"BlueWaterBridge","Lighthouse","Bank","Sperry","EdisonStatue","PoplarHouse","McMorran"};
        [MenuItem("TBC Tools/Assets/Install 043 Harborline local art")]
        public static void Install(){
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            Prepare(true);
            EditorUtility.DisplayDialog("Harborline","Local landmark and branding import finished. Read Console for the exact installed slots. Play test before exporting.","OK");
        }
        public static void Prepare(bool replace=false){
            if(!Directory.Exists(Source))return;
            Directory.CreateDirectory(Dest+"/Landmarks");Directory.CreateDirectory(Dest+"/Materials");Directory.CreateDirectory(Dest+"/Brand");AssetDatabase.Refresh();
            foreach(var n in Names){
                var prefabPath=Dest+"/Landmarks/"+n+".prefab";
                if(!replace&&File.Exists(prefabPath))continue;
                var modelPath=Source+"/"+n+"/Model.fbx";
                if(!File.Exists(modelPath)){Debug.LogWarning("043 local model missing: "+n);continue;}
                var imp=AssetImporter.GetAtPath(modelPath) as ModelImporter;
                if(imp){imp.importAnimation=false;imp.importCameras=false;imp.importLights=false;imp.isReadable=false;imp.materialImportMode=ModelImporterMaterialImportMode.None;imp.meshCompression=ModelImporterMeshCompression.Medium;imp.SaveAndReimport();}
                var model=AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                if(!MobileHandoff.HasGeometry(model)){Debug.LogWarning("043 no valid mesh: "+n);continue;}
                var shader=Shader.Find("Universal Render Pipeline/Lit");if(!shader)shader=Shader.Find("Standard");
                if(!shader){Debug.LogError("No supported landmark shader.");continue;}
                var matPath=Dest+"/Materials/"+n+".mat";
                var mat=AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if(!mat){mat=new Material(shader);AssetDatabase.CreateAsset(mat,matPath);}
                var albedo=Texture(Source+"/"+n+"/Albedo.jpg",false,false,2048);
                var normal=Texture(Source+"/"+n+"/Normal.png",true,true,1024);
                var metal=Texture(Source+"/"+n+"/MetallicSmoothness.png",true,false,1024);
                if(mat.HasProperty("_BaseMap"))mat.SetTexture("_BaseMap",albedo);
                if(mat.HasProperty("_MainTex"))mat.SetTexture("_MainTex",albedo);
                mat.SetColor("_Color",Color.white);
                if(mat.HasProperty("_BaseColor"))mat.SetColor("_BaseColor",Color.white);
                if(normal){mat.SetTexture("_BumpMap",normal);mat.EnableKeyword("_NORMALMAP");}
                if(metal){mat.SetTexture("_MetallicGlossMap",metal);mat.EnableKeyword("_METALLICSPECGLOSSMAP");mat.EnableKeyword("_METALLICGLOSSMAP");}
                if(mat.HasProperty("_Smoothness"))mat.SetFloat("_Smoothness",.72f);
                if(mat.HasProperty("_Metallic"))mat.SetFloat("_Metallic",.1f);
                EditorUtility.SetDirty(mat);
                var instance=(GameObject)PrefabUtility.InstantiatePrefab(model);
                try{
                    foreach(var renderer in instance.GetComponentsInChildren<Renderer>(true)){
                        var mats=renderer.sharedMaterials;for(int i=0;i<mats.Length;i++)mats[i]=mat;renderer.sharedMaterials=mats;
                    }
                    instance.name=n;PrefabUtility.SaveAsPrefabAsset(instance,prefabPath);
                    Debug.Log("043 installed "+n);
                }finally{Object.DestroyImmediate(instance);}
            }
            foreach(var n in new[]{"Logo","iOS","Android","AndroidForeground","AndroidBackground"}){
                string src=Source+"/Brand/"+n+".png",dst=Dest+"/Brand/"+n+".png";
                if(File.Exists(src)&&(!File.Exists(dst)||replace)){File.Copy(src,dst,true);AssetDatabase.ImportAsset(dst,ImportAssetOptions.ForceSynchronousImport);Texture(dst,false,false,n=="Logo"?2048:1024,true);}
            }
            AssetDatabase.SaveAssets();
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
