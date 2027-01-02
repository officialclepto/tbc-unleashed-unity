using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace TBC.Preview
{
    // Actual horizontal coordinates from the original project's Edison centerline CSV.
    // All terrain heights, road widths, markings and surroundings are illustrative.
    public sealed class EdisonDrive : IDisposable
    {
        public readonly Vector3[] Points;
        public readonly Vector3[] Checkpoints;
        public readonly Vector3 Spawn, CarSpawn;
        public readonly Quaternion Heading;
        public readonly Bounds Bounds;
        readonly List<Mesh> meshes = new List<Mesh>();
        readonly PreviewStage stage;
        readonly DowntownArt art;
        public EdisonDrive(PreviewStage stage, DowntownArt art)
        {
            this.stage=stage;this.art=art;
            var source=Resources.Load<TextAsset>("Geography/EdisonCenterline");
            if(!source)throw new InvalidOperationException("Missing bundled Edison centerline data.");
            var points=new List<Vector3>();var stations=new List<double>();
            var lines=source.text.Split('\n');
            for(int i=1;i<lines.Length;i++){
                if(string.IsNullOrWhiteSpace(lines[i]))continue;
                var row=lines[i].Split(',');
                if(row.Length<4)throw new FormatException("Invalid Edison CSV row "+i);
                double e=double.Parse(row[2],CultureInfo.InvariantCulture),n=double.Parse(row[3],CultureInfo.InvariantCulture);
                points.Add(new Vector3((float)(e-383750d),0,(float)(n-4761250d)));
                stations.Add(double.Parse(row[1],CultureInfo.InvariantCulture));
            }
            if(points.Count!=47||Vector3.Distance(points[0],new Vector3(-90.672f,0,-608.612f))>.01f||
               Vector3.Distance(points[46],new Vector3(105.13f,0,593.644f))>.01f)
                throw new FormatException("Edison source control point mismatch.");
            Points=points.ToArray();
            var bounds=new Bounds(Points[0],Vector3.zero);foreach(var p in Points)bounds.Encapsulate(p);
            bounds.Expand(new Vector3(140,0,100));Bounds=bounds;
            Vector3 initial=(Points[1]-Points[0]).normalized;
            Heading=Quaternion.LookRotation(initial);
            Spawn=Points[0]+initial*2+Vector3.up*.1f;
            CarSpawn=Points[0]+initial*8+Vector3.up*.6f;
            var cp=new List<Vector3>();
            for(double station=150;station<stations[stations.Count-1]-30;station+=180){
                int i=1;while(i<stations.Count-1&&stations[i]<station)i++;
                float t=(float)((station-stations[i-1])/(stations[i]-stations[i-1]));
                cp.Add(Vector3.Lerp(Points[i-1],Points[i],t));
            }
            cp.Add(Points[Points.Length-1]);Checkpoints=cp.ToArray();
            Build();
        }
        public Vector3 DirectionAt(int i){
            if(i==0)return (Points[1]-Points[0]).normalized;
            if(i==Points.Length-1)return (Points[i]-Points[i-1]).normalized;
            return ((Points[i]-Points[i-1]).normalized+(Points[i+1]-Points[i]).normalized).normalized;
        }
        void Build(){
            stage.Box("Flat survey study terrain",Bounds.center+Vector3.down*.31f,new Vector3(Bounds.size.x,.6f,Bounds.size.z),new Color(.21f,.32f,.20f));
            // Two stitched road-edge ribbons; miter vertices limit seams around bends.
            Ribbon("Road shoulder",5.2f,.012f,new Color(.43f,.45f,.43f));
            Ribbon("Edison Parkway pavement",3.75f,.025f,new Color(.14f,.16f,.18f));
            float carry=0;
            for(int i=1;i<Points.Length;i++){
                var a=Points[i-1];var d=Points[i]-a;float length=d.magnitude;var forward=d.normalized;
                for(float dist=carry;dist<length;dist+=10){
                    float drawn=Mathf.Min(3.3f,length-dist);
                    if(drawn>.12f){
                        var line=stage.Box("Center stripe",a+forward*(dist+drawn*.5f)+Vector3.up*.045f,new Vector3(.12f,.012f,drawn),new Color(.97f,.76f,.24f),false);
                        line.transform.rotation=Quaternion.LookRotation(forward);
                    }
                }
                carry=(carry-length)%10;if(carry<0)carry+=10;
            }
            for(int i=0;i<Points.Length;i+=2){
                var heading=DirectionAt(i);var right=Vector3.Cross(Vector3.up,heading);
                art.Lamp(Points[i]+right*6.1f,Mathf.RoundToInt(Quaternion.LookRotation(heading).eulerAngles.y+180));
                for(int side=-1;side<=1;side+=2){
                    var p=Points[i]+right*(side*(11.5f+i%3*2.1f));
                    var tree=stage.Group("Illustrative park tree",p);
                    stage.Part("Trunk",PrimitiveType.Cylinder,new Vector3(0,1.25f,0),new Vector3(.28f,1.25f,.28f),new Color(.31f,.20f,.12f),true,tree);
                    stage.Part("Canopy",PrimitiveType.Sphere,new Vector3(0,3.0f,0),new Vector3(2.8f,3.6f,2.8f),new Color(.20f,.36f,.15f),false,tree);
                }
            }
            var start=stage.Group("Survey route start",Points[0]-DirectionAt(0)*4);start.rotation=Heading;
            stage.Box("Map information sign",new Vector3(0,2.1f,0),new Vector3(4,1.3f,.18f),new Color(.10f,.24f,.23f),false,start);
            var sign=stage.Sign("EDISON PARKWAY\nSURVEY DRIVE",new Vector3(0,2.1f,.101f),new Vector3(0,180,0),1f,Color.white,start);
            var labelBounds=sign.GetComponent<Renderer>().localBounds.size;
            if(labelBounds.x>.001f&&labelBounds.y>.001f)sign.transform.localScale=Vector3.one*Mathf.Min(3.7f/labelBounds.x,1.12f/labelBounds.y);
        }
        void Ribbon(string name,float halfWidth,float y,Color color){
            var v=new Vector3[Points.Length*2];var uv=new Vector2[v.Length];var triangles=new int[(Points.Length-1)*6];
            float distance=0;
            for(int i=0;i<Points.Length;i++){
                if(i>0)distance+=Vector3.Distance(Points[i],Points[i-1]);
                Vector3 tangent=DirectionAt(i),right=Vector3.Cross(Vector3.up,tangent);
                Vector3 inRight=i==0?right:Vector3.Cross(Vector3.up,(Points[i]-Points[i-1]).normalized);
                float miter=Mathf.Min(1.5f,1f/Mathf.Max(.2f,Vector3.Dot(inRight,right)));
                v[i*2]=Points[i]-right*halfWidth*miter+Vector3.up*y;
                v[i*2+1]=Points[i]+right*halfWidth*miter+Vector3.up*y;
                uv[i*2]=new Vector2(0,distance*.2f);uv[i*2+1]=new Vector2(1,distance*.2f);
                if(i==Points.Length-1)continue;
                int j=i*6,k=i*2;
                triangles[j]=k;triangles[j+1]=k+2;triangles[j+2]=k+1;
                triangles[j+3]=k+1;triangles[j+4]=k+2;triangles[j+5]=k+3;
            }
            var mesh=new Mesh{name=name};mesh.vertices=v;mesh.uv=uv;mesh.triangles=triangles;mesh.RecalculateNormals();mesh.RecalculateBounds();meshes.Add(mesh);
            var t=stage.Group(name,Vector3.zero);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=stage.Paint(color);
            // Continuous flat terrain provides collision. Ribbon is a visual surface, so there are no seam bumps.
        }
        public bool IsOutside(Vector3 p)=>p.x<Bounds.min.x+1||p.x>Bounds.max.x-1||p.z<Bounds.min.z+1||p.z>Bounds.max.z-1||p.y< -5;
        public void Dispose(){foreach(var mesh in meshes)if(mesh)UnityEngine.Object.Destroy(mesh);}
    }
}
