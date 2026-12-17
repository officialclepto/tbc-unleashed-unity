using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TBC.Preview.Editor
{
    // Local build cache. The user's own Materials/City assets always take priority.
    public static class PortAssetSetup
    {
        const string Folder="Assets/TBC/Resources/PortHuronBakes";
        [MenuItem("TBC Tools/Build 033/Prepare local detail and motion")]
        public static void Prepare(){
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/TBC/Resources","PortHuronBakes");
            try{
                string[] kinds={"asphalt","brick","pavers","siding","roof","grass","cedar"};
                for(int i=0;i<kinds.Length;i++){
                    string kind=kinds[i],prefix=Folder+"/"+kind;
                    if(File.Exists("Assets/TBC/Resources/Crossfire030/"+kind+"Color.asset")&&File.Exists("Assets/TBC/Resources/Crossfire030/"+kind+"Relief.asset"))continue;
                    if(File.Exists(prefix+"Color.asset")&&File.Exists(prefix+"Relief.asset"))continue;
                    if(!Application.isBatchMode)EditorUtility.DisplayProgressBar("Build 033 • Port Huron","Generating "+kind+" textures",(float)i/kinds.Length);
                    int n=kind=="asphalt"||kind=="brick"?1024:512;
                    var tile=PortSurfaceSource.Bake(kind,n);
                    Save(prefix+"Color.asset",tile.albedo,n,false);
                    Save(prefix+"Relief.asset",tile.relief,n,true);
                }
                CrossfireImport.PrepareBadges();
                CaptureActions();
                AssetDatabase.SaveAssets();
            }finally{if(!Application.isBatchMode)EditorUtility.ClearProgressBar();}
        }
        static void Save(string path,byte[] pixels,int n,bool linear){
            if(File.Exists(path))return;
            var t=new Texture2D(n,n,TextureFormat.RGBA32,true,linear){
                name=Path.GetFileNameWithoutExtension(path),wrapMode=TextureWrapMode.Repeat,
                filterMode=FilterMode.Trilinear,anisoLevel=4
            };
            t.SetPixelData(pixels,0);t.Apply(true,false);AssetDatabase.CreateAsset(t,path);
        }
        static void CaptureActions(){
            // Bind only animation sub-assets from the installed player model or its controller's dependencies.
            const string player="Assets/TBC/Resources/Characters/Clepto.prefab";
            const string file=Folder+"/CleptoActions.asset";
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(player);
            var bank=AssetDatabase.LoadAssetAtPath<CleptoActions>(file);
            if(!prefab){
                Debug.Log("Build 033: player prefab absent. Using articulated fallback.");return;
            }
            var sources=AssetDatabase.GetDependencies(player,true);
            string best=null;int score=0;
            foreach(string path in sources){
                string ext=Path.GetExtension(path).ToLowerInvariant();
                if(ext!=".glb"&&ext!=".fbx"&&ext!=".gltf")continue;
                int count=0;
                foreach(var obj in AssetDatabase.LoadAllAssetsAtPath(path))
                    if(obj is AnimationClip clip&&!clip.humanMotion&&CleptoActions.ActionName(clip.name)!=null)count++;
                if(count>score){best=path;score=count;}
            }
            if(!bank&&best==null){Debug.Log("Build 033: no matching player animation sub-assets. Using procedural actions.");return;}
            if(!bank){bank=ScriptableObject.CreateInstance<CleptoActions>();AssetDatabase.CreateAsset(bank,file);}
            var available=new System.Collections.Generic.List<CleptoActions.Take>();
            if(best!=null)foreach(var obj in AssetDatabase.LoadAllAssetsAtPath(best)){
                if(!(obj is AnimationClip clip)||clip.humanMotion||clip.length<=0)continue;
                string key=CleptoActions.ActionName(clip.name);if(key==null)continue;
                var tracks=new System.Collections.Generic.Dictionary<string,AnimationCurve[]>();
                foreach(var binding in AnimationUtility.GetCurveBindings(clip)){
                    if(binding.type!=typeof(Transform)||!binding.propertyName.StartsWith("m_LocalRotation.",StringComparison.Ordinal))continue;
                    string bone=CleptoActions.Bone(binding.path);
                    if(!CleptoActions.IsLimb(bone))continue;
                    int axis="xyzw".IndexOf(binding.propertyName[binding.propertyName.Length-1]);if(axis<0)continue;
                    if(!tracks.TryGetValue(bone,out var values))tracks.Add(bone,values=new AnimationCurve[4]);
                    values[axis]=AnimationUtility.GetEditorCurve(clip,binding);
                }
                int frames=Math.Max(2,Mathf.CeilToInt(clip.length*30)+1);
                var names=new System.Collections.Generic.List<string>();
                var poses=new System.Collections.Generic.List<Quaternion>();
                foreach(var pair in tracks){
                    var c=pair.Value;if(Array.Exists(c,v=>v==null))continue;
                    names.Add(pair.Key);
                    for(int i=0;i<frames;i++){
                        float t=clip.length*i/(frames-1);
                        poses.Add(new Quaternion(c[0].Evaluate(t),c[1].Evaluate(t),c[2].Evaluate(t),c[3].Evaluate(t)).normalized);
                    }
                }
                if(names.Count>=6)available.Add(new CleptoActions.Take{key=key,bones=names.ToArray(),frames=frames,rotations=poses.ToArray()});
            }
            bank.actor=prefab;bank.takes=available.ToArray();EditorUtility.SetDirty(bank);
            Debug.Log("Build 033: mapped "+available.Count+" local action clips from "+(best??"procedural fallback")+".");
        }
    }
}
