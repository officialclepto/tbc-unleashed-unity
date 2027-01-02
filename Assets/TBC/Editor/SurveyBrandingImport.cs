using System;
using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
namespace TBC.Preview.Editor
{
    public static class SurveyBrandingImport
    {
        const string Folder="Assets/TBC/Resources/Branding";
        static readonly string[] Names={"MenuBackground.jpg","Logo.png","AppIcon.png","AndroidIcon.png","AndroidRoundIcon.png"};
        [MenuItem("TBC Tools/Branding/Import original Unleashed branding")]
        public static void Import(){
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            string zipPath=EditorUtility.OpenFilePanel("Select TBC Unleashed branding ZIP","","zip");
            if(string.IsNullOrEmpty(zipPath))return;
            try{
                Directory.CreateDirectory(Folder);
                using(var stream=File.OpenRead(zipPath))using(var zip=new ZipArchive(stream,ZipArchiveMode.Read)){
                    foreach(string name in Names){
                        var entry=zip.GetEntry(name);if(entry==null||entry.Length>20*1024*1024)throw new IOException("Missing/oversized branding file: "+name);
                        var path=Path.Combine(Folder,name);
                        // Never overwrite an existing customized file without permission.
                        if(File.Exists(path)&&!EditorUtility.DisplayDialog("Replace branding?",name+" already exists. Replace it with the original artwork?","Replace","Keep existing"))continue;
                        using(var src=entry.Open())using(var dst=File.Create(path))src.CopyTo(dst);
                    }
                }
                AssetDatabase.Refresh();
                foreach(var name in Names){
                    string path=Folder+"/"+name;
                    if(AssetImporter.GetAtPath(path) is TextureImporter importer){
                        importer.textureType=TextureImporterType.Default;importer.mipmapEnabled=false;
                        importer.maxTextureSize=2048;importer.alphaIsTransparency=name=="Logo.png"||name.Contains("Android");
                        importer.textureCompression=TextureImporterCompression.Compressed;importer.SaveAndReimport();
                    }
                }
                ApplyIcons();
                Debug.Log("Original Unleashed branding imported. Open Build 021 and Play. Keep local binary assets uncommitted unless using Git LFS.");
            }catch(Exception e){Debug.LogError("Branding import stopped: "+e.Message);}
        }
        [MenuItem("TBC Tools/Branding/Apply original app icons")]
        public static void ApplyIcons(){
            var ios=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/AppIcon.png");
            var android=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/AndroidIcon.png");
            if(!ios){Debug.LogWarning("Import branding ZIP first.");return;}
#pragma warning disable 618
            TryApply(BuildTargetGroup.Unknown,ios);
            TryApply(BuildTargetGroup.iOS,ios);
            TryApply(BuildTargetGroup.Android,android?android:ios);
#pragma warning restore 618
            AssetDatabase.SaveAssets();
        }
        static void TryApply(BuildTargetGroup group,Texture2D source){try{ApplyGroup(group,source);}catch(Exception e){Debug.LogWarning("Verify "+group+" icon in Player Settings: "+e.Message);}}
        static void ApplyGroup(BuildTargetGroup group,Texture2D source){
#pragma warning disable 618
            var sizes=PlayerSettings.GetIconSizes(NamedBuildTarget.FromBuildTargetGroup(group),IconKind.Application);
            if(sizes==null||sizes.Length==0)return;
            var icons=new Texture2D[sizes.Length];for(int i=0;i<icons.Length;i++)icons[i]=source;
            PlayerSettings.SetIcons(NamedBuildTarget.FromBuildTargetGroup(group),icons,IconKind.Application);
#pragma warning restore 618
        }
    }
}
