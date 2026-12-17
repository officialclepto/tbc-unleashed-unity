using System;
using System.Collections.Generic;
using UnityEngine;

namespace TBC.Preview
{
    public sealed partial class SurveyCityPreview
    {
        string streetQuery="",lastQuery,turnCue="Calculating route",pinName="Street pin",distanceLabel="";
        float cueRefresh;
        int zoomLevel;
        bool streetsOpen;
        readonly List<string> streetMatches=new List<string>();
        readonly List<Rect> textBoxes=new List<Rect>();
        readonly HashSet<string> labels=new HashSet<string>();
        Vector2 streetScroll;
        Rect MapWindow(bool full){
            if(signalActive)return map.Window(signalCore,LastSignalRules.InitialRadius+12);
            if(!full)return map.Window(Focus,mode==Mode.Car?146:102);
            if(zoomLevel==0)return new Rect(0,0,1,1);
            var center=map.Normalized(Focus);float s=zoomLevel==1?.29f:.092f;
            return new Rect(Mathf.Clamp(center.x-s*.5f,0,1-s),Mathf.Clamp(center.y-s*.5f,0,1-s),s,s);
        }
        static void MapLine(Rect r,Vector2 a,Vector2 b,float width,Color tint){
            var d=b-a;float start=0,end=1;
            bool Clip(float p,float q){
                if(Mathf.Abs(p)<.00001f)return q>=0;
                if(p<0)start=Mathf.Max(start,q/p);else end=Mathf.Min(end,q/p);
                return start<=end;
            }
            if(Clip(-d.x,a.x-r.xMin)&&Clip(d.x,r.xMax-a.x)&&Clip(-d.y,a.y-r.yMin)&&Clip(d.y,r.yMax-a.y))
                Line(a+d*start,a+d*end,width,tint);
        }
        void MapLabels(Rect bounds,Rect window){
            if(Event.current.type!=EventType.Repaint)return;
            textBoxes.Clear();labels.Clear();
            void Tag(Vector3 p,string name){
                if(string.IsNullOrWhiteSpace(name)||labels.Contains(name))return;
                var xy=map.OnWindow(p,bounds,window);
                int w=Mathf.Clamp(6*name.Length+14,60,142);
                var box=new Rect(xy.x-w*.5f,xy.y-22,w,18);
                if(!bounds.Contains(box.min)||!bounds.Contains(box.max))return;
                foreach(var prev in textBoxes)if(prev.Overlaps(box))return;
                textBoxes.Add(new Rect(box.x-4,box.y-6,w+8,30));labels.Add(name);
                Fill(box,new Color(.014f,.06f,.08f,.89f));Center(box,name,10,Color.white);
            }
            if(zoomLevel==0){
                Tag(new Vector3(-800,0,2170),"NORTHLIGHT");Tag(new Vector3(-2050,0,0),"FRONTIER");
                Tag(new Vector3(-530,0,789),"BLUE WATER");Tag(new Vector3(-460,0,-80),"DOWNTOWN");
                Tag(new Vector3(-580,0,-1425),"SOUTH PARK");Tag(new Vector3(-930,0,-2350),"SOUTH BASIN");
                return;
            }
            Tag(Focus,streetName);
            foreach(var edge in roads.Edges){
                if(textBoxes.Count>=12)break;
                if(edge.width<6&&zoomLevel==1)continue;
                Tag((roads.Nodes[edge.a].Position+roads.Nodes[edge.b].Position)*.5f,edge.name);
            }
        }
        void StreetList(Rect area){
            var field=new Rect(area.x,area.y,area.width-46,32);
            streetQuery=GUI.TextField(field,streetQuery,48);
            if(front.Button(new Rect(field.xMax+4,area.y,42,32),"CLR"))streetQuery="";
            if(lastQuery!=streetQuery){
                lastQuery=streetQuery;streetScroll=Vector2.zero;streetMatches.Clear();
                var unique=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach(var e in roads.Edges)if(roads.Main[e.a]&&!string.IsNullOrEmpty(e.name)&&e.name.IndexOf(streetQuery.Trim(),StringComparison.OrdinalIgnoreCase)>=0&&unique.Add(e.name))streetMatches.Add(e.name);
                streetMatches.Sort(StringComparer.OrdinalIgnoreCase);
            }
            front.Text(new Rect(area.x,area.y+33,area.width,23),streetMatches.Count+" STREETS   /   TAP FOR GPS",11,front.Mint);
            var scroll=new Rect(area.x,area.y+58,area.width,area.height-58);
            streetScroll=GUI.BeginScrollView(scroll,streetScroll,new Rect(0,0,area.width-20,streetMatches.Count*34));
            int start=Math.Max(0,(int)(streetScroll.y/34)-1),last=Math.Min(streetMatches.Count,start+Mathf.CeilToInt(scroll.height/34)+3);
            for(int i=start;i<last;i++)if(front.Button(new Rect(0,i*34,area.width-21,31),streetMatches[i])){
                string name=streetMatches[i];
                var edge=roads.Edges[roads.NearestEdge(Focus,true,name)];
                job=-1;destination=-1;if(Racing)StopRun();
                SetWaypoint(roads.Closest(edge,Focus));pinName=name;menu=false;
            }
            GUI.EndScrollView();
        }
        string LinkName(int before,int after){
            foreach(int id in roads.Links[before])if(roads.Other(id,before)==after)return roads.Edges[id].name;
            return "";
        }
        void StreetReadout(){
            if(SurveyRoadNetwork.OnSpan(Focus)){streetName="Blue Water Bridge";return;}
            int e=roads.NearestEdge(Focus);
            streetName=e>=0?roads.Edges[e].name:"Free roam";
            if(e<0)return;
            var edge=roads.Edges[e];var here=Flat(Focus);
            int n=(roads.Nodes[edge.a].Position-here).sqrMagnitude<(roads.Nodes[edge.b].Position-here).sqrMagnitude?edge.a:edge.b;
            if((roads.Nodes[n].Position-here).sqrMagnitude>15*15)return;
            foreach(int link in roads.Links[n]){
                string other=roads.Edges[link].name;if(string.IsNullOrEmpty(other)||other==streetName)continue;
                string both=streetName+" / "+other;if(both.Length<=22)streetName=both;break;
            }
        }
        void NextTurn(int next){
            if(Time.time<cueRefresh)return;cueRefresh=Time.time+.22f;
            var here=Flat(Focus);
            float distance=0;Vector3 last=here;string cue=null;
            for(int i=next;i<route.Length;i++){
                var pivot=roads.Nodes[route[i]].Position;distance+=Vector3.Distance(last,pivot);last=pivot;
                if(i==0||i+1>=route.Length||cue!=null)continue;
                Vector3 before=pivot-roads.Nodes[route[i-1]].Position,after=roads.Nodes[route[i+1]].Position-pivot;
                if(before.sqrMagnitude<.01f||after.sqrMagnitude<.01f)continue;
                float angle=Vector3.SignedAngle(before,after,Vector3.up);
                string street=LinkName(route[i],route[i+1]);
                if(Mathf.Abs(angle)<42&&street==LinkName(route[i-1],route[i]))continue;
                string direction=Mathf.Abs(angle)>152?"TURN BACK":Mathf.Abs(angle)<30?"CONTINUE":angle>0?"RIGHT":"LEFT";
                cue=$"{distance:0} m   {direction}   /   {street}";
            }
            distance+=Vector3.Distance(last,waypoint);
            distanceLabel=distance>=1000?$"{distance/1000:0.0} km":$"{distance:0} m";
            turnCue=SurveyRoadNetwork.OnSpan(Focus)?"RETURN WEST VIA THE TRUSS":cue??("CONTINUE   /   "+(destination>=0?locations.Places[destination].Street:pinName));
        }
        void SignalRadar(Rect r){
            if(Event.current.type!=EventType.Repaint)return;
            void Ring(float radius,Color color){
                if(radius<.01f)return;
                var origin=r.center;float size=radius*r.width/(2*(LastSignalRules.InitialRadius+12));
                var from=origin+Vector2.right*size;
                for(int i=1;i<=40;i++){
                    float a=i*Mathf.PI/20;var to=origin+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*size;
                    Line(from,to,1.6f,color);from=to;
                }
            }
            Ring(signal.Next,new Color(.9f,.9f,.85f));Ring(signal.Radius,new Color(.15f,.82f,1));
            foreach(var rival in rivals)if(rival.hp>0&&Time.time-rival.shotAt<.58f){
                var p=map.OnWindow(rival.root.position,r,MapWindow(false));if(r.Contains(p))Marker(p,4,front.Gold);
            }
        }
    }
}
