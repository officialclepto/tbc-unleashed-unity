using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using Object=UnityEngine.Object;

namespace TBC.Preview.Editor
{
    public static class LandmarkDetail044Importer
    {
        static string Source(string name)=>"Assets/TBC/LocalLandmarks043/City044/"+name;
        static string Destination(string name)=>"Assets/TBC/Resources/"+LandmarkDetail044.Prefix+name;
        static bool Finite(float f)=>!float.IsNaN(f)&&!float.IsInfinity(f);
        static float ReadFinite(BinaryReader r){
            float f=r.ReadSingle();if(!Finite(f)||Mathf.Abs(f)>10)throw new InvalidDataException("Invalid mesh coordinate.");return f;
        }
        static Mesh LoadMesh(string path,int maxTriangles,string name){
            using(var stream=File.OpenRead(path))using(var reader=new BinaryReader(stream)){
                if(reader.ReadUInt32()!=0x31434254)throw new InvalidDataException("Wrong landmark pack header.");
                int n=reader.ReadInt32(),count=reader.ReadInt32();
                if(n<3||n>160000||count<3||count%3!=0||count/3>maxTriangles||stream.Length!=12L+32L*n+4L*count)
                    throw new InvalidDataException("Wrong mesh size or budget.");
                var positions=new Vector3[n];var normals=new Vector3[n];var uv=new Vector2[n];var triangles=new int[count];
                for(int i=0;i<n;i++){
                    positions[i]=new Vector3(ReadFinite(reader),ReadFinite(reader),ReadFinite(reader));
                    normals[i]=new Vector3(ReadFinite(reader),ReadFinite(reader),ReadFinite(reader));
                    if(normals[i].sqrMagnitude<.90f||normals[i].sqrMagnitude>1.1f)throw new InvalidDataException("Invalid surface normal.");
                    uv[i]=new Vector2(ReadFinite(reader),ReadFinite(reader));
                }
                for(int i=0;i<count;i++){int k=reader.ReadInt32();if(k<0||k>=n)throw new InvalidDataException("Invalid mesh index.");triangles[i]=k;}
                var mesh=new Mesh{name=Path.GetFileNameWithoutExtension(path),indexFormat=n>65535?IndexFormat.UInt32:IndexFormat.UInt16};
                mesh.vertices=positions;mesh.normals=normals;mesh.uv=uv;mesh.triangles=triangles;mesh.RecalculateBounds();
                if(!LandmarkDetail044.ValidBounds(mesh.bounds,name)){Object.DestroyImmediate(mesh);throw new InvalidDataException("Landmark bounds do not match the approved conversion.");}
                return mesh;
            }
        }
        [MenuItem("TBC Tools/Assets/044 Landmarks/Install Sperry")] static void InstallSperry()=>Install("Sperry");
        [MenuItem("TBC Tools/Assets/044 Landmarks/Install McMorran")] static void InstallArena()=>Install("McMorran");
        [MenuItem("TBC Tools/Assets/044 Landmarks/Install Bank")] static void InstallBank()=>Install("Bank");
        [MenuItem("TBC Tools/Assets/044 Landmarks/Disable Sperry")] static void DisableSperry()=>Disable("Sperry");
        [MenuItem("TBC Tools/Assets/044 Landmarks/Disable McMorran")] static void DisableArena()=>Disable("McMorran");
        [MenuItem("TBC Tools/Assets/044 Landmarks/Disable Bank")] static void DisableBank()=>Disable("Bank");
        static void Install(string name){
            string source=Source(name),destination=Destination(name);
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(Directory.Exists(destination)){EditorUtility.DisplayDialog("Landmark detail","Already installed, or an earlier installation is present. Use the matching Disable command first to preserve it before reinstalling.","OK");return;}
            Mesh near=null,mid=null;GameObject root=null;bool created=false;
            try{
                if(!File.Exists(source+"/Near.bytes")||!File.Exists(source+"/Distance.bytes")||!File.Exists(source+"/Color.png"))
                    throw new IOException("Extract the new visual polish ZIP into the Unity project root. The City044 landmark source folder is missing.");
                near=LoadMesh(source+"/Near.bytes",130000,name);mid=LoadMesh(source+"/Distance.bytes",22000,name);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                string sourceTexture=source+"/Color.png";
                var ti=AssetImporter.GetAtPath(sourceTexture) as TextureImporter;
                if(ti==null)throw new IOException("Landmark color texture did not import.");
                ti.textureType=TextureImporterType.Default;ti.sRGBTexture=true;ti.mipmapEnabled=true;
                ti.maxTextureSize=2048;ti.textureCompression=TextureImporterCompression.Compressed;ti.isReadable=false;ti.SaveAndReimport();
                var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(sourceTexture);
                var shader=Shader.Find("Universal Render Pipeline/Lit");
                if(!shader||!tex)throw new IOException("URP Lit or landmark texture missing.");
                Directory.CreateDirectory(destination);created=true;AssetDatabase.Refresh();
                AssetDatabase.CreateAsset(near,destination+"/Near.asset");AssetDatabase.CreateAsset(mid,destination+"/Distance.asset");
                var mat=new Material(shader){name=name+" owner facade",mainTexture=tex,color=Color.white};
                mat.SetFloat("_Metallic",0);mat.SetFloat("_Smoothness",.22f);
                AssetDatabase.CreateAsset(mat,destination+"/Building.mat");
                root=new GameObject(name+" detail (owner artwork)");
                MeshRenderer Child(string childName,Mesh mesh){
                    var child=new GameObject(childName);child.transform.SetParent(root.transform,false);
                    child.AddComponent<MeshFilter>().sharedMesh=mesh;
                    var render=child.AddComponent<MeshRenderer>();render.sharedMaterial=mat;return render;
                }
                var n=Child("Near",near);var m=Child("Distance",mid);
                var lod=root.AddComponent<LODGroup>();
                // Keep the detailed facade close to the player; use the lighter mesh at distance.
                lod.SetLODs(new[]{new LOD(.12f,new Renderer[]{n}),new LOD(.003f,new Renderer[]{m})});lod.RecalculateBounds();
                if(!LandmarkDetail044.Valid(root,name))throw new InvalidDataException("Preview hierarchy failed validation.");
                var prefab=PrefabUtility.SaveAsPrefabAsset(root,destination+"/Building.prefab");
                if(!LandmarkDetail044.Valid(prefab,name))throw new IOException("Prefab failed final validation.");
                AssetDatabase.SaveAssets();
                Selection.activeObject=prefab;EditorGUIUtility.PingObject(prefab);
                EditorUtility.DisplayDialog("Landmark detail installed","The textured facade is ready. Press Play and visit the building to verify. Disable it to return to the existing building.","OK");
            }catch(Exception ex){
                Debug.LogError("Landmark detail: "+ex.Message);
                if(created&&AssetDatabase.IsValidFolder(destination))
                    AssetDatabase.MoveAsset(destination,AssetDatabase.GenerateUniqueAssetPath(source+"/IncompleteGenerated"));
                EditorUtility.DisplayDialog("Landmark not installed",ex.Message+"\nThe recovered world remains available.","OK");
            }finally{
                if(root)Object.DestroyImmediate(root);
                if(near&&!AssetDatabase.Contains(near))Object.DestroyImmediate(near);
                if(mid&&!AssetDatabase.Contains(mid))Object.DestroyImmediate(mid);
            }
        }
        static void Disable(string name){
            string source=Source(name),destination=Destination(name);
            if(EditorApplication.isPlayingOrWillChangePlaymode||!AssetDatabase.IsValidFolder(destination))return;
            Directory.CreateDirectory(source);AssetDatabase.Refresh();
            string to=AssetDatabase.GenerateUniqueAssetPath(source+"/DisabledGenerated");
            string error=AssetDatabase.MoveAsset(destination,to);
            if(!string.IsNullOrEmpty(error)){Debug.LogError(error);return;}
            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("Landmark detail disabled","The original model and generated assets are preserved locally. The next Play uses the previous building.","OK");
        }
    }
}
