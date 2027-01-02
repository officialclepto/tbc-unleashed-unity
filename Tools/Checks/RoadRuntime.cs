// Console-only geometry adapters. Exercise the actual game graph without requiring the Unity Editor.
// This file lives outside Assets and is included only in the source check executable.
using System;
using System.IO;
using System.Text.Json;
using UnityEngine;
using TBC.Preview;

namespace UnityEngine
{
    public readonly struct Vector2Int
    {
        readonly int x,y;
        public Vector2Int(int x,int y){this.x=x;this.y=y;}
        public override int GetHashCode()=>HashCode.Combine(x,y);
    }
    public struct Vector2
    {
        public float x,y;
        public Vector2(float x,float y){this.x=x;this.y=y;}
        public float magnitude=>MathF.Sqrt(x*x+y*y);
    }
    public struct Vector3
    {
        public float x,y,z;
        public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}
        public static Vector3 operator -(Vector3 a,Vector3 b)=>new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);
        public static Vector3 operator +(Vector3 a,Vector3 b)=>new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3 operator *(Vector3 a,float f)=>new Vector3(a.x*f,a.y*f,a.z*f);
        public static float Dot(Vector3 a,Vector3 b)=>a.x*b.x+a.y*b.y+a.z*b.z;
        public float sqrMagnitude=>Dot(this,this);
        public float magnitude=>MathF.Sqrt(sqrMagnitude);
        public Vector3 normalized=>magnitude>0?this*(1/magnitude):default;
        public static float Distance(Vector3 a,Vector3 b)=>(a-b).magnitude;
        public static Vector3 Lerp(Vector3 a,Vector3 b,float t)=>a+(b-a)*Mathf.Clamp01(t);
    }
    public struct Quaternion
    {
        // Route checks do not exercise rendering or rotation.
        public static Quaternion LookRotation(Vector3 direction)=>throw new NotSupportedException();
    }
    public static class Mathf
    {
        public static float Abs(float n)=>MathF.Abs(n);
        public static float Min(float a,float b)=>MathF.Min(a,b);
        public static float Max(float a,float b)=>MathF.Max(a,b);
        public static int FloorToInt(float n)=>(int)MathF.Floor(n);
        public static float Clamp01(float a)=>Math.Clamp(a,0,1);
        public static float Lerp(float a,float b,float t)=>a+(b-a)*Clamp01(t);
    }
    public sealed class TextAsset
    {
        public string text;
        public static bool operator !(TextAsset asset)=>asset==null;
    }
    public static class Resources
    {
        public static T Load<T>(string path) where T:class=>new TextAsset{text=File.ReadAllText("Assets/TBC/Resources/"+path+".json")} as T;
    }
    public static class JsonUtility
    {
        public static T FromJson<T>(string source)=>JsonSerializer.Deserialize<T>(source,new JsonSerializerOptions{IncludeFields=true});
    }
}
static class RoadRuntime
{
    public static void Check(){
        var graph=new SurveyRoadNetwork();
        if(graph.Edges.Length!=2932||graph.SurveyCount!=2137)throw new Exception("Unexpected graph");
        int center=graph.NearestNode(new Vector3(2,0,-43));
        foreach(var road in new[]{"Frontier Hwy","Northlight Pkwy","South Basin Dr","10th Ave","10th St","Poplar St","Electric Ave"}){
            var id=graph.NearestEdge(graph.Nodes[center].Position,true,road);
            if(id<0)throw new Exception("Missing street "+road);
            var e=graph.Edges[id];var a=graph.Nodes[e.a].Position;var b=graph.Nodes[e.b].Position;
            if(graph.Clearance(Vector3.Lerp(a,b,.5f))>0)throw new Exception("Street indexing");
            var route=graph.Route(center,e.a);var back=graph.Route(e.a,center);
            float Length(int[] path,int from,int to){
                if(path.Length==0||path[0]!=from||path[path.Length-1]!=to)throw new Exception("Missing route "+road);
                float total=0;
                for(int j=1;j<path.Length;j++){
                    if(!graph.Links[path[j-1]].Exists(i=>graph.Other(i,path[j-1])==path[j]))throw new Exception("Route gap");
                    total+=Vector3.Distance(graph.Nodes[path[j-1]].Position,graph.Nodes[path[j]].Position);
                }
                return total;
            }
            var metres=Length(route,center,e.a);
            if(MathF.Abs(metres-Length(back,e.a,center))>.06f)throw new Exception("Asymmetric route");
            Console.WriteLine($"Street round-trip checked   {road}   {metres:0} m each way");
        }
        if(graph.Unsafe(new Vector3(210,28,735))||graph.Unsafe(new Vector3(439,27.7f,751))||
            !graph.Unsafe(new Vector3(210,0,735))||!graph.Unsafe(new Vector3(490,28,751)))throw new Exception("Deck vs water checks");
    }
}
