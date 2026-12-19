using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace TBC.Preview.Editor
{
    public static class BridgeDetail048Importer
    {
        const string Source="Assets/TBC/LocalLandmarks043/Bridge048";
        const string Destination="Assets/TBC/Resources/Harbor043/Approved/Bridge048";
        static float F(BinaryReader r){float v=r.ReadSingle();if(!BridgeDetail048.Finite(v)||Mathf.Abs(v)>1000)throw new InvalidDataException("Non-finite/out-of-range vertex data.");return v;}
        static Mesh Load(string name,bool arch,bool near){
            using(var s=File.OpenRead(Source+"/"+name+".bytes"))using(var r=new BinaryReader(s)){
                if(r.ReadUInt32()!=0x31434254)throw new InvalidDataException("Bridge mesh header mismatch.");
                int n=r.ReadInt32(),count=r.ReadInt32();
                if(n<3||n>240000||count<3||count%3!=0||count/3>BridgeDetail048.Budget(arch,near)||s.Length!=12L+32L*n+4L*count)throw new InvalidDataException("Bridge mesh size/budget mismatch.");
                var p=new Vector3[n];var normal=new Vector3[n];var uv=new Vector2[n];var idx=new int[count];
                for(int i=0;i<n;i++){p[i]=new Vector3(F(r),F(r),F(r));normal[i]=new Vector3(F(r),F(r),F(r));uv[i]=new Vector2(F(r),F(r));if(normal[i].sqrMagnitude<.90f||normal[i].sqrMagnitude>1.1f)throw new InvalidDataException("Invalid bridge normal.");}
                for(int i=0;i<count;i++){idx[i]=r.ReadInt32();if(idx[i]<0||idx[i]>=n)throw new InvalidDataException("Bridge index outside mesh.");}
                // Validate the exact same clearance envelope used when deriving the mesh.
                float lane=BridgeDetail048.Width(arch)*.41f;
                for(int i=0;i<count;i+=3){
                    Vector3 a=p[idx[i]],b=p[idx[i+1]],c=p[idx[i+2]];
                    if(Mathf.Max(a.y,Mathf.Max(b.y,c.y))>26.27f&&Mathf.Min(a.y,Mathf.Min(b.y,c.y))<33.45f
                        &&Mathf.Min(a.z,Mathf.Min(b.z,c.z))<lane&&Mathf.Max(a.z,Mathf.Max(b.z,c.z))>-lane)
                        throw new InvalidDataException("Bridge visual crosses traffic clearance.");
                }
                var m=new Mesh{name=name,indexFormat=n>65535?IndexFormat.UInt32:IndexFormat.UInt16};
                m.vertices=p;m.normals=normal;m.uv=uv;m.triangles=idx;m.RecalculateBounds();m.RecalculateTangents();
                if(!BridgeDetail048.ValidBounds(m.bounds,arch)){Object.DestroyImmediate(m);throw new InvalidDataException("Bridge bounds failed approved fit.");}return m;
            }
        }
        static Texture2D Tex(string name,bool normal,bool linear){
            string path=Source+"/"+name+".png";var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            if(!importer)throw new IOException("Missing bridge texture: "+name);
            importer.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
            importer.sRGBTexture=!normal&&!linear;importer.alphaSource=TextureImporterAlphaSource.FromInput;importer.alphaIsTransparency=false;importer.mipmapEnabled=true;importer.maxTextureSize=2048;
            importer.textureCompression=TextureImporterCompression.Compressed;importer.isReadable=false;importer.SaveAndReimport();
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);if(!texture)throw new IOException("Bridge texture failed import.");return texture;
        }
        [MenuItem("TBC Tools/Assets/048 Bridge/Install owner Blue Water Bridge")]
        public static void Install(){
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(Directory.Exists(Destination)){EditorUtility.DisplayDialog("048 Bridge","An approved slot already exists. Disable it before replacing. No files changed.","OK");return;}
            var meshes=new Mesh[4];bool made=false;
            try{
                int i=0;foreach(bool arch in new[]{true,false})foreach(bool near in new[]{true,false})meshes[i++]=Load((arch?"Arch":"Truss")+(near?"Near":"Distance"),arch,near);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                var color=Tex("Color",false,false);var normal=Tex("Normal",true,true);var mask=Tex("MetalSmooth",false,true);
                var shader=Shader.Find("Universal Render Pipeline/Lit");if(!shader)throw new IOException("URP Lit shader unavailable.");
                Directory.CreateDirectory(Destination);made=true;AssetDatabase.Refresh();
                var mat=new Material(shader){name="048 owner bridge PBR",mainTexture=color,color=Color.white};
                mat.SetTexture("_BaseMap",color);mat.SetTexture("_BumpMap",normal);mat.EnableKeyword("_NORMALMAP");
                mat.SetTexture("_MetallicGlossMap",mask);mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                mat.SetFloat("_Metallic",1);mat.SetFloat("_Smoothness",.75f);mat.SetFloat("_BumpScale",.65f);mat.SetFloat("_Cull",0);
                AssetDatabase.CreateAsset(mat,Destination+"/BridgePBR.mat");
                for(i=0;i<meshes.Length;i++)AssetDatabase.CreateAsset(meshes[i],Destination+"/"+meshes[i].name+".asset");
                for(i=0;i<2;i++){
                    bool arch=i==0;string name=arch?"Arch":"Truss";var root=new GameObject(name);
                    try{
                        Renderer Child(string childName,Mesh mesh){
                            var go=new GameObject(childName);go.transform.SetParent(root.transform,false);
                            go.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.AddComponent<MeshRenderer>();
                            renderer.sharedMaterial=mat;renderer.shadowCastingMode=ShadowCastingMode.Off;return renderer;
                        }
                        var nearRenderer=Child("Near",meshes[i*2]);var distanceRenderer=Child("Distance",meshes[i*2+1]);
                        var lod=root.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.55f,new[]{nearRenderer}),new LOD(.00001f,new[]{distanceRenderer})});lod.RecalculateBounds();
                        if(!BridgeDetail048.Valid(root,arch))throw new InvalidDataException("Bridge hierarchy validation failed.");
                        var prefab=PrefabUtility.SaveAsPrefabAsset(root,Destination+"/"+name+".prefab");
                        if(!BridgeDetail048.Valid(prefab,arch))throw new IOException("Saved bridge prefab failed validation.");
                    }finally{Object.DestroyImmediate(root);}
                }
                AssetDatabase.SaveAssets();
                EditorUtility.DisplayDialog("048 Bridge installed","Both owner spans are fitted to the existing game decks. Press Play and inspect the riverwalk and both crossings. The original source and physics stay intact. Disable returns to the procedural bridge.","OK");
            }catch(Exception ex){
                Debug.LogError("048 Bridge: "+ex.Message);
                if(made&&AssetDatabase.IsValidFolder(Destination)){
                    string error=AssetDatabase.MoveAsset(Destination,AssetDatabase.GenerateUniqueAssetPath(Source+"/IncompleteGenerated"));
                    if(!string.IsNullOrEmpty(error))Debug.LogError(error);
                }
                EditorUtility.DisplayDialog("048 Bridge not installed",ex.Message+"\nExisting fallback remains available.","OK");
            }finally{foreach(var m in meshes)if(m&&!AssetDatabase.Contains(m))Object.DestroyImmediate(m);}
        }
        [MenuItem("TBC Tools/Assets/048 Bridge/Disable owner bridge (keep source)")]
        static void Disable(){
            if(EditorApplication.isPlayingOrWillChangePlaymode||!AssetDatabase.IsValidFolder(Destination))return;
            Directory.CreateDirectory(Source);AssetDatabase.Refresh();string error=AssetDatabase.MoveAsset(Destination,AssetDatabase.GenerateUniqueAssetPath(Source+"/DisabledGenerated"));
            if(!string.IsNullOrEmpty(error)){Debug.LogError(error);return;}AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("048 Bridge disabled","Owner bridge data preserved; next Play uses the original structures.","OK");
        }
        [MenuItem("TBC Tools/Assets/048 Bridge/Audit both bridge slots")]
        static void Audit(){
            string report="Arch: "+(BridgeDetail048.Load(true)?"APPROVED":"FALLBACK")+"\nTruss: "+(BridgeDetail048.Load(false)?"APPROVED":"FALLBACK");
            Debug.Log("048 bridge audit: "+report);EditorUtility.DisplayDialog("048 Bridge audit",report,"OK");
        }
    }
}
