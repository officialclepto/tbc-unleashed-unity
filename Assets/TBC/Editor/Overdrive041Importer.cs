using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace TBC.Preview.Editor {
    // Imports owner-supplied sliced PNGs, converted fighter FBXs and selected source animation clips.
    // Optional pack is local, never copied into a public source commit.
    public static class Overdrive041Importer {
        const string Source="Assets/TBC/LocalOverdrive041",Dest="Assets/TBC/Resources/Overdrive041";
        static readonly string[] Fighters={"YoungWarrior","Warrior","Contender","Stoic","ReadyFighter","GlovedTitan"};
        static readonly string[] Motions={"Idle","Jab","Cross","Hook","Kick","Guard","Hit","Knockout","Walk","GetUp","Tackle","Tackled","Death","DeathBack","Land","WaterIdle","Swim","EnterCar","ExitCar","Bag","Elbow"};
        static readonly string[] Images=("attack sprint jump crouch interact enter sprintlock touch fists pistol rifle locked ammo grenade aim knife home carpin waypoint shop arrow pin compass zoom cash health armor star level xp ping battery phone backpack garage radio map pause settings profile maprim status profilepanel small primary loadout utility stick task").Split(' ');
        [MenuItem("TBC Tools/Assets/Import Build 041 Overdrive pack")]
        public static void Import(){
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            var path=EditorUtility.OpenFilePanel("Select TBC-041-Overdrive-Art.zip","","zip");if(string.IsNullOrEmpty(path))return;
            try{
                var entries=new Dictionary<string,string>();
                foreach(var name in Images)entries.Add("UI/"+name+".png",Dest+"/UI/"+name+".png");
                foreach(var n in new[]{"Logo.png","Menu.jpg","Studio.png"})entries.Add("Brand/"+n,Dest+"/Brand/"+n);
                foreach(var n in Motions)entries.Add("Motion/"+n+".fbx",Source+"/Motion/"+n+".fbx");
                foreach(var actor in Fighters)foreach(var f in new[]{"Actor.fbx","BaseColor.png","MetalSmooth.png","Normal.png"})entries.Add("Fighters/"+actor+"/"+f,Source+"/Fighters/"+actor+"/"+f);
                using(var z=ZipFile.OpenRead(path)){
                    // Verify known paths only, reject incomplete packs before extracting.
                    foreach(var e in entries){var item=z.GetEntry(e.Key);if(item==null||item.Length<16||item.Length>25L*1024*1024)throw new IOException("Missing or invalid "+e.Key);}
                    foreach(var e in entries){Directory.CreateDirectory(Path.GetDirectoryName(e.Value));using(var a=z.GetEntry(e.Key).Open())using(var b=File.Create(e.Value))a.CopyTo(b);}
                }
                Directory.CreateDirectory(Dest+"/Fighters");Directory.CreateDirectory(Dest+"/Motion");
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                foreach(var name in Images)Texture(Dest+"/UI/"+name+".png",false,false,640,false);
                Texture(Dest+"/Brand/Logo.png",false,false,2048,false);Texture(Dest+"/Brand/Menu.jpg",false,false,2048,false);Texture(Dest+"/Brand/Studio.png",false,false,2048,false);
                int motions=0,actors=0;
                foreach(var name in Motions){try{if(ImportMotion(name))motions++;}catch(Exception ex){Debug.LogWarning(name+": "+ex.Message);}}
                foreach(var name in Fighters){try{ImportActor(name);actors++;}catch(Exception ex){Debug.LogWarning(name+": "+ex.Message);}}
                AssetDatabase.SaveAssets();AssetDatabase.Refresh();
                Debug.Log("Overdrive importer: "+actors+"/6 fighter prefabs, "+motions+"/"+Motions.Length+" humanoid motion clips. Validate individual rigs in DA GYM.");
                EditorUtility.DisplayDialog("Overdrive assets imported",actors+"/6 fighters and "+motions+"/"+Motions.Length+" retargetable clips. Check Console warnings and Play before exporting. Failed clips use the previous procedural animations.","OK");
            }catch(Exception ex){Debug.LogError("Overdrive import stopped: "+ex.Message);}
        }
        static Texture2D Texture(string path,bool normal,bool linear,int size,bool mip){
            var t=AssetImporter.GetAtPath(path) as TextureImporter;if(t==null)throw new IOException("Missing texture importer "+path);
            t.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;t.sRGBTexture=!linear&&!normal;t.mipmapEnabled=mip;t.maxTextureSize=size;
            t.alphaSource=TextureImporterAlphaSource.FromInput;t.alphaIsTransparency=!normal&&!linear;t.textureCompression=TextureImporterCompression.Compressed;t.wrapMode=TextureWrapMode.Clamp;
            t.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        static bool ImportMotion(string key){
            string path=Source+"/Motion/"+key+".fbx";var imp=AssetImporter.GetAtPath(path) as ModelImporter;if(imp==null)return false;
            imp.animationType=ModelImporterAnimationType.Human;imp.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;imp.importAnimation=true;imp.importCameras=false;imp.importLights=false;imp.optimizeGameObjects=false;imp.SaveAndReimport();
            var clips=imp.defaultClipAnimations;
            foreach(var clip in clips){clip.loopTime=key=="Idle"||key=="Walk"||key=="Guard"||key=="Swim"||key=="WaterIdle";clip.loopPose=clip.loopTime;clip.lockRootPositionXZ=true;clip.lockRootHeightY=true;clip.lockRootRotation=true;}
            if(clips.Length>0){imp.clipAnimations=clips;imp.SaveAndReimport();}
            foreach(var obj in AssetDatabase.LoadAllAssetsAtPath(path)){
                if(obj is AnimationClip clip&&!clip.name.StartsWith("__preview__")&&clip.humanMotion){
                    string target=Dest+"/Motion/"+key+".anim";var copy=UnityEngine.Object.Instantiate(clip);copy.name=key;
                    var existing=AssetDatabase.LoadAssetAtPath<AnimationClip>(target);
                    if(existing){EditorUtility.CopySerialized(copy,existing);UnityEngine.Object.DestroyImmediate(copy);EditorUtility.SetDirty(existing);}else AssetDatabase.CreateAsset(copy,target);
                    return true;
                }
            }
            Debug.LogWarning(key+" has no retargetable humanoid clip; skipped.");return false;
        }
        static void ImportActor(string key){
            string folder=Source+"/Fighters/"+key,path=folder+"/Actor.fbx";
            var imp=AssetImporter.GetAtPath(path) as ModelImporter;if(imp==null)throw new IOException("Missing fighter model "+key);
            imp.animationType=ModelImporterAnimationType.Human;imp.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;imp.importAnimation=false;imp.importCameras=false;imp.importLights=false;imp.optimizeGameObjects=false;imp.SaveAndReimport();
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);var assetAvatar=AssetDatabase.LoadAllAssetsAtPath(path);
            bool valid=false;foreach(var asset in assetAvatar)if(asset is Avatar av&&av.isValid&&av.isHuman)valid=true;
            if(!valid){imp.animationType=ModelImporterAnimationType.Generic;imp.SaveAndReimport();model=AssetDatabase.LoadAssetAtPath<GameObject>(path);Debug.LogWarning(key+" humanoid avatar not valid; using procedural motion fallback.");}
            var material=AssetDatabase.LoadAssetAtPath<Material>(folder+"/Actor.mat");
            if(!material){material=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(material,folder+"/Actor.mat");}
            material.SetTexture("_BaseMap",Texture(folder+"/BaseColor.png",false,false,1024,true));material.SetColor("_BaseColor",Color.white);
            material.SetTexture("_BumpMap",Texture(folder+"/Normal.png",true,true,1024,true));material.EnableKeyword("_NORMALMAP");
            material.SetTexture("_MetallicGlossMap",Texture(folder+"/MetalSmooth.png",false,true,1024,true));material.EnableKeyword("_METALLICSPECGLOSSMAP");material.SetFloat("_Smoothness",.68f);
            var root=new GameObject(key);try{
                var inst=(GameObject)PrefabUtility.InstantiatePrefab(model);inst.transform.SetParent(root.transform,false);
                var animator=inst.GetComponentInChildren<Animator>();if(animator){animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;}
                Transform head=null,front=null;foreach(var t in inst.GetComponentsInChildren<Transform>(true)){var n=t.name.ToLowerInvariant();if(n.EndsWith("headfront"))front=t;else if(n.EndsWith(":head")||n=="head")head=t;}
                if(head&&front){var d=Vector3.ProjectOnPlane(front.position-head.position,Vector3.up);if(d.sqrMagnitude>.0001f)inst.transform.rotation=Quaternion.Inverse(Quaternion.LookRotation(d));}
                Bounds bounds=default;bool first=true;
                foreach(var render in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
                    render.sharedMaterial=material;render.updateWhenOffscreen=false;if(first){bounds=render.bounds;first=false;}else bounds.Encapsulate(render.bounds);
                }
                if(first||bounds.size.y<.01f)throw new IOException("Missing skin geometry.");
                float scale=1.78f/bounds.size.y;inst.transform.localScale*=scale;
                inst.transform.localPosition=new Vector3(-bounds.center.x*scale,-bounds.min.y*scale,-bounds.center.z*scale);
                foreach(var c in inst.GetComponentsInChildren<Collider>(true))c.enabled=false;
                FighterMesh042.HideHelpers(inst);
                PrefabUtility.SaveAsPrefabAsset(root,Dest+"/Fighters/"+key+".prefab");
            }finally{UnityEngine.Object.DestroyImmediate(root);}
        }
    }
}
