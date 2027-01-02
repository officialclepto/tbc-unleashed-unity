using System.Collections.Generic;
using UnityEngine;

namespace TBC.Preview {
    // One lightweight mesh per canopy, with sewn cells, two fabric colors and suspension lines.
    public sealed class RamAirCanopy042 : MonoBehaviour {
        Mesh mesh;
        float inflate;
        void OnEnable(){inflate=0;transform.localScale=new Vector3(.18f,.35f,.18f);}
        void Update(){
            inflate=Mathf.Min(1,inflate+Time.deltaTime/1.1f);
            float eased=Mathf.SmoothStep(0,1,inflate);
            transform.localScale=new Vector3(Mathf.Lerp(.18f,1,eased),Mathf.Lerp(.35f,1,eased),Mathf.Lerp(.18f,1,eased));
        }
        void OnDestroy(){if(mesh)Destroy(mesh);}
        static Vector3 Fabric(float u,float v,bool top){
            float arch=.54f*(1-u*u);
            float rib=.035f*Mathf.Sin((u+1)*Mathf.PI*5);
            float profile=Mathf.Sin(v*Mathf.PI);
            return new Vector3(u*2.10f,.09f+arch+rib+(top?.34f:.03f)*profile,(v-.5f)*2.15f*(1-.16f*u*u));
        }
        public static Transform Build(PreviewStage stage,Transform parent,Color fabric,Color stripe){
            var rig=stage.Group("Ram-air parachute • 10 cells",Vector3.up*3.25f,parent);
            var skin=rig.gameObject.AddComponent<RamAirCanopy042>();
            var verts=new List<Vector3>();var uv=new List<Vector2>();
            var triangles=new[]{new List<int>(),new List<int>(),new List<int>()};
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int material){
                int n=verts.Count;verts.AddRange(new[]{a,b,c,d});
                uv.AddRange(new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up});
                triangles[material].AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
            }
            const int cells=20,chord=6;
            for(int x=0;x<cells;x++){
                float u=-1+2f*x/cells,w=-1+2f*(x+1)/cells;
                int material=x<2||x>=cells-2||x==9||x==10?1:0;
                for(int z=0;z<chord;z++){
                    float v=(float)z/chord,t=(float)(z+1)/chord;
                    Quad(Fabric(u,v,true),Fabric(u,t,true),Fabric(w,t,true),Fabric(w,v,true),material);
                    Quad(Fabric(u,v,false),Fabric(w,v,false),Fabric(w,t,false),Fabric(u,t,false),material);
                }
            }
            // Closed wing tips, rounded leading/trailing edges, dark cell seams.
            for(int i=0;i<chord;i++){
                float v=(float)i/chord,t=(float)(i+1)/chord;
                foreach(float u in new[]{-1f,1f}){
                    var a=Fabric(u,v,true);var b=Fabric(u,t,true);var c=Fabric(u,t,false);var d=Fabric(u,v,false);
                    if(u<0)Quad(a,b,c,d,1);else Quad(b,a,d,c,1);
                }
            }
            for(int i=0;i<=10;i++){
                float u=-1+i*.2f;
                foreach(float v in new[]{.16f,.76f}){
                    Vector3 a=Fabric(u,v,false),b=new Vector3(u<0?-.29f:.29f,-1.79f,(v-.5f)*.18f);
                    Vector3 p=Vector3.right*.009f,q=Vector3.forward*.009f;
                    Quad(a-p,b-p,b+p,a+p,2);Quad(a+p,b+p,b-p,a-p,2);
                    Quad(a-q,b-q,b+q,a+q,2);Quad(a+q,b+q,b-q,a-q,2);
                }
            }
            skin.mesh=new Mesh{name="TBC ram-air canopy 042"};
            skin.mesh.SetVertices(verts);skin.mesh.SetUVs(0,uv);skin.mesh.subMeshCount=3;
            for(int i=0;i<3;i++)skin.mesh.SetTriangles(triangles[i],i);
            skin.mesh.RecalculateNormals();skin.mesh.RecalculateBounds();
            rig.gameObject.AddComponent<MeshFilter>().sharedMesh=skin.mesh;
            var render=rig.gameObject.AddComponent<MeshRenderer>();
            render.sharedMaterials=new[]{stage.Paint(fabric),stage.Paint(stripe),stage.Paint(new Color(.09f,.12f,.15f))};
            render.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            rig.gameObject.SetActive(false);return rig;
        }
    }
}
