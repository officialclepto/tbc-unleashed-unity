using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;

namespace TBC.Preview.Editor
{
    // Export from the owner's licensed, already configured desktop Unity project.
    // This never uploads files, asks for a password or exposes the imported GLBs to Git.
    public static class MobileHandoff
    {
        public const string BuildId="045",Revision="045.1",BundleId="com.christopherhoffmanfilms.unleashed.unitypreview";
        public const string IOSPath="Builds/Build045/iOS",AndroidPath="Builds/Build045/Build045.apk";
        const string ZipPath="Builds/Build045/Build045-iOS-Xcode.zip";
        const string ChecksumPath="Builds/Build045/Build045-iOS-Xcode.sha256";
        const string Marker="tbc-handoff.json";
        static readonly string[] Slots={"Characters/Clepto","Vehicles/Coupe","Characters/Civilian1","Characters/Civilian2","Characters/Civilian3","Characters/Officer","Vehicles/Traffic1","Vehicles/Traffic2","Vehicles/Traffic3","Vehicles/Helicopter","Combat035/Prefabs/Slot1","Combat035/Prefabs/Slot2","Combat035/Prefabs/Slot3","Combat035/Prefabs/Slot5","Combat035/Prefabs/Slot6","Combat035/Prefabs/Slot7","Atmosphere036/Tree036","Cast040/TP","Cast040/BigBudBilly","Cast040/MrNobodyPerfect","Overdrive041/Fighters/YoungWarrior","Overdrive041/Fighters/Warrior","Overdrive041/Fighters/Contender","Overdrive041/Fighters/Stoic","Overdrive041/Fighters/ReadyFighter","Overdrive041/Fighters/GlovedTitan","Overdrive041/Brand/Studio","Overdrive041/Brand/Menu","Overdrive041/Brand/Logo","Overdrive041/UI/attack","Overdrive041/Motion/Idle","Overdrive041/Motion/Jab","Overdrive041/Motion/Kick","Overdrive041/Motion/Death","Overdrive041/Motion/Freefall","Overdrive041/Motion/Glide","Overdrive041/Motion/Land","Harbor043/Landmarks/BlueWaterBridge","Harbor043/Landmarks/Lighthouse","Harbor043/Landmarks/Bank","Harbor043/Landmarks/Sperry","Harbor043/Approved/EdisonDetail/Statue","Harbor043/Landmarks/PoplarHouse","Harbor043/Landmarks/McMorran","Harbor043/Brand/Logo","Harbor043/Brand/iOS","Harbor043/Brand/Android","Harbor043/Interiors/LivingRoom","Overdrive041/Motion/Walk","Overdrive041/Motion/Run"};
        static readonly string[] ExtraSlots044={LandmarkDetail044.Slot("Sperry"),LandmarkDetail044.Slot("McMorran"),LandmarkDetail044.Slot("Bank"),LocomotionSet044.Slot};
        static IEnumerable<string> AllSlots(){foreach(string slot in Slots)yield return slot;foreach(string slot in ExtraSlots044)yield return slot;yield return MotionBank045.Slot;}
        [Serializable] sealed class Manifest
        {
            public string build,revision,platform,unityVersion,bundleId,createdUtc;
            public string[] installedSlots;
        }
        public static bool HasGeometry(GameObject model){
            if(!model)return false;
            foreach(var r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if(r.sharedMesh&&r.sharedMesh.vertexCount>0)return true;
            foreach(var r in model.GetComponentsInChildren<MeshRenderer>(true)){
                var f=r.GetComponent<MeshFilter>();if(f&&f.sharedMesh&&f.sharedMesh.vertexCount>0)return true;
            }
            return false;
        }
        static string[] Installed(){
            var found=new List<string>();
            foreach(string slot in AllSlots()){
                if(slot==MotionBank045.Slot){
                    var b=Resources.Load<MotionBank045>(slot);var p=Resources.Load<GameObject>("Characters/Clepto");
                    if(b&&p){
                        var a=p.GetComponentInChildren<Animator>(true);var native=Resources.Load<LocomotionSet044>(LocomotionSet044.Slot);
                        if(b.Matches(p,a)&&((b.ProtectedGaitReady&&native&&native.Compatible(a,p))||(a.isHuman&&b.actionsEnabled&&Array.Exists(b.takes,t=>t!=null&&t.Valid))))found.Add(slot);
                    }
                    continue;
                }
                if(slot==LocomotionSet044.Slot){var set=Resources.Load<LocomotionSet044>(slot);var p=Resources.Load<GameObject>("Characters/Clepto");if(set&&p&&set.Compatible(p.GetComponentInChildren<Animator>(true),p))found.Add(slot);continue;}
                if(slot.StartsWith(LandmarkDetail044.Prefix)){string name=slot.Substring(LandmarkDetail044.Prefix.Length).Split('/')[0];if(LandmarkDetail044.Valid(Resources.Load<GameObject>(slot),name))found.Add(slot);continue;}
                if(slot.StartsWith("Harbor043/Brand/")||slot.StartsWith("Overdrive041/Brand/")||slot.StartsWith("Overdrive041/UI/")){if(Resources.Load<Texture2D>(slot))found.Add(slot);continue;}
                if(slot.StartsWith("Overdrive041/Motion/")){if(Resources.Load<AnimationClip>(slot))found.Add(slot);continue;}
                var model=Resources.Load<GameObject>(slot);
                if(slot==EdisonDetail043.Slot){if(EdisonDetail043.Valid(model))found.Add(slot);continue;}
                if(HasGeometry(model)&&(!slot.StartsWith("Combat035/")||model.transform.Find("Calibrated036")))found.Add(slot);
            }
            return found.ToArray();
        }
        public static bool Preflight(){
            var installed=Installed();var missing=new List<string>();
            foreach(string slot in AllSlots())if(Array.IndexOf(installed,slot)<0)missing.Add(slot);
            Debug.Log("Build 045 asset preflight: "+installed.Length+"/"+(Slots.Length+ExtraSlots044.Length+1)+" local model / art / motion slots included. Missing: "+string.Join(", ",missing));
            // Fail closed for the two essential original assets recovered after the glTF import issue.
            if(!HasGeometry(Resources.Load<GameObject>("Characters/Clepto"))||!HasGeometry(Resources.Load<GameObject>("Vehicles/Coupe"))){
                const string problem="Clepto or Coupe has no imported mesh. Check TBC Tools asset audit and restore the glTFast/legacy model import before exporting.";
                Debug.LogError(problem);if(!Application.isBatchMode)EditorUtility.DisplayDialog("Core geometry missing",problem,"OK");return false;
            }
            if(missing.Count==0||Application.isBatchMode)return true;
            return EditorUtility.DisplayDialog("Local model slots", "These art or model slots are absent and use fallbacks:\n"+string.Join("\n",missing)+"\n\nBuild with the current local project?", "Build anyway", "Cancel");
        }
        public static void MarkExport(){
            if(!File.Exists(Path.Combine(IOSPath,"Unity-iPhone.xcodeproj/project.pbxproj")))
                throw new IOException("Expected Xcode project not found after Unity export.");
            var marker=new Manifest{build=BuildId,revision=Revision,platform="iOS",unityVersion=Application.unityVersion,bundleId=BundleId,
                createdUtc=DateTime.UtcNow.ToString("o"),installedSlots=Installed()};
            File.WriteAllText(Path.Combine(IOSPath,Marker),JsonUtility.ToJson(marker,true));
            Debug.Log("Xcode export complete. Use TBC Tools > Mobile test > Package iOS handoff for GitHub Mac.");
            if(!Application.isBatchMode)EditorUtility.DisplayDialog("iOS export complete","Next: TBC Tools > Mobile test > Package iOS handoff for GitHub Mac. The exported Xcode project is not an IPA yet.","OK");
        }
        [MenuItem("TBC Tools/Mobile test/Package iOS handoff for GitHub Mac",priority=30)]
        public static void Package(){
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(!EditorUtility.DisplayDialog("Prepare iOS handoff ZIP?","The ZIP contains generated Xcode source and compiled game assets. Review reuse and privacy rights. It stays local until you upload it; put it only in the designated DRAFT release, never publish the input archive.","Package","Cancel"))return;
            string tmp=ZipPath+".tmp";
            try{
                if(!File.Exists(Path.Combine(IOSPath,Marker))||!File.Exists(Path.Combine(IOSPath,"Unity-iPhone.xcodeproj/project.pbxproj")))
                    throw new IOException("First export iOS using the Build 045 menu.");
                var marker=JsonUtility.FromJson<Manifest>(File.ReadAllText(Path.Combine(IOSPath,Marker)));
                if(marker==null||marker.build!=BuildId||marker.revision!=Revision||marker.platform!="iOS"||marker.bundleId!=BundleId)
                    throw new IOException("Wrong or stale export. Export Build 045 again.");
                if(File.Exists(ZipPath)||File.Exists(ChecksumPath)){
                    if(!EditorUtility.DisplayDialog("Replace handoff archive?","The current ZIP/checksum are local build outputs. Replace them with this export?","Replace","Cancel"))return;
                }
                var root=Path.GetFullPath(IOSPath).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar)+Path.DirectorySeparatorChar;
                var files=Directory.GetFiles(root,"*",SearchOption.AllDirectories);
                if(File.Exists(tmp))File.Delete(tmp);
                using(var stream=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                using(var zip=new ZipArchive(stream,ZipArchiveMode.Create)){
                    for(int i=0;i<files.Length;i++){
                        string file=files[i],relative=file.Substring(root.Length).Replace('\\','/');
                        if(Forbidden(relative)||(File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)
                            throw new IOException("Unexpected signing or linked file in export: "+relative+"; review and export a clean project.");
                        if(i%50==0&&EditorUtility.DisplayCancelableProgressBar("Package Xcode handoff",relative,(float)i/files.Length))
                            throw new OperationCanceledException("Packaging cancelled.");
                        var entry=zip.CreateEntry(relative,System.IO.Compression.CompressionLevel.Fastest);
                        using(var input=File.OpenRead(file))using(var dest=entry.Open())input.CopyTo(dest);
                    }
                }
                if(new FileInfo(tmp).Length>=2L*1024*1024*1024)throw new IOException("ZIP exceeds GitHub release asset limit. Keep local export and use another reviewed handoff.");
                string hash;
                using(var sha=SHA256.Create())using(var input=File.OpenRead(tmp))hash=BitConverter.ToString(sha.ComputeHash(input)).Replace("-","").ToLowerInvariant();
                if(File.Exists(ZipPath))File.Delete(ZipPath);
                File.Move(tmp,ZipPath);File.WriteAllText(ChecksumPath,hash+"\n");
                Debug.Log("Prepared iOS handoff: "+Path.GetFullPath(ZipPath)+" and checksum. No upload performed.");
                EditorUtility.RevealInFinder(Path.GetFullPath(ZipPath));
                EditorUtility.DisplayDialog("Handoff prepared","Build045 ZIP and SHA256 are ready locally. Use the Build 045 Mac workflow and draft tag unity-build045-handoff. Do not publish the handoff.","OK");
            }catch(Exception ex){Debug.LogError("iOS handoff failed: "+ex.Message);if(File.Exists(tmp))File.Delete(tmp);}
            finally{EditorUtility.ClearProgressBar();}
        }
        static bool Forbidden(string path){
            string p=path.ToLowerInvariant();
            return p.Contains("/xcuserdata/")||p.StartsWith("xcuserdata/")||p.EndsWith(".p12")||p.EndsWith(".mobileprovision")||
                p.EndsWith(".provisionprofile")||p.EndsWith(".pem")||p.EndsWith(".key")||p.EndsWith(".ulf")||p.EndsWith(".env")||p.EndsWith("/.git/config");
        }
    }
}
