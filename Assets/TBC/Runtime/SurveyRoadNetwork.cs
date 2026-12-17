using System;
using System.Collections.Generic;
using UnityEngine;

namespace TBC.Preview
{
    // Source: owner's original TIGER/Line reference view. Scale .4 is intentional gameplay compression.
    public sealed class SurveyRoadNetwork
    {
        [Serializable] public class Point {public float x,z;public Vector3 Position=>new Vector3(x,0,z);}
        [Serializable] public class Edge {public int a,b;public string name;public float width;}
        [Serializable] public class Ring {public Point[] points;}
        [Serializable] sealed class Data {public Data(){}public string source;public float scale;public int originalLines;public Point[] nodes;public Edge[] edges;public Ring[] banks;}
        public readonly Point[] Nodes;public readonly Edge[] Edges;public readonly Ring[] Banks;
        public readonly List<int>[] Links;public readonly bool[] Main;
        public readonly Vector2 Min=new Vector2(-2700,-2650),Max=new Vector2(590,2600);
        public readonly int SurveyCount;
        readonly Dictionary<Vector2Int,List<int>> cells=new Dictionary<Vector2Int,List<int>>();
        const float Cell=32f;
        public SurveyRoadNetwork(){
            var asset=Resources.Load<TextAsset>("Geography/PortHuronRoads");
            if(!asset)throw new InvalidOperationException("Missing PortHuronRoads.json");
            var d=JsonUtility.FromJson<Data>(asset.text);
            SurveyCount=d.edges.Length;Banks=d.banks;
            var outer=Resources.Load<TextAsset>("Geography/OuterRoads");
            if(!outer)throw new InvalidOperationException("Missing OuterRoads.json");
            var expansion=JsonUtility.FromJson<Data>(outer.text);
            if(expansion.originalLines!=d.nodes.Length)throw new InvalidOperationException("Rebuild the outer road connectors for this survey");
            var nodes=new List<Point>(d.nodes);nodes.AddRange(expansion.nodes);Nodes=nodes.ToArray();
            var edges=new List<Edge>(d.edges);edges.AddRange(expansion.edges);Edges=edges.ToArray();
            Links=new List<int>[Nodes.Length];for(int i=0;i<Links.Length;i++)Links[i]=new List<int>();
            for(int i=0;i<Edges.Length;i++){
                var e=Edges[i];Links[e.a].Add(i);Links[e.b].Add(i);
                Vector3 a=Nodes[e.a].Position,b=Nodes[e.b].Position;float margin=e.width*.5f+1;
                for(int x=Mathf.FloorToInt((Mathf.Min(a.x,b.x)-margin)/Cell);x<=Mathf.FloorToInt((Mathf.Max(a.x,b.x)+margin)/Cell);x++)
                for(int z=Mathf.FloorToInt((Mathf.Min(a.z,b.z)-margin)/Cell);z<=Mathf.FloorToInt((Mathf.Max(a.z,b.z)+margin)/Cell);z++){
                    var key=new Vector2Int(x,z);
                    if(!cells.TryGetValue(key,out var list)){list=new List<int>();cells[key]=list;}list.Add(i);
                }
            }
            // Use the largest component for missions/traffic. Keep disconnected roads visible.
            bool[] seen=new bool[Nodes.Length];List<int> best=new List<int>();
            for(int i=0;i<Nodes.Length;i++)if(!seen[i]){
                var component=new List<int>{i};seen[i]=true;
                for(int j=0;j<component.Count;j++)foreach(int ei in Links[component[j]]){
                    int n=Other(ei,component[j]);if(!seen[n]){seen[n]=true;component.Add(n);}
                }
                if(component.Count>best.Count)best=component;
            }
            Main=new bool[Nodes.Length];foreach(int n in best)Main[n]=true;
        }
        public int Other(int edge,int node)=>Edges[edge].a==node?Edges[edge].b:Edges[edge].a;
        public Vector3 Closest(Edge e,Vector3 p){
            var a=Nodes[e.a].Position;var b=Nodes[e.b].Position;var d=b-a;
            p.y=0;return a+d*Mathf.Clamp01(Vector3.Dot(p-a,d)/Mathf.Max(.001f,d.sqrMagnitude));
        }
        public float Clearance(Vector3 p){
            int x=Mathf.FloorToInt(p.x/Cell),z=Mathf.FloorToInt(p.z/Cell);float best=Cell*1.4f;
            for(int i=x-1;i<=x+1;i++)for(int j=z-1;j<=z+1;j++)if(cells.TryGetValue(new Vector2Int(i,j),out var list))
                foreach(int ei in list){var e=Edges[ei];var c=Closest(e,p);float dist=new Vector2(p.x-c.x,p.z-c.z).magnitude-e.width*.5f;best=Mathf.Min(best,dist);}
            return best;
        }
        public int NearestEdge(Vector3 p,bool main=false,string name=null){
            int index=-1;float best=float.MaxValue;
            for(int i=0;i<Edges.Length;i++){
                var e=Edges[i];if(main&&!Main[e.a]||name!=null&&!string.Equals(e.name,name,StringComparison.OrdinalIgnoreCase))continue;
                var c=Closest(e,p);float dist=(c-new Vector3(p.x,0,p.z)).sqrMagnitude;
                if(dist<best){best=dist;index=i;}
            }
            return index;
        }
        public int NearestNode(Vector3 p,bool main=true){
            int k=-1;float best=float.MaxValue;p.y=0;
            for(int i=0;i<Nodes.Length;i++){if(main&&!Main[i])continue;float d=(Nodes[i].Position-p).sqrMagnitude;if(d<best){best=d;k=i;}}
            return k;
        }
        public bool InBounds(Vector3 p)=>p.x>Min.x&&p.x<Max.x&&p.z>Min.y&&p.z<Max.y;
        // Fictional shoreline beyond the recorded Black River.
        // This conservative concept coast stays east of every mapped north street.
        public const float ConceptCoastSouth=-2650f;
        public static float CoastX(float z){
            if(z<-1750)return -485f;
            if(z<-1280)return Mathf.Lerp(-485,-110,(z+1750)/470);
            if(z<-850)return Mathf.Lerp(-110,104,(z+1280)/430);
            if(z<-440)return Mathf.Lerp(104,184,(z+850)/410);
            if(z<0)return Mathf.Lerp(184,174,(z+440)/440);
            if(z<100)return Mathf.Lerp(174,122,z/100);
            if(z<200)return Mathf.Lerp(122,18,(z-100)/100);
            if(z<300)return Mathf.Lerp(18,-38,(z-200)/100);
            if(z<580)return -38f;
            if(z<700)return Mathf.Lerp(-38f,52f,(z-580)/120);
            if(z<920)return 52f;
            if(z<1000)return Mathf.Lerp(52f,100f,(z-920)/80);
            return 100f;
        }
        public bool InConceptWater(Vector3 p)=>p.z>=ConceptCoastSouth&&p.x>=CoastX(p.z);
        public bool InWater(Vector3 p){
            if(InConceptWater(p))return true;
            foreach(var b in Banks){
                bool inside=false;var a=b.points;
                for(int i=0,j=a.Length-1;i<a.Length;j=i++){
                    var u=a[i];var v=a[j];
                    if((u.z>p.z)!=(v.z>p.z)&&p.x<(v.x-u.x)*(p.z-u.z)/(v.z-u.z)+u.x)inside=!inside;
                }
                if(inside)return true;
            }
            return false;
        }
        public static bool BridgeCorridor(Vector3 p)=>p.x>=-326&&p.x<=465&&Mathf.Abs(p.z-742)<19;
        public static bool OnSpan(Vector3 p)=>p.x>=-306&&p.x<=462&&Mathf.Abs(p.z-742)<(p.x>381?31:14)&&p.y>=Mathf.Clamp01((p.x+306)/378)*27.64f-1;
        public bool Unsafe(Vector3 p)=>!InBounds(p)||(!OnSpan(p)&&InWater(p)&&Clearance(p)>.65f);
        public Vector3 NamedPoint(string name,Vector3 approx,out Quaternion heading){
            int i=NearestEdge(approx,true,name);if(i<0)i=NearestEdge(approx,true);
            var e=Edges[i];var a=Nodes[e.a].Position;var b=Nodes[e.b].Position;
            heading=Quaternion.LookRotation((b-a).normalized);return Vector3.Lerp(a,b,.5f);
        }
        public int[] Route(int start,int goal){
            if(start<0||goal<0)return Array.Empty<int>();
            int n=Nodes.Length;var distance=new float[n];var previous=new int[n];var visited=new bool[n];
            for(int i=0;i<n;i++){distance[i]=float.PositiveInfinity;previous[i]=-1;}distance[start]=0;
            var open=new SortedSet<(float cost,int id)>();open.Add((0f,start));
            while(open.Count>0){
                var current=open.Min;open.Remove(current);int u=current.id;
                if(u==goal)break;visited[u]=true;
                foreach(int link in Links[u]){
                    int v=Other(link,u);if(visited[v])continue;
                    float next=current.cost+Vector3.Distance(Nodes[u].Position,Nodes[v].Position);
                    if(next>=distance[v])continue;
                    open.Remove((distance[v],v));distance[v]=next;previous[v]=u;open.Add((next,v));
                }
            }
            if(start!=goal&&previous[goal]<0)return Array.Empty<int>();
            var path=new List<int>();for(int u=goal;u>=0;u=previous[u]){path.Add(u);if(u==start)break;}path.Reverse();return path.ToArray();
        }
    }
}
