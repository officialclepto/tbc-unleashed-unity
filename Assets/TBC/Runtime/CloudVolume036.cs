using UnityEngine;
namespace TBC.Preview
{
    // Periodic, low-resolution 3D density field. Sampling a volume is much cheaper than
    // recomputing many octaves of procedural noise for every skyline pixel.
    public static class CloudVolume036
    {
        static float Hash(int x,int y,int z,int seed){
            unchecked{uint h=(uint)(x*73856093^y*19349663^z*83492791^seed);h^=h>>16;h*=0x7feb352du;h^=h>>15;h*=0x846ca68bu;h^=h>>16;return (h&65535)/65535f;}
        }
        static float Periodic(float x,float y,float z,int n,int seed){
            x*=n;y*=n;z*=n;int a=Mathf.FloorToInt(x),b=Mathf.FloorToInt(y),c=Mathf.FloorToInt(z);
            float u=x-a,v=y-b,w=z-c;u=u*u*(3-2*u);v=v*v*(3-2*v);w=w*w*(3-2*w);
            float H(int dx,int dy,int dz)=>Hash((a+dx)%n,(b+dy)%n,(c+dz)%n,seed);
            return Mathf.Lerp(Mathf.Lerp(Mathf.Lerp(H(0,0,0),H(1,0,0),u),Mathf.Lerp(H(0,1,0),H(1,1,0),u),v),
                Mathf.Lerp(Mathf.Lerp(H(0,0,1),H(1,0,1),u),Mathf.Lerp(H(0,1,1),H(1,1,1),u),v),w);
        }
        public static Texture3D Create(){
            if(!SystemInfo.supports3DTextures)return null;
            const int n=32;var colors=new Color32[n*n*n];
            for(int z=0;z<n;z++)for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                float a=(x+.5f)/n,b=(y+.5f)/n,c=(z+.5f)/n;
                float large=Periodic(a,b,c,4,317),middle=Periodic(a,b,c,8,886),small=Periodic(a,b,c,16,493);
                float shape=.65f*large+.25f*middle+.10f*small;
                colors[x+n*(y+n*z)]=new Color32((byte)(shape*255),(byte)(small*255),0,255);
            }
            var volume=new Texture3D(n,n,n,TextureFormat.RGBA32,false){name="TBC periodic cloud density",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Bilinear};
            volume.SetPixels32(colors);volume.Apply(false,true);return volume;
        }
    }
}
