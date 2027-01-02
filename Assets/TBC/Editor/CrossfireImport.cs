using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;

namespace TBC.Preview.Editor
{
    // Accept the known, locally selected art bundle only. No archive paths are extracted.
    public static class CrossfireImport
    {
        const string Root="Assets/TBC/Resources",Folder=Root+"/Crossfire030";
        const string Digest="853301bda13f2805c26e001ba6263e37760c71d78b7405e98b7d19834770a3b0";
        const int N=1024;
        [MenuItem("TBC Tools/Import Build 030 art pack",priority=1)]
        public static void Install(){
            if(EditorApplication.isPlayingOrWillChangePlaymode){
                EditorUtility.DisplayDialog("Stop Play first","Stop Play, then choose this command again.","OK");return;
            }
            string path=EditorUtility.OpenFilePanel("Select TBC-030-Port-Huron-Art.zip","","zip");
            if(string.IsNullOrEmpty(path))return;
            try{
                using(var stream=File.OpenRead(path)){
                    using(var hash=SHA256.Create()){
                        string actual=BitConverter.ToString(hash.ComputeHash(stream)).Replace("-","").ToLowerInvariant();
                        if(actual!=Digest)throw new InvalidDataException("Select the original TBC-030-Port-Huron-Art.zip without extracting or repacking it.");
                    }
                    stream.Position=0;
                    using(var archive=new ZipArchive(stream,ZipArchiveMode.Read)){
                        if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder(Root,"Crossfire030");
                        int step=0;
                        foreach(string name in new[]{"asphaltColor","asphaltRelief","grassColor","grassRelief",
                            "HandgunBase","HandgunDetail","RifleBase","RifleDetail","LauncherBase","LauncherDetail"}){
                            EditorUtility.DisplayProgressBar("Crossfire • Materials",name,step++/13f);
                            Texture(archive,name);
                        }
                        foreach(string name in new[]{"Handgun","Rifle","Launcher"}){
                            EditorUtility.DisplayProgressBar("Crossfire • Models",name,step++/13f);
                            Geometry(archive,name);
                        }
                        AssetDatabase.SaveAssets();
                    }
                }
                EditorUtility.ClearProgressBar();
                EditorUtility.DisplayDialog("Crossfire installed","Two surface sets and three weapon models are ready. Choose TBC Tools > Open Build 030 - Crossfire, then press Play.","OK");
            }catch(Exception e){
                Debug.LogException(e);EditorUtility.DisplayDialog("Art pack import stopped",e.Message,"OK");
            }finally{EditorUtility.ClearProgressBar();}
        }
        // Render small side profiles from the installed geometry once, outside the game loop.
        // Using the mesh keeps local art private and works in headless editor exports.
        internal static void PrepareBadges(){
            const int width=384,height=146;
            foreach(string label in new[]{"Handgun","Rifle","Launcher"}){
                string name=Folder+"/"+label;
                if(!File.Exists(name+".asset")||File.Exists(name+"Badge.asset"))continue;
                var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(name+".asset");
                if(!mesh||!mesh.isReadable||mesh.vertexCount>65535)continue;
                var v=mesh.vertices;var tri=mesh.triangles;
                float scale=Mathf.Min((width-8)/Mathf.Max(.01f,mesh.bounds.size.z),(height-8)/Mathf.Max(.01f,mesh.bounds.size.y));
                var center=mesh.bounds.center;
                var points=new Vector2[v.Length];
                var pixels=new Color32[width*height];
                for(int i=0;i<v.Length;i++)points[i]=new Vector2((v[i].z-center.z)*scale+width*.5f,(v[i].y-center.y)*scale+height*.5f);
                for(int i=0;i<tri.Length;i+=3){
                    var a=points[tri[i]];var b=points[tri[i+1]];var c=points[tri[i+2]];
                    var min=Vector2.Min(a,Vector2.Min(b,c));var max=Vector2.Max(a,Vector2.Max(b,c));
                    var ab=b-a;var ac=c-a;
                    float det=ab.x*ac.y-ab.y*ac.x;
                    if(Mathf.Abs(det)<.001f)continue;
                    int right=Mathf.Min(width-1,Mathf.CeilToInt(max.x)),top=Mathf.Min(height-1,Mathf.CeilToInt(max.y));
                    for(int y=Mathf.Max(0,Mathf.FloorToInt(min.y));y<=top;y++)
                        for(int x=Mathf.Max(0,Mathf.FloorToInt(min.x));x<=right;x++){
                            float dx=x+.5f-a.x,dy=y+.5f-a.y;
                            float u=(dx*ac.y-dy*ac.x)/det,w=(ab.x*dy-ab.y*dx)/det;
                            if(u>=0&&w>=0&&u+w<=1)pixels[y*width+x]=new Color32(255,255,255,255);
                        }
                }
                var icon=new Texture2D(width,height,TextureFormat.RGBA32,true){name=label+"Badge",wrapMode=TextureWrapMode.Clamp};
                icon.SetPixels32(pixels);icon.Apply(true,false);AssetDatabase.CreateAsset(icon,name+"Badge.asset");
            }
        }
        static bool Existing<T>(string dest) where T:UnityEngine.Object{
            if(!File.Exists(dest))return false;
            if(AssetDatabase.LoadAssetAtPath<T>(dest))return true;
            throw new IOException("Another file already occupies "+dest);
        }
        static void Texture(ZipArchive zip,string name){
            string path=Folder+"/"+name+".asset";
            if(Existing<Texture2D>(path))return;
            var entry=zip.GetEntry(name+".rgba");
            int bytes=N*N*4;
            if(entry==null||entry.Length!=bytes)throw new InvalidDataException(name);
            byte[] data;
            using(var read=new BinaryReader(entry.Open()))data=read.ReadBytes(bytes);
            if(data.Length!=bytes)throw new EndOfStreamException(name);
            bool linear=name.EndsWith("Relief",StringComparison.Ordinal)||name.EndsWith("Detail",StringComparison.Ordinal);
            var tex=new Texture2D(N,N,TextureFormat.RGBA32,true,linear){
                name=name,anisoLevel=4,filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Repeat};
            tex.SetPixelData(data,0);tex.Apply(true,false);
            AssetDatabase.CreateAsset(tex,path);
        }
        static void Geometry(ZipArchive zip,string name){
            string path=Folder+"/"+name+".asset";
            if(Existing<Mesh>(path))return;
            using(var r=new BinaryReader(zip.GetEntry(name+".tbm").Open())){
                if(r.ReadUInt32()!=0x314d4254u)throw new InvalidDataException(name);
                int count=r.ReadInt32(),length=r.ReadInt32();
                if(count<3||count>=65535||length<=0||length%3!=0||length>90000)throw new InvalidDataException(name);
                var vertices=new Vector3[count];var normals=new Vector3[count];var uv=new Vector2[count];var tri=new int[length];
                for(int i=0;i<count;i++){
                    vertices[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                    normals[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                    uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
                }
                for(int i=0;i<length;i++){
                    tri[i]=r.ReadInt32();if(tri[i]<0||tri[i]>=count)throw new InvalidDataException(name);
                }
                var mesh=new Mesh{name=name,vertices=vertices,normals=normals,uv=uv,triangles=tri};
                mesh.RecalculateBounds();mesh.RecalculateTangents();
                AssetDatabase.CreateAsset(mesh,path);
            }
        }
    }
}
