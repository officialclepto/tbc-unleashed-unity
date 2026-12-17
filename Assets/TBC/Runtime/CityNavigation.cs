using System.Collections.Generic;
using UnityEngine;

namespace TBC.Preview
{
    // Tiny static occupancy grid for the existing district. Generated before dynamic actors spawn.
    // This gives the patrol officer obstruction-aware routes without requiring a NavMesh package.
    public sealed class CityNavigation
    {
        const int W=79,H=39;const float Step=3;
        readonly Vector3 origin=new Vector3(-123,0,-57);
        readonly bool[] open=new bool[W*H],east=new bool[W*H],north=new bool[W*H];
        public CityNavigation(){
            Physics.SyncTransforms();
            for(int i=0;i<open.Length;i++){Vector3 p=Position(i);open[i]=!Physics.CheckCapsule(p+Vector3.up*.44f,p+Vector3.up*1.4f,.36f,~0,QueryTriggerInteraction.Ignore);}
            // Thin walls may lie between otherwise free endpoints. Check links once in the static world.
            for(int i=0;i<open.Length;i++)if(open[i]){
                Vector3 p=Position(i)+Vector3.up*.82f;
                if(i%W<W-1&&open[i+1])east[i]=!Physics.SphereCast(p,.36f,Vector3.right,out _,Step,~0,QueryTriggerInteraction.Ignore);
                if(i/W<H-1&&open[i+W])north[i]=!Physics.SphereCast(p,.36f,Vector3.forward,out _,Step,~0,QueryTriggerInteraction.Ignore);
            }
        }
        Vector3 Position(int i)=>origin+new Vector3((i%W)*Step,.08f,(i/W)*Step);
        int Nearest(Vector3 p){
            int best=-1;float d=float.MaxValue;
            for(int i=0;i<open.Length;i++)if(open[i]){Vector3 delta=Position(i)-p;delta.y=0;float score=delta.sqrMagnitude;if(score<d){best=i;d=score;}}
            return best;
        }
        public Vector3[] Plan(Vector3 from,Vector3 to){
            int start=Nearest(from),end=Nearest(to);
            if(start<0||end<0)return new Vector3[0];
            var previous=new int[open.Length];for(int i=0;i<previous.Length;i++)previous[i]=-1;
            var q=new Queue<int>();q.Enqueue(start);previous[start]=start;
            while(q.Count>0){
                int n=q.Dequeue();if(n==end)break;
                int x=n%W,z=n/W;
                if(x>0&&east[n-1])Visit(n-1,n,previous,q);
                if(x<W-1&&east[n])Visit(n+1,n,previous,q);
                if(z>0&&north[n-W])Visit(n-W,n,previous,q);
                if(z<H-1&&north[n])Visit(n+W,n,previous,q);
            }
            if(previous[end]<0)return new Vector3[0];
            var result=new List<Vector3>();int node=end;
            while(node!=start){result.Add(Position(node));node=previous[node];}
            result.Add(Position(start));result.Reverse();return result.ToArray();
        }
        void Visit(int n,int parent,int[] previous,Queue<int> q){if(open[n]&&previous[n]<0){previous[n]=parent;q.Enqueue(n);}}
    }
}
