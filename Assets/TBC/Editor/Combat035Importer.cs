using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TBC.Preview.Editor
{
    // Local-only import: FBX and textures belong to their original creators. Do not commit
    // the downloaded motion packs / model packs without confirming redistribution rights.
    public static class Combat035Importer
    {
        const string Raw="Assets/TBC/LocalCombat035";
        const string Ready="Assets/TBC/Resources/Combat035";
        static readonly string[] ModelNames={null,"Pistol_1.fbx","SubmachineGun_1.fbx","AssaultRifle_1.fbx",null,"Shotgun_1.fbx","SniperRifle_1.fbx","Bullpup_1.fbx"};
        static readonly float[] Reach={0,.197f,.346f,.516f,.395f,.62f,.79f,.35f};

        [MenuItem("TBC Tools/Assets/Repair Build 036 weapon orientation")]
        static void Repair(){
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(!Directory.Exists(Raw+"/Models")){EditorUtility.DisplayDialog("No local weapons","Import your original gun ZIPs first.","OK");return;}
            if(!EditorUtility.DisplayDialog("Repair weapon prefabs","Rebuild the six generated Combat035 prefabs from their original local FBX files? Your raw FBX files remain unchanged.","Repair","Cancel"))return;
            int count=0;
            for(int slot=1;slot<ModelNames.Length;slot++)if(ModelNames[slot]!=null&&MakePrefab(slot))count++;
            AssetDatabase.SaveAssets();AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("Orientation repair",count+"/6 source-matched weapon prefabs rebuilt. Verify at Volt Range.","OK");
        }
        [MenuItem("TBC Tools/Assets/Import Build 035 weapon and animation ZIPs")]
        static void Import()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode){Debug.LogWarning("Stop Play first.");return;}
            string folder=EditorUtility.OpenFolderPanel("Folder containing your four original ZIPs","","");
            if(string.IsNullOrEmpty(folder))return;
            string[] archives=Directory.GetFiles(folder,"*.zip");
            string model=Find(archives,"FBX-"),pistol=Find(archives,"FBX_Pistol_Starter"),rifle=Find(archives,"Pro Rifle Pack"),mixed=Find(archives,"Guns");
            if(model==null||pistol==null||rifle==null){
                EditorUtility.DisplayDialog("Missing ZIPs","Place the original FBX-...zip, FBX_Pistol_Starter...zip, Pro Rifle Pack.zip and Guns.zip together in the folder.","OK");return;
            }
            if(!EditorUtility.DisplayDialog("Local asset import","This imports your owned models and animation clips into the Unity project, not GitHub. Confirm you have permission to use them in this game.","Import","Cancel"))return;
            try
            {
                Directory.CreateDirectory(Raw+"/Models");Directory.CreateDirectory(Raw+"/Pistol");Directory.CreateDirectory(Raw+"/Rifle");Directory.CreateDirectory(Raw+"/Sequences");
                Directory.CreateDirectory(Ready+"/Prefabs");
                // Include the complete supplied low-poly library for future shop variants;
                // only the selected six model prefabs are pulled into the player build.
                ExtractModels(model);
                var clips=new Dictionary<string,AnimationClip>();
                var mappings=new (string key,string source,string file,bool loop)[]{
                    ("pIdle",pistol,"W1_Stand_Aim_Idle_IPC.fbx",true),("pWalk",pistol,"W1_Walk_Aim_F_Loop_IPC.fbx",true),
                    ("pRun",pistol,"W1_Jog_Aim_F_Loop_IPC.fbx",true),("pCrouch",pistol,"W1_Crouch_Aim_Idle_IPC.fbx",true),
                    ("pCrouchWalk",pistol,"W1_CrouchWalk_Aim_F_Loop_IPC.fbx",true),("pFire",pistol,"W1_Stand_Fire_Single.fbx",false),
                    ("rIdle",rifle,"idle aiming.fbx",true),("rForward",rifle,"walk forward.fbx",true),("rBack",rifle,"walk backward.fbx",true),
                    ("rLeft",rifle,"walk left.fbx",true),("rRight",rifle,"walk right.fbx",true),("rRun",rifle,"run forward.fbx",true),
                    ("rSprint",rifle,"sprint forward.fbx",true),("rCrouch",rifle,"idle crouching aiming.fbx",true),
                    ("rCrouchWalk",rifle,"walk crouching forward.fbx",true),("rCrouchL",rifle,"walk crouching left.fbx",true),
                    ("rCrouchR",rifle,"walk crouching right.fbx",true),("rJump",rifle,"jump up.fbx",false),
                    ("rFall",rifle,"jump loop.fbx",true),("rLand",rifle,"jump down.fbx",false)};
                foreach(var m in mappings){string path=Raw+(m.source==pistol?"/Pistol/":"/Rifle/")+m.file;
                    ExtractOne(m.source,m.file,path);clips[m.key]=ImportClip(path,m.loop);}
                // These long choreographed sequences are staged but not substituted for
                // a responsive per-shot state machine; trim and retarget in future.
                if(mixed!=null)foreach(var name in new[]{"RifleFight_mixamo.fbx","PistolFight_mixamo.fbx","ShotgunFight_mixamo.fbx"}){
                    string path=Raw+"/Sequences/"+name;ExtractOne(mixed,name,path);ImportClip(path,false);
                }
                var motion=AssetDatabase.LoadAssetAtPath<CombatMotionSet>(Ready+"/MotionSet.asset");
                if(!motion){motion=ScriptableObject.CreateInstance<CombatMotionSet>();AssetDatabase.CreateAsset(motion,Ready+"/MotionSet.asset");}
                motion.pistolIdle=clips["pIdle"];motion.pistolWalk=clips["pWalk"];motion.pistolRun=clips["pRun"];motion.pistolCrouch=clips["pCrouch"];motion.pistolCrouchWalk=clips["pCrouchWalk"];motion.pistolFire=clips["pFire"];
                motion.rifleIdle=clips["rIdle"];motion.rifleForward=clips["rForward"];motion.rifleBackward=clips["rBack"];motion.rifleLeft=clips["rLeft"];motion.rifleRight=clips["rRight"];motion.rifleRun=clips["rRun"];motion.rifleSprint=clips["rSprint"];motion.rifleCrouch=clips["rCrouch"];motion.rifleCrouchWalk=clips["rCrouchWalk"];motion.rifleCrouchLeft=clips["rCrouchL"];motion.rifleCrouchRight=clips["rCrouchR"];motion.rifleJump=clips["rJump"];motion.rifleFall=clips["rFall"];motion.rifleLand=clips["rLand"];
                EditorUtility.SetDirty(motion);
                int models=0;
                for(int slot=1;slot<ModelNames.Length;slot++)if(ModelNames[slot]!=null&&MakePrefab(slot))models++;
                AssetDatabase.SaveAssets();AssetDatabase.Refresh();
                int valid=clips.Values.Count(c=>c&&c.humanMotion);
                Debug.Log("Build 035 local assets: "+models+"/6 player weapon meshes, "+valid+"/"+clips.Count+" humanoid clips. Check Rig avatars and preview before testing.");
                EditorUtility.DisplayDialog("Import finished",models+"/6 player weapon models and "+valid+"/"+clips.Count+" compatible humanoid clips. Check the Console and enter Volt Range to verify grip alignment and animation retargeting.","OK");
            }catch(Exception e){Debug.LogException(e);EditorUtility.DisplayDialog("Import stopped",e.Message+"\nCorrect it, then run the importer again.","OK");}
        }
        static string Find(string[] files,string prefix)=>files.FirstOrDefault(p=>Path.GetFileName(p).StartsWith(prefix,StringComparison.OrdinalIgnoreCase));
        static void Copy(ZipArchiveEntry e,string path){if(e.Length>50*1024*1024)throw new IOException("Unexpectedly large FBX: "+e.Name);using(var src=e.Open())using(var dst=File.Create(path))src.CopyTo(dst);}
        static void ExtractOne(string archive,string name,string path){
            using(var z=new ZipArchive(File.OpenRead(archive),ZipArchiveMode.Read)){
                var e=z.Entries.FirstOrDefault(x=>x.Name.Equals(name,StringComparison.OrdinalIgnoreCase));
                if(e==null)throw new IOException("Missing "+name+" in "+Path.GetFileName(archive));
                Copy(e,path);
            }
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        }
        static void ExtractModels(string archive){
            using(var z=new ZipArchive(File.OpenRead(archive),ZipArchiveMode.Read))foreach(var e in z.Entries){
                if(!e.Name.EndsWith(".fbx",StringComparison.OrdinalIgnoreCase)||e.FullName.Contains("/Accessories/"))continue;
                // Only file basename is used: archive paths never escape the designated folder.
                Copy(e,Raw+"/Models/"+Path.GetFileName(e.Name));
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }
        static AnimationClip ImportClip(string path,bool loop){
            var m=AssetImporter.GetAtPath(path) as ModelImporter;if(!m)return null;
            m.animationType=ModelImporterAnimationType.Human;m.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
            m.importAnimation=true;m.importCameras=false;m.importLights=false;
            m.materialImportMode=ModelImporterMaterialImportMode.None;
            m.SaveAndReimport();
            var settings=m.defaultClipAnimations;
            if(settings.Length>0){foreach(var c in settings){c.loopTime=loop;c.loopPose=loop;c.lockRootRotation=true;c.lockRootHeightY=true;c.lockRootPositionXZ=true;}m.clipAnimations=settings;m.SaveAndReimport();}
            var clip=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c=>!c.name.StartsWith("__preview__"));
            if(!clip||!clip.humanMotion)Debug.LogWarning("No retargetable humanoid clip: "+path);
            return clip&&clip.humanMotion?clip:null;
        }
        static bool MakePrefab(int slot){
            string source=Raw+"/Models/"+ModelNames[slot];var asset=AssetDatabase.LoadAssetAtPath<GameObject>(source);if(!asset)return false;
            var root=new GameObject("Slot"+slot);
            try{
                var model=(GameObject)PrefabUtility.InstantiatePrefab(asset);PrefabUtility.UnpackPrefabInstance(model,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);model.transform.SetParent(root.transform,false);
                float length=slot==1?.23f:slot==2?.42f:slot==3?.78f:slot==5?.91f:slot==6?1.07f:.58f;
                if(!WeaponOrientation036.Align(model,slot,length,out Vector3 muzzlePoint)){
                    Debug.LogWarning("Unrecognized FBX silhouette for slot "+slot+"; refusing to overwrite the weapon prefab.");return false;
                }
                var stamp=new GameObject("Calibrated036");stamp.transform.SetParent(root.transform,false);
                var muzzle=new GameObject("Muzzle");muzzle.transform.SetParent(root.transform,false);muzzle.transform.localPosition=muzzlePoint;
                foreach(var col in model.GetComponentsInChildren<Collider>(true))UnityEngine.Object.DestroyImmediate(col);
                // Generate original metallic/smoothness material variants using the source colors.
                foreach(var renderer in model.GetComponentsInChildren<Renderer>(true)){
                    var mats=renderer.sharedMaterials;
                    for(int j=0;j<mats.Length;j++){
                        var src=mats[j];if(!src)continue;
                        string safe=string.Concat(src.name.Select(c=>char.IsLetterOrDigit(c)?c:'_'));
                        string target=Raw+"/Models/Slot"+slot+"_"+safe+".mat";
                        var mat=AssetDatabase.LoadAssetAtPath<Material>(target);
                        if(!mat){var shader=Shader.Find("Universal Render Pipeline/Lit");if(!shader)continue;mat=new Material(shader);AssetDatabase.CreateAsset(mat,target);}
                        var color=src.HasProperty("_BaseColor")?src.GetColor("_BaseColor"):src.HasProperty("_Color")?src.color:Color.gray;
                        mat.SetColor("_BaseColor",Color.Lerp(color,new Color(.13f,.14f,.15f),.19f));
                        bool nonmetal=src.name.IndexOf("Wood",StringComparison.OrdinalIgnoreCase)>=0||src.name.IndexOf("Black",StringComparison.OrdinalIgnoreCase)>=0;
                        mat.SetFloat("_Metallic",nonmetal?.08f:.75f);mat.SetFloat("_Smoothness",nonmetal?.28f:.53f);EditorUtility.SetDirty(mat);mats[j]=mat;
                    }
                    renderer.sharedMaterials=mats;
                }
                PrefabUtility.SaveAsPrefabAsset(root,Ready+"/Prefabs/Slot"+slot+".prefab");return true;
            }finally{UnityEngine.Object.DestroyImmediate(root);}
        }
        static Bounds BoundsOf(GameObject obj){
            var all=obj.GetComponentsInChildren<Renderer>(true);if(all.Length==0)return new Bounds(obj.transform.position,Vector3.zero);
            Bounds b=all[0].bounds;foreach(var r in all)b.Encapsulate(r.bounds);return b;
        }
    }
}
