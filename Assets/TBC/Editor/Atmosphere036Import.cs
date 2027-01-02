using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
namespace TBC.Preview.Editor
{
    // Install a compact derivative of the owner's CC0 tree, floor and HDRIs.
    // Generated data lives locally; source shaders and the installer are versioned.
    public static class Atmosphere036Import
    {
        const string Local="Assets/TBC/Resources/Atmosphere036";
        static readonly string[] Files={"TreeLOD0.fbx","TreeLOD1.fbx","Textures/Bark.jpg","Textures/BarkNormal.exr","Textures/Canopy.png","Textures/ForestFloor.jpg","Textures/ForestFloorNormal.exr","Textures/ClearSky.exr","Textures/OvercastSky.exr"};
        [MenuItem("TBC Tools/Assets/Import Build 036 environment pack")]
        static void Import(){
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            string zip=EditorUtility.OpenFilePanel("Choose TBC-036-Environment.zip","","zip");
            if(string.IsNullOrEmpty(zip))return;
            try{
                using(var stream=new ZipArchive(File.OpenRead(zip),ZipArchiveMode.Read)){
                    foreach(var path in Files){
                        var e=stream.GetEntry(path);
                        if(e==null||e.Length<=0||e.Length>16*1024*1024)throw new IOException("Missing or invalid "+path);
                    }
                    foreach(var path in Files){
                        string dest=Local+"/"+path;Directory.CreateDirectory(Path.GetDirectoryName(dest));
                        using(var input=stream.GetEntry(path).Open())using(var output=File.Create(dest))input.CopyTo(output);
                    }
                }
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                foreach(string file in Files)if(file.EndsWith(".fbx")){
                    var mi=AssetImporter.GetAtPath(Local+"/"+file) as ModelImporter;
                    if(mi){mi.importAnimation=false;mi.importCameras=false;mi.importLights=false;mi.materialImportMode=ModelImporterMaterialImportMode.None;mi.SaveAndReimport();}
                }else{
                    var ti=AssetImporter.GetAtPath(Local+"/"+file) as TextureImporter;if(!ti)continue;
                    bool sky=file.EndsWith("Sky.exr"),normal=file.EndsWith("Normal.exr"),leaf=file.EndsWith("Canopy.png");
                    ti.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
                    ti.sRGBTexture=!normal&&!sky;ti.alphaIsTransparency=leaf;ti.mipMapsPreserveCoverage=leaf;ti.alphaTestReferenceValue=.42f;ti.maxTextureSize=sky?1024:512;
                    ti.mipmapEnabled=!sky;ti.wrapMode=leaf?TextureWrapMode.Clamp:TextureWrapMode.Repeat;ti.filterMode=FilterMode.Bilinear;
                    if(sky)ti.textureCompression=TextureImporterCompression.Uncompressed;
                    ti.SaveAndReimport();
                }
                var bark=MakeMaterial("Bark","Universal Render Pipeline/Lit","Bark.jpg");
                bark.SetTexture("_BumpMap",Tex("BarkNormal.exr"));bark.EnableKeyword("_NORMALMAP");bark.SetFloat("_BumpScale",.8f);bark.SetFloat("_Smoothness",.22f);bark.enableInstancing=true;
                var canopy=MakeMaterial("Canopy","TBC/Atmosphere036/Canopy","Canopy.png");canopy.enableInstancing=true;
                var floor=MakeMaterial("ForestFloor","Universal Render Pipeline/Lit","ForestFloor.jpg");floor.SetTexture("_BumpMap",Tex("ForestFloorNormal.exr"));floor.EnableKeyword("_NORMALMAP");floor.SetFloat("_Smoothness",.16f);floor.SetTextureScale("_BaseMap",Vector2.one*2);floor.SetTextureScale("_BumpMap",Vector2.one*2);
                var root=new GameObject("Tree036");try{
                    var lods=new LOD[2];
                    for(int i=0;i<2;i++){
                        var src=AssetDatabase.LoadAssetAtPath<GameObject>(Local+"/TreeLOD"+i+".fbx");
                        if(!src)throw new IOException("Failed to import TreeLOD"+i);
                        var item=(GameObject)PrefabUtility.InstantiatePrefab(src);item.transform.SetParent(root.transform,false);
                        var renderers=item.GetComponentsInChildren<Renderer>();
                        if(renderers.Length<2)throw new IOException("Expected bark and canopy meshes");
                        foreach(var r in renderers){
                            bool leaf=r.name.IndexOf("Canopy",StringComparison.OrdinalIgnoreCase)>=0;
                            r.sharedMaterials=Enumerable.Repeat(leaf?canopy:bark,Mathf.Max(1,r.sharedMaterials.Length)).ToArray();
                            r.shadowCastingMode=i==1?ShadowCastingMode.Off:ShadowCastingMode.On;
                            r.receiveShadows=true;
                        }
                        lods[i]=new LOD(i==0?.07f:.012f,renderers);
                    }
                    var group=root.AddComponent<LODGroup>();group.SetLODs(lods);group.RecalculateBounds();
                    PrefabUtility.SaveAsPrefabAsset(root,Local+"/Tree036.prefab");
                }finally{UnityEngine.Object.DestroyImmediate(root);}
                AssetDatabase.SaveAssets();AssetDatabase.Refresh();
                EditorUtility.DisplayDialog("Environment ready","Two HDRI skies, optimized two-LOD tree and forest floor are installed. Enter Build 036 and compare weather/quality modes.","OK");
            }catch(Exception ex){Debug.LogException(ex);EditorUtility.DisplayDialog("Environment import failed",ex.Message,"OK");}
        }
        static Texture2D Tex(string n)=>AssetDatabase.LoadAssetAtPath<Texture2D>(Local+"/Textures/"+n);
        static Material MakeMaterial(string name,string shader,string texture){
            string path=Local+"/"+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);var selected=Shader.Find(shader);
            if(!selected)throw new IOException("Shader unavailable: "+shader);
            if(!mat){mat=new Material(selected);AssetDatabase.CreateAsset(mat,path);}else mat.shader=selected;
            mat.SetTexture("_BaseMap",Tex(texture));EditorUtility.SetDirty(mat);return mat;
        }
    }
}
