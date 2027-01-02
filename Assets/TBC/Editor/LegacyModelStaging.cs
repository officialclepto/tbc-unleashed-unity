using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;
using UnityEngine.Networking;

namespace TBC.Preview.Editor
{
    // Downloads only the user's existing public game assets, pinned to the audited revision.
    // The original JavaScript is never evaluated. Staging outside the Unity repo avoids
    // accidentally committing source or binaries. No required new package dependency.
    public static class LegacyModelStaging
    {
        const string Source="https://raw.githubusercontent.com/officialclepto/tbc-unleashed/faf0c73fe8fdfa341d9c48f8d00f9692c45b1fbe/";
        static readonly string[] Files={"model.js","cast.js","flight.js"};
        static string Staging=>Path.GetFullPath(Path.Combine(Application.dataPath,"..","..","TBC-Legacy-Staging","Unleashed"));
        static UnityWebRequest download;
        static int fileIndex;
        static List<string> log;
        static AddRequest add;
        [MenuItem("TBC Tools/Legacy Models/1 - Download original GLB pack")]
        public static void Stage(){
            if(download!=null||add!=null||EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(!EditorUtility.DisplayDialog("Stage original game models?","Download the original encoded models from your public Unleashed repository; save extracted GLBs outside the Unity project. Confirm you have permission to reuse them. No assets are automatically committed.","Download","Cancel"))return;
            Directory.CreateDirectory(Staging);fileIndex=0;log=new List<string>();Next();
            EditorApplication.update+=Tick;
        }
        static void Next(){
            download=UnityWebRequest.Get(Source+Files[fileIndex]);download.timeout=120;download.SendWebRequest();
        }
        static void Tick(){
            if(download==null){Finish();return;}
            if(EditorUtility.DisplayCancelableProgressBar("Stage original GLBs",Files[fileIndex],(fileIndex+Mathf.Clamp01(download.downloadProgress))/Files.Length)){download.Abort();Finish();return;}
            if(!download.isDone)return;
            try{
                if(download.result!=UnityWebRequest.Result.Success)throw new IOException(download.error);
                string stem=Path.GetFileNameWithoutExtension(Files[fileIndex]);
                int index=0;
                foreach(Match m in Regex.Matches(download.downloadHandler.text,"[\"'](Z2xURg[A-Za-z0-9+/=]+)[\"']")){
                    byte[] bytes=Convert.FromBase64String(m.Groups[1].Value);
                    if(bytes.Length<20||BitConverter.ToUInt32(bytes,0)!=0x46546C67||BitConverter.ToUInt32(bytes,4)!=2||BitConverter.ToUInt32(bytes,8)!=bytes.Length)throw new InvalidDataException("Invalid GLB header in "+stem);
                    int offset=12;while(offset<bytes.Length){if(bytes.Length-offset<8)throw new InvalidDataException("Invalid GLB chunk.");uint size=BitConverter.ToUInt32(bytes,offset);if(size>bytes.Length-offset-8)throw new InvalidDataException("Truncated GLB chunk.");offset+=checked((int)size+8);}
                    string path=Path.Combine(Staging,stem+"-"+index+".glb");
                    if(File.Exists(path)&&!File.ReadAllBytes(path).SequenceEqual(bytes))throw new IOException("Refusing to overwrite a different local file: "+path);
                    File.WriteAllBytes(path,bytes);
                    using(var h=SHA256.Create())log.Add(Path.GetFileName(path)+" | "+bytes.Length+" bytes | "+BitConverter.ToString(h.ComputeHash(bytes)).Replace("-","").ToLowerInvariant());
                    index++;
                }
                if(index==0)throw new InvalidDataException("No embedded GLBs in "+stem);
                download.Dispose();download=null;fileIndex++;
                if(fileIndex<Files.Length){Next();return;}
                File.WriteAllLines(Path.Combine(Staging,"manifest.txt"),new[]{"Source: "+Source,"Inspect rights, rigs, scale, textures and orientation before committing."}.Concat(log));
                Debug.Log("Staged "+log.Count+" models at "+Staging);Finish();EditorUtility.RevealInFinder(Staging);
            }catch(Exception e){Debug.LogError("Legacy staging stopped: "+e.Message);Finish();}
        }
        static void Finish(){EditorApplication.update-=Tick;EditorUtility.ClearProgressBar();if(download!=null){download.Dispose();download=null;}}
        [MenuItem("TBC Tools/Legacy Models/2 - Install Unity glTFast (optional)")]
        public static void Install(){
            if(download!=null||add!=null)return;
            if(!EditorUtility.DisplayDialog("Install a GLB importer?","Request Unity's glTFast package from Package Manager. This changes the package manifest. Wait for successful package import before proceeding; no dependency is required for Build 002 itself.","Install","Cancel"))return;
            add=Client.Add("com.unity.cloud.gltfast");EditorApplication.update+=PollAdd;
        }
        static void PollAdd(){
            if(add==null||!add.IsCompleted)return;
            EditorApplication.update-=PollAdd;
            if(add.Status==StatusCode.Success)Debug.Log("glTFast installed. Import staged GLBs next.");
            else Debug.LogError("glTFast installation failed: "+add.Error?.message);
            add=null;
        }
        [MenuItem("TBC Tools/Legacy Models/3 - Import staged GLBs to project")]
        public static void Import(){
            if(EditorApplication.isPlayingOrWillChangePlaymode||download!=null)return;
            if(!Directory.Exists(Staging)){EditorUtility.DisplayDialog("Missing stage","Run Download original GLB pack first.","OK");return;}
            var files=Directory.GetFiles(Staging,"*.glb");
            if(files.Length==0){EditorUtility.DisplayDialog("No GLBs","No completed GLBs found.","OK");return;}
            if(!EditorUtility.DisplayDialog("Copy original GLBs?","Copy "+files.Length+" GLBs into Assets/TBC/LegacyImported. This creates local asset changes. You need a working GLB importer such as glTFast and must review model rights before committing.","Copy","Cancel"))return;
            string target="Assets/TBC/LegacyImported";Directory.CreateDirectory(target);
            foreach(var f in files){string to=Path.Combine(target,Path.GetFileName(f));if(File.Exists(to)){if(!File.ReadAllBytes(f).SequenceEqual(File.ReadAllBytes(to)))Debug.LogWarning("Existing asset preserved: "+to);continue;}File.Copy(f,to);}
            AssetDatabase.Refresh();
            Debug.Log("Imported files are in "+target+". model-0 is the original character; model-1 through model-4 are vehicles. Use the existing Save selected prefab menu after calibrating the visual. GLB import success depends on the installed importer.");
        }
    }
}
