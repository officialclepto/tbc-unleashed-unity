using System;
using System.Threading.Tasks;

namespace TBC.Preview.Editor
{
    // Deterministic periodic materials. All channels share a height field so highlights
    // follow the recessed mortar, wood grain and aggregate visible in the color texture.
    public static class PortSurfaceSource
    {
        public sealed class Tile
        {
            public readonly byte[] albedo, relief;
            public Tile(int n){albedo=new byte[n*n*4];relief=new byte[n*n*4];}
        }
        static float Sat(float v)=>v<0?0:v>1?1:v;
        static float Mix(float a,float b,float t)=>a+(b-a)*t;
        static float Ease(float x){x=Sat(x);return x*x*(3-2*x);}
        static float Frac(float x)=>x-(float)Math.Floor(x);
        static float Edge(float x)=>.5f-Math.Abs(Frac(x)-.5f);
        static int Wrap(int n,int period)=>((n%period)+period)%period;
        static float Hash(int x,int y,int seed){
            unchecked{
                uint h=(uint)(x*374761393+y*668265263+seed*1442695041);
                h=(h^(h>>13))*1274126177u;
                return ((h^(h>>16))&0xffffff)/16777215f;
            }
        }
        static float Noise(float u,float v,int nx,int ny,int seed){
            float x=u*nx,y=v*ny;
            int ix=(int)Math.Floor(x),iy=(int)Math.Floor(y);
            float sx=Ease(x-ix),sy=Ease(y-iy);
            int a=Wrap(ix,nx),b=Wrap(iy,ny),c=(a+1)%nx,d=(b+1)%ny;
            return Mix(Mix(Hash(a,b,seed),Hash(c,b,seed),sx),Mix(Hash(a,d,seed),Hash(c,d,seed),sx),sy);
        }
        static byte Pack(float v)=>(byte)(Sat(v)*255+.5f);
        // Periodic Voronoi ridges supply irregular crack networks in the top layer.
        static float Crack(float u,float v){
            float a=10,b=10;
            float x=u*5,y=v*5;
            int sx=(int)Math.Floor(x),sy=(int)Math.Floor(y);
            for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++){
                int i=sx+dx,j=sy+dy,k=Wrap(i,5),l=Wrap(j,5);
                float tx=i+.12f+.76f*Hash(k,l,7)-x,ty=j+.12f+.76f*Hash(k,l,17)-y;
                float dist=tx*tx+ty*ty;
                if(dist<a){b=a;a=dist;}else if(dist<b)b=dist;
            }
            return 1-Ease((b-a)*43);
        }
        public static Tile Bake(string kind,int n){
            if(n<64||n>2048||(n&(n-1))!=0)throw new ArgumentOutOfRangeException(nameof(n));
            var result=new Tile(n);var height=new float[n*n];
            Parallel.For(0,n,y=>{
                float v=(y+.5f)/n;
                for(int x=0;x<n;x++){
                    int i=y*n+x,p=4*i;
                    float u=(x+.5f)/n,grain=Hash(x,y,31);
                    float broad=Noise(u,v,4,4,25),medium=Noise(u,v,19,19,12),fine=Noise(u,v,92,92,22);
                    float grit=grain-.5f,ragged=fine-.5f;
                    float level,rough,h,occlusion=1,warm=0;
                    if(kind=="asphalt"||kind=="pavers"){
                        bool road=kind=="asphalt";
                        float fx=u+.027f*(medium-.5f)+.009f*ragged+.0018f*grit;
                        float fy=v+.03f*(Noise(v,u,14,14,3)-.5f)+.007f*ragged;
                        float cracks=Crack(fx,fy)*Ease((broad-.34f)*4);
                        float aggregate=Noise(u,v,n/3,n/3,5);
                        float chip=Ease((aggregate*.76f+grain*.24f-.57f)*5);
                        float grout=road?0:1-Ease((Math.Min(Edge(u*2),Edge(v*2))-.003f+.004f*ragged)*110);
                        float cut=Math.Max(cracks*.76f,grout);
                        level=(road?.66f:.83f)+(broad-.5f)*.23f+(medium-.5f)*.085f+
                              ragged*.085f+grit*(road?.19f:.085f)+chip*(road?.23f:.069f)-cut*.35f;
                        h=.46f+chip*.13f+ragged*.07f+grit*.044f-cut*.34f;
                        rough=(road?.78f:.84f)+ragged*.16f-chip*.2f+cut*.22f;
                        occlusion=1-cut*.48f;warm=(medium-.5f)*.095f;
                    }else if(kind=="grass"){
                        float blades=Noise(u+.018f*medium,v,248,64,15);
                        float dry=Ease((broad*.54f+medium*.46f-.46f)*4);
                        level=.47f+.34f*blades+grain*.14f+ragged*.21f+dry*.11f;
                        h=.34f+.22f*blades+medium*.12f+.1f*grit;rough=.85f+grit*.17f;
                        warm=dry*.28f-.085f;occlusion=.66f+.34f*blades;
                    }else{
                        bool masonry=kind=="brick",clapboard=kind=="siding",shake=kind=="cedar";
                        int rows=masonry?12:clapboard?8:shake?8:12,cols=masonry?5:clapboard?2:shake?12:6;
                        float sy=v*rows+ragged*(masonry?.034f:.009f);
                        int row=(int)Math.Floor(sy);
                        float sx=u*cols+(row&1)*.5f+(shake?.018f:.007f)*ragged;
                        float unit=Hash(Wrap((int)Math.Floor(sx),cols),Wrap(row,rows),81);
                        float a=Frac(sy),end=Edge(sx),vertical=Edge(sy);
                        if(masonry){
                            float joint=Ease((Math.Min(end*2.4f,vertical)-.033f+grit*.019f)*20);
                            level=Mix(.67f+.105f*grit,.65f+.28f*unit+.15f*ragged+.10f*grit+.13f*(medium-.5f),joint);
                            h=.21f+joint*(.46f+unit*.13f)+.065f*ragged+.048f*grit;
                            warm=(unit-.5f)*.22f*joint;occlusion=.72f+.28f*joint;
                            rough=.91f-.17f*unit*joint+ragged*.1f;
                        }else{
                            float wood=shake?Noise(u+.008f*medium,v,236,14,9):Noise(u,v+.004f*medium,15,244,9);
                            float groove=Ease(Math.Min(end*(clapboard?7:1.4f),vertical)*32);
                            float lap=Ease(a*8);
                            level=.76f+unit*.14f+grit*.065f+(wood-.5f)*(shake?.29f:.115f)
                                 -(1-lap)*.16f-(1-groove)*.23f;
                            h=.22f+groove*.20f+.18f*(1-a)+wood*.065f+ragged*.04f;
                            warm=shake?(unit-.5f)*.21f:0;rough=.75f+.15f*(wood-.5f)+.14f*(1-lap);
                            occlusion=.64f+.36f*groove;
                        }
                    }
                    result.albedo[p]=Pack(level+warm);result.albedo[p+1]=Pack(level);
                    result.albedo[p+2]=Pack(level-warm*.77f);result.albedo[p+3]=Pack(rough);
                    result.relief[p+2]=Pack(occlusion);result.relief[p+3]=Pack(h);height[i]=h;
                }
            });
            Parallel.For(0,n,y=>{
                for(int x=0;x<n;x++){
                    int i=y*n+x;
                    float gain=kind=="grass"?1.6f:kind=="asphalt"?2.1f:2.5f;
                    float dx=(height[y*n+(x+n-1)%n]-height[y*n+(x+1)%n])*gain;
                    float dy=(height[((y+n-1)%n)*n+x]-height[((y+1)%n)*n+x])*gain;
                    float f=.5f/(float)Math.Sqrt(1+dx*dx+dy*dy);
                    result.relief[4*i]=Pack(.5f+dx*f);result.relief[4*i+1]=Pack(.5f+dy*f);
                }
            });
            return result;
        }
    }
}
