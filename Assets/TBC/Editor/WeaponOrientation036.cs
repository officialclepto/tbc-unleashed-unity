using System.Collections.Generic;
using UnityEngine;
namespace TBC.Preview.Editor
{
    // Side silhouettes sampled from the six supplied FBX files in Blender.
    // Evaluate all proper cardinal rotations; the narrow dimension must be width.
    // This avoids assuming that Unity and Blender agree on FBX axis signs.
    internal static class WeaponOrientation036
    {
        const int W=16,H=10;
        static readonly string[] Templates={null,"1111100000000000111100000000000001111000000000001111100000000000011111111000000001111110110000001111111011000001111101000101110111000100010111011111110001011111","0000000101000000001100000000000001010000000000000000000000000000000011100000000000111110010000000111111111000000011110100100011111010000010000111111111111111100","0000011000000000110000000000000010000000000000000000000000000000111110000000000011111110000000000000101111111000100001011001111110000001111111111111111110111101",null,"1000000000000000000000000000000000001110000000000000111000000000100111101111100010001100111111010001101111111101000111111111111100001111100001110000010010000111","1000000000000000000110000000000010011000000000000001110000000000000111000000000010011110111000001001111111100101000011111000010100001101100000010000110110000000","0000101100000000000010101000000000000011100000000000000111100110100011011100011010011011101101101000000000110110100100001111111110000000111111111000001111111110"};
        static readonly float[] BarrelHeights={0,0.85065f,0.80293f,0.80061f,0,0.78999f,0.73529f,0.80140f};
        static readonly float[] GripAlong={0,0.18f,0.29f,0.21f,0,0.33f,0.31f,0.5f};
        static readonly Vector3[] Axes={Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back};
        static List<Vector3> Points(GameObject model){
            var list=new List<Vector3>();foreach(var f in model.GetComponentsInChildren<MeshFilter>(true)){
                if(!f.sharedMesh)continue;
                foreach(var v in f.sharedMesh.vertices)list.Add(model.transform.InverseTransformPoint(f.transform.TransformPoint(v)));
            }return list;
        }
        static Bounds Box(List<Vector3> vertices,Quaternion q){
            var b=new Bounds(q*vertices[0],Vector3.zero);foreach(var v in vertices)b.Encapsulate(q*v);return b;
        }
        static int Distance(bool[] map,int i){
            int x=i%W,y=i/W,best=5;
            for(int dy=-2;dy<=2;dy++)for(int dx=-2;dx<=2;dx++){
                int a=x+dx,b=y+dy;if(a>=0&&a<W&&b>=0&&b<H&&map[a+b*W])best=Mathf.Min(best,Mathf.Abs(dx)+Mathf.Abs(dy));
            }return best;
        }
        public static bool Align(GameObject model,int slot,float length,out Vector3 muzzle){
            muzzle=Vector3.zero;var points=Points(model);if(points.Count<20||slot<1||slot>=Templates.Length||Templates[slot]==null)return false;
            var reference=new bool[W*H];for(int i=0;i<reference.Length;i++)reference[i]=Templates[slot][i]=='1';
            float best=float.PositiveInfinity;Quaternion chosen=Quaternion.identity;
            foreach(var forward in Axes)foreach(var up in Axes){
                if(Mathf.Abs(Vector3.Dot(forward,up))>.1f)continue;
                Quaternion q=Quaternion.Inverse(Quaternion.LookRotation(forward,up));var box=Box(points,q);
                if(box.size.z<box.size.y||box.size.y<box.size.x||box.size.x<.00001f)continue;
                var mark=new bool[W*H];foreach(var v in points){
                    Vector3 p=q*v-box.min;
                    int x=Mathf.Clamp((int)(p.z/box.size.z*W),0,W-1),y=Mathf.Clamp((int)(p.y/box.size.y*H),0,H-1);mark[x+y*W]=true;
                }
                float score=0;int count=0;for(int i=0;i<mark.Length;i++){
                    if(mark[i]){score+=Distance(reference,i);count++;}
                    if(reference[i]){score+=Distance(mark,i);count++;}
                }
                score/=Mathf.Max(1,count);if(score<best){best=score;chosen=q;}
            }
            if(float.IsInfinity(best)||best>1.35f)return false;
            var bounds=Box(points,chosen);float scale=length/bounds.size.z;
            model.transform.localRotation=chosen;model.transform.localScale=Vector3.one*scale;
            float gripZ=Mathf.Lerp(bounds.min.z,bounds.max.z,GripAlong[slot])*scale;
            float gripY=Mathf.Lerp(bounds.min.y,bounds.max.y,slot==1?.30f:.36f)*scale;
            model.transform.localPosition=new Vector3(-bounds.center.x*scale,-gripY,-gripZ);
            muzzle=new Vector3(0,Mathf.Lerp(bounds.min.y,bounds.max.y,BarrelHeights[slot])*scale-gripY,bounds.max.z*scale-gripZ);
            Debug.Log("Build 036 slot "+slot+" silhouette orientation score "+best.ToString("F3"));
            return true;
        }
    }
}
