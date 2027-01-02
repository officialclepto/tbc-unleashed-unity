using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TBC.Preview.Editor
{
    // Separate reference scene, not a claim that the provisional downtown layout is surveyed.
    public static class EdisonRoutePreview
    {
        [MenuItem("TBC Tools/Geography/Preview Edison surveyed centerline")]
        public static void Preview(){
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            var lines=File.ReadAllLines("Assets/TBC/Data/parkway_local.csv");
            var points=new List<Vector3>();
            for(int i=1;i<lines.Length;i++){
                if(string.IsNullOrWhiteSpace(lines[i]))continue;
                var row=lines[i].Split(',');
                double e=double.Parse(row[2],CultureInfo.InvariantCulture);
                double n=double.Parse(row[3],CultureInfo.InvariantCulture);
                points.Add(new Vector3((float)(e-383750),0,(float)(n-4761250)));
            }
            if(points.Count<2||Vector3.Distance(points[0],new Vector3(-90.672f,0,-608.612f))>.01f)
                throw new InvalidDataException("Coordinate validation failed.");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects,NewSceneMode.Single);
            var mat=Resources.Load<Material>("PreviewSurface");
            var root=new GameObject("Edison reference — EPSG:32617, provisional width and flat elevation");
            for(int i=1;i<points.Count;i++){
                var p=points[i-1];var q=points[i];var d=q-p;if(d.sqrMagnitude<.0001f)continue;
                var segment=GameObject.CreatePrimitive(PrimitiveType.Cube);segment.name="Centerline segment "+i;segment.transform.SetParent(root.transform);
                segment.transform.position=(p+q)*.5f;segment.transform.rotation=Quaternion.LookRotation(d);
                segment.transform.localScale=new Vector3(6,.1f,d.magnitude+.15f);segment.GetComponent<Renderer>().sharedMaterial=mat;
            }
            Selection.activeGameObject=root;EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("Created "+(points.Count-1)+" reference segments. Width and elevation are NOT surveyed. Save as a separate scene if desired.");
        }
    }
}
