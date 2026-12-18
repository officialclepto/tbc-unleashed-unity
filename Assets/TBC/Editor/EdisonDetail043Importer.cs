using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using Object=UnityEngine.Object;

namespace TBC.Preview.Editor
{
    public static class EdisonDetail043Importer
    {
        const string Source="Assets/TBC/LocalLandmarks043/EdisonDetail";
        const string Destination="Assets/TBC/Resources/Harbor043/Approved/EdisonDetail";
        static bool Finite(float f)=>!float.IsNaN(f)&&!float.IsInfinity(f);
        static float ReadFinite(BinaryReader r){
            float f=r.ReadSingle();if(!Finite(f)||Mathf.Abs(f)>10)throw new InvalidDataException("Invalid mesh coordinate.");return f;
        }
        static Mesh LoadMesh(string path,int maxTriangles){
            using(var stream=File.OpenRead(path))using(var reader=new BinaryReader(stream)){
                if(reader.ReadUInt32()!=0x31434254)throw new InvalidDataException("Wrong Edison pack header.");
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
                if(!EdisonDetail043.ValidBounds(mesh.bounds)){Object.DestroyImmediate(mesh);throw new InvalidDataException("Edison must stand upright and sit on the ground.");}
                return mesh;
            }
        }
        [MenuItem("TBC Tools/Assets/Install detailed Edison statue (043 polish)")]
        public static void Install(){
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(Directory.Exists(Destination)){EditorUtility.DisplayDialog("Edison detail","Already installed, or an earlier installation is present. Use Disable detailed Edison statue first to preserve it before reinstalling.","OK");return;}
            Mesh near=null,mid=null;GameObject root=null;bool created=false;
            try{
                if(!File.Exists(Source+"/EdisonMesh.bytes")||!File.Exists(Source+"/EdisonLod.bytes")||!File.Exists(Source+"/EdisonColor.png"))
                    throw new IOException("Extract the new visual polish ZIP into the Unity project root. The EdisonDetail source folder is missing.");
                near=LoadMesh(Source+"/EdisonMesh.bytes",125000);mid=LoadMesh(Source+"/EdisonLod.bytes",22000);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                string sourceTexture=Source+"/EdisonColor.png";
                var ti=AssetImporter.GetAtPath(sourceTexture) as TextureImporter;
                if(ti==null)throw new IOException("Edison color texture did not import.");
                ti.textureType=TextureImporterType.Default;ti.sRGBTexture=true;ti.mipmapEnabled=true;
                ti.maxTextureSize=2048;ti.textureCompression=TextureImporterCompression.Compressed;ti.isReadable=false;ti.SaveAndReimport();
                var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(sourceTexture);
                var shader=Shader.Find("Universal Render Pipeline/Lit");
                if(!shader||!tex)throw new IOException("URP Lit or Edison texture missing.");
                Directory.CreateDirectory(Destination);created=true;AssetDatabase.Refresh();
                AssetDatabase.CreateAsset(near,Destination+"/Near.asset");AssetDatabase.CreateAsset(mid,Destination+"/Distance.asset");
                var mat=new Material(shader){name="Edison owner patina and granite",mainTexture=tex,color=Color.white};
                mat.SetFloat("_Metallic",.12f);mat.SetFloat("_Smoothness",.27f);
                AssetDatabase.CreateAsset(mat,Destination+"/Edison.mat");
                root=new GameObject("Edison detail (owner artwork)");
                MeshRenderer Child(string name,Mesh mesh){
                    var child=new GameObject(name);child.transform.SetParent(root.transform,false);
                    child.AddComponent<MeshFilter>().sharedMesh=mesh;
                    var render=child.AddComponent<MeshRenderer>();render.sharedMaterial=mat;return render;
                }
                var n=Child("Near",near);var m=Child("Distance",mid);
                var lod=root.AddComponent<LODGroup>();
                // Keep the original detailed sculpture close to the player; use the lighter mesh at distance.
                lod.SetLODs(new[]{new LOD(.10f,new Renderer[]{n}),new LOD(.007f,new Renderer[]{m})});lod.RecalculateBounds();
                if(!EdisonDetail043.Valid(root))throw new InvalidDataException("Preview hierarchy failed validation.");
                var prefab=PrefabUtility.SaveAsPrefabAsset(root,Destination+"/Statue.prefab");
                if(!EdisonDetail043.Valid(prefab))throw new IOException("Prefab failed final validation.");
                AssetDatabase.SaveAssets();
                Selection.activeObject=prefab;EditorGUIUtility.PingObject(prefab);
                EditorUtility.DisplayDialog("Edison detail installed","Original statue and pedestal are ready. Press Play and visit the Edison Plaza to verify. The old statue will return if this isolated asset is disabled.","OK");
            }catch(Exception ex){
                Debug.LogError("Edison detail: "+ex.Message);
                if(created&&AssetDatabase.IsValidFolder(Destination))
                    AssetDatabase.MoveAsset(Destination,AssetDatabase.GenerateUniqueAssetPath(Source+"/IncompleteGenerated"));
                EditorUtility.DisplayDialog("Edison not installed",ex.Message+"\nThe recovered world remains available.","OK");
            }finally{
                if(root)Object.DestroyImmediate(root);
                if(near&&!AssetDatabase.Contains(near))Object.DestroyImmediate(near);
                if(mid&&!AssetDatabase.Contains(mid))Object.DestroyImmediate(mid);
            }
        }
        [MenuItem("TBC Tools/Assets/Disable detailed Edison statue (043 polish)")]
        public static void Disable(){
            if(EditorApplication.isPlayingOrWillChangePlaymode||!AssetDatabase.IsValidFolder(Destination))return;
            Directory.CreateDirectory(Source);AssetDatabase.Refresh();
            string to=AssetDatabase.GenerateUniqueAssetPath(Source+"/DisabledGenerated");
            string error=AssetDatabase.MoveAsset(Destination,to);
            if(!string.IsNullOrEmpty(error)){Debug.LogError(error);return;}
            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("Edison detail disabled","The original model and generated assets are preserved locally. The next Play uses the recovered statue.","OK");
        }
    }
}
