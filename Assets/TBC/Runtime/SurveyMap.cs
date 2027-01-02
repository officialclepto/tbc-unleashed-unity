using UnityEngine;

namespace TBC.Preview
{
    // Once-built raster from the same data used to generate actual drivable road geometry.
    public sealed class SurveyMap : System.IDisposable
    {
        const int W=768,H=1224;readonly SurveyRoadNetwork net;
        readonly Texture2D map;Texture2D circle;Rect lastCircle;float circleTime;readonly Color32[] circlePixels=new Color32[160*160];readonly Color32[] pixels=new Color32[W*H];
        Color32 land=new Color32(22,36,38,255),water=new Color32(15,69,92,255),road=new Color32(91,111,117,255),major=new Color32(172,175,157,255);
        public SurveyMap(SurveyRoadNetwork net){
            this.net=net;map=new Texture2D(W,H,TextureFormat.RGBA32,false){name="Actual survey map",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            for(int y=0;y<H;y++)for(int x=0;x<W;x++){
                float east=Mathf.Lerp(net.Min.x,net.Max.x,(float)x/(W-1)),z=Mathf.Lerp(net.Min.y,net.Max.y,(float)y/(H-1));
                pixels[y*W+x]=net.InConceptWater(new Vector3(east,0,z))?water:land;
            }
            foreach(var ring in net.Banks)for(int y=0;y<H;y++){
                float z=Mathf.Lerp(net.Min.y,net.Max.y,(float)y/(H-1));var crossings=new System.Collections.Generic.List<float>();var pts=ring.points;
                for(int i=0,j=pts.Length-1;i<pts.Length;j=i++){var a=pts[i];var b=pts[j];if((a.z>z)!=(b.z>z))crossings.Add(a.x+(b.x-a.x)*(z-a.z)/(b.z-a.z));}
                crossings.Sort();for(int i=1;i<crossings.Count;i+=2){int a=Mathf.Clamp(Mathf.RoundToInt(Mathf.InverseLerp(net.Min.x,net.Max.x,crossings[i-1])*(W-1)),0,W-1);int b=Mathf.Clamp(Mathf.RoundToInt(Mathf.InverseLerp(net.Min.x,net.Max.x,crossings[i])*(W-1)),0,W-1);for(int x=a;x<=b;x++)pixels[y*W+x]=water;}
            }
            foreach(var edge in net.Edges){
                var a=Normalized(net.Nodes[edge.a].Position);var b=Normalized(net.Nodes[edge.b].Position);var p=new Vector2(a.x*(W-1),a.y*(H-1));var q=new Vector2(b.x*(W-1),b.y*(H-1));
                int steps=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(p,q)));
                for(int i=0;i<=steps;i++){
                    var pos=Vector2.Lerp(p,q,(float)i/steps);int x=Mathf.RoundToInt(pos.x),y=Mathf.RoundToInt(pos.y);
                    Dot(x,y,edge.width>=7.5f?major:road);
                    if(edge.width>=7.5f){Dot(x+1,y,major);Dot(x,y+1,major);}
                }
            }
            // Separate elevated crossing, no at-grade links to the streets beneath it.
            for(int x=-326;x<=460;x+=2)foreach(int offset in new[]{-7,7}){
                var uv=Normalized(new Vector3(x,0,742+offset));
                Dot(Mathf.RoundToInt(uv.x*(W-1)),Mathf.RoundToInt(uv.y*(H-1)),new Color32(255,190,90,255));
            }
            map.SetPixels32(pixels);map.Apply(false,true);
        }
        void Dot(int x,int y,Color32 color){if(x>=0&&x<W&&y>=0&&y<H)pixels[y*W+x]=color;}
        public Vector2 Normalized(Vector3 p)=>new Vector2(Mathf.InverseLerp(net.Min.x,net.Max.x,p.x),Mathf.InverseLerp(net.Min.y,net.Max.y,p.z));
        public Vector3 World(Vector2 uv)=>new Vector3(Mathf.Lerp(net.Min.x,net.Max.x,uv.x),0,Mathf.Lerp(net.Min.y,net.Max.y,uv.y));
        public Vector2 OnMap(Vector3 p,Rect rect){var uv=Normalized(p);return new Vector2(rect.x+uv.x*rect.width,rect.y+(1-uv.y)*rect.height);}
        public Vector3 FromMap(Vector2 point,Rect rect)=>World(new Vector2((point.x-rect.x)/rect.width,1-(point.y-rect.y)/rect.height));
        public void Full(Rect rect)=>GUI.DrawTexture(rect,map);
        public Rect Window(Vector3 focus,float worldRadius){
            var uv=Normalized(focus);
            float w=2*worldRadius/(net.Max.x-net.Min.x),h=2*worldRadius/(net.Max.y-net.Min.y);
            return new Rect(Mathf.Clamp(uv.x-w*.5f,0,1-w),Mathf.Clamp(uv.y-h*.5f,0,1-h),w,h);
        }
        public Vector2 OnWindow(Vector3 p,Rect rect,Rect uv){
            var n=Normalized(p);return new Vector2(rect.x+(n.x-uv.x)/uv.width*rect.width,rect.y+(1-(n.y-uv.y)/uv.height)*rect.height);
        }
        public void Radar(Rect rect,Rect uv,bool circular=false){
            if(!circular){GUI.DrawTextureWithTexCoords(rect,map,uv);return;}
            if(!circle){circle=new Texture2D(160,160,TextureFormat.RGBA32,false){filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};circleTime=-1;}
            if(Time.unscaledTime>=circleTime&&(lastCircle!=uv||circleTime<0)){
                circleTime=Time.unscaledTime+.12f;lastCircle=uv;
                for(int y=0;y<160;y++)for(int x=0;x<160;x++){
                    float u=(x+.5f)/160,v=(y+.5f)/160;
                    float d=new Vector2(u-.5f,v-.5f).magnitude;
                    var c=pixels[Mathf.Clamp(Mathf.RoundToInt((uv.y+v*uv.height)*(H-1)),0,H-1)*W+Mathf.Clamp(Mathf.RoundToInt((uv.x+u*uv.width)*(W-1)),0,W-1)];
                    c.a=(byte)(255*Mathf.Clamp01((.5f-d)*160));circlePixels[y*160+x]=c;
                }circle.SetPixels32(circlePixels);circle.Apply(false);
            }GUI.DrawTexture(rect,circle);
        }
        public void Dispose(){if(map)Object.Destroy(map);if(circle)Object.Destroy(circle);}
    }
}
