using System;
using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace TBC.Preview.Editor {
    public static class Cast040Importer {
        const string Source="Assets/TBC/LocalCast040",Dest="Assets/TBC/Resources/Cast040";
        static readonly string[] Names={"TP","BigBudBilly","MrNobodyPerfect"};
        [MenuItem("TBC Tools/Assets/Import Build 040 cast pack")]
        public static void Import(){
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            string file=EditorUtility.OpenFilePanel("Select TBC-040-Cast.zip","","zip");if(string.IsNullOrEmpty(file))return;
            try{
                Directory.CreateDirectory(Source);Directory.CreateDirectory(Dest);
                string[] files={"Actor.fbx","BaseColor.png","MetalSmooth.png","Normal.png"};
                using(var zip=ZipFile.OpenRead(file)){
                    foreach(string actor in Names)foreach(string name in files){
                        var entry=zip.GetEntry(actor+"/"+name);if(entry==null||entry.Length<10||entry.Length>26*1024*1024)throw new IOException("Missing or invalid "+actor+"/"+name);
                    }
                    foreach(string actor in Names)foreach(string name in files){
                        var path=Source+"/"+actor+"/"+name;Directory.CreateDirectory(Path.GetDirectoryName(path));
                        using(var input=zip.GetEntry(actor+"/"+name).Open())using(var output=File.Create(path))input.CopyTo(output);
                    }
                }
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                foreach(string actor in Names)Build(actor);
                AssetDatabase.SaveAssets();Debug.Log("Build 040 cast: animated FBX prefabs installed. Open River City and meet the contacts.");
            }catch(Exception ex){Debug.LogError("Cast import stopped: "+ex.Message);}
        }
        static Texture2D Texture(string path,bool normal=false,bool linear=false){
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;importer.sRGBTexture=!linear&&!normal;
            importer.maxTextureSize=1024;importer.mipmapEnabled=true;importer.textureCompression=TextureImporterCompression.Compressed;importer.alphaSource=TextureImporterAlphaSource.FromInput;importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        static void Build(string actor){
            string folder=Source+"/"+actor,src=folder+"/Actor.fbx",prefab=Dest+"/"+actor+".prefab";
            var importer=(ModelImporter)AssetImporter.GetAtPath(src);
            importer.animationType=ModelImporterAnimationType.Generic;importer.importAnimation=true;importer.importCameras=false;importer.importLights=false;importer.optimizeGameObjects=false;importer.SaveAndReimport();
            var clips=importer.defaultClipAnimations;foreach(var clip in clips){clip.loopTime=true;clip.loopPose=true;clip.lockRootPositionXZ=true;clip.lockRootHeightY=true;clip.lockRootRotation=true;}
            if(clips.Length>0){importer.clipAnimations=clips;importer.SaveAndReimport();}
            AnimationClip walk=null,run=null;foreach(var obj in AssetDatabase.LoadAllAssetsAtPath(src))if(obj is AnimationClip clip&&!clip.name.StartsWith("__preview__")){
                if(clip.name.ToLowerInvariant().Contains("walk"))walk=clip;
                if(clip.name.ToLowerInvariant().Contains("run"))run=clip;
            }
            if(!walk||!run)throw new IOException(actor+" missing exported walk or run; prior prefab preserved.");
            string controllerPath=folder+"/Locomotion.controller";
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if(!controller)controller=AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            var machine=controller.layers[0].stateMachine;
            foreach(var state in machine.states)machine.RemoveState(state.state);
            while(controller.parameters.Length>0)controller.RemoveParameter(0);
            controller.AddParameter("Speed",AnimatorControllerParameterType.Float);
            var idle=machine.AddState("Idle");idle.motion=walk;idle.speed=0;
            var walking=machine.AddState("Walk");walking.motion=walk;walking.speed=1;
            var running=machine.AddState("Run");running.motion=run;running.speed=1;
            machine.defaultState=idle;
            Transition(idle,walking,AnimatorConditionMode.Greater,.10f);Transition(walking,idle,AnimatorConditionMode.Less,.08f);
            Transition(walking,running,AnimatorConditionMode.Greater,.65f);Transition(running,walking,AnimatorConditionMode.Less,.58f);
            var material=AssetDatabase.LoadAssetAtPath<Material>(folder+"/Actor.mat");
            if(!material){material=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(material,folder+"/Actor.mat");}
            material.SetTexture("_BaseMap",Texture(folder+"/BaseColor.png"));material.SetColor("_BaseColor",Color.white);
            material.SetTexture("_BumpMap",Texture(folder+"/Normal.png",true,true));material.EnableKeyword("_NORMALMAP");
            material.SetTexture("_MetallicGlossMap",Texture(folder+"/MetalSmooth.png",false,true));material.EnableKeyword("_METALLICSPECGLOSSMAP");material.SetFloat("_Smoothness",.62f);
            var root=new GameObject(actor);try{
                var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(src));model.transform.SetParent(root.transform,false);
                var animator=model.GetComponentInChildren<Animator>();if(!animator)animator=model.AddComponent<Animator>();animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;
                Transform head=null,front=null;
                foreach(var t in model.GetComponentsInChildren<Transform>(true)){string name=t.name.ToLowerInvariant();if(name.EndsWith("headfront"))front=t;else if(name.EndsWith(":head")||name=="head")head=t;}
                if(head&&front){var direction=Vector3.ProjectOnPlane(front.position-head.position,Vector3.up);if(direction.sqrMagnitude>.0001f)model.transform.rotation=Quaternion.Inverse(Quaternion.LookRotation(direction));}
                Bounds bounds=default;bool first=true;
                foreach(var renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>(true)){renderer.sharedMaterial=material;renderer.updateWhenOffscreen=false;if(first){bounds=renderer.bounds;first=false;}else bounds.Encapsulate(renderer.bounds);}
                if(first||bounds.size.y<.001f)throw new IOException(actor+" has no skinned renderer.");
                float scale=bounds.size.y>2.1f||bounds.size.y<1.25f?1.76f/bounds.size.y:1;
                model.transform.localScale*=scale;
                model.transform.localPosition=new Vector3(-bounds.center.x*scale,-bounds.min.y*scale,-bounds.center.z*scale);
                foreach(var c in model.GetComponentsInChildren<Collider>(true))c.enabled=false;
                PrefabUtility.SaveAsPrefabAsset(root,prefab);
            }finally{UnityEngine.Object.DestroyImmediate(root);}
        }
        static void Transition(AnimatorState from,AnimatorState to,AnimatorConditionMode mode,float threshold){
            var tr=from.AddTransition(to);tr.hasExitTime=false;tr.duration=.13f;tr.AddCondition(mode,threshold,"Speed");
        }
    }
}
