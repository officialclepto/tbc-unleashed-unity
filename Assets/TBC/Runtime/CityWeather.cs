using UnityEngine;

namespace TBC.Preview
{
    // Single dynamic mesh for precipitation; no per-drop GameObjects or physics.
    public sealed class CityWeather : System.IDisposable
    {
        const int Max=620;
        readonly Transform root;
        readonly Mesh mesh;
        readonly MeshRenderer renderer;
        readonly Vector3[] vertices=new Vector3[Max*4], drops=new Vector3[Max];
        readonly int[] triangles=new int[Max*6];
        readonly Material material;
        int mode;float strength=1;
        public int Mode=>mode;public string Label=>mode==0?"CLEAR":mode==1?"RAIN":"SNOW";
        public CityWeather(PreviewStage stage){
            root=stage.Group("Localized precipitation",Vector3.zero);
            mesh=new Mesh{name="Pooled weather streaks"};mesh.MarkDynamic();
            root.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            renderer=root.gameObject.AddComponent<MeshRenderer>();
            var shader=Shader.Find("Universal Render Pipeline/Unlit")??Shader.Find("Unlit/Color")??Shader.Find("Universal Render Pipeline/Lit");
            material=new Material(shader);
            if(material.HasProperty("_Cull"))material.SetFloat("_Cull",0);
            renderer.sharedMaterial=material;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
            var random=new System.Random(901);
            for(int i=0;i<Max;i++){
                drops[i]=new Vector3((float)random.NextDouble()*30-15,(float)random.NextDouble()*15,(float)random.NextDouble()*30-15);
                int v=i*4,t=i*6;triangles[t]=v;triangles[t+1]=v+1;triangles[t+2]=v+2;triangles[t+3]=v+2;triangles[t+4]=v+1;triangles[t+5]=v+3;
            }
            mesh.vertices=vertices;mesh.triangles=triangles;mesh.bounds=new Bounds(new Vector3(0,7,0),new Vector3(36,20,36));renderer.enabled=false;
        }
        public void Cycle(){
            SetMode((mode+1)%3,1);
        }
        public void SetMode(int value,float density){
            strength=Mathf.Clamp01(density);if(mode==value){renderer.enabled=mode!=0&&strength>.01f;return;}mode=value;renderer.enabled=mode!=0&&strength>.01f;
            Color tint=mode==1?new Color(.54f,.68f,.78f):new Color(.91f,.94f,.98f);
            if(material.HasProperty("_BaseColor"))material.SetColor("_BaseColor",tint);
            if(material.HasProperty("_Color"))material.SetColor("_Color",tint);
        }
        public void Tick(Vector3 center,Vector3 cameraRight,float dt,bool low){
            if(mode==0)return;
            root.position=center+Vector3.down*2;
            int count=Mathf.RoundToInt((low?220:Max)*strength);
            for(int i=0;i<Max;i++){
                if(i>=count){for(int j=0;j<4;j++)vertices[i*4+j]=Vector3.zero;continue;}
                Vector3 p=drops[i];p.y-=(mode==1?18f:2.4f)*dt;p.x+=dt*(mode==1?2.5f:.8f);
                if(p.y<0)p.y+=15;if(p.x>15)p.x-=30;drops[i]=p;
                Vector3 right=cameraRight*(mode==1?.021f:.085f);
                Vector3 top=mode==1?new Vector3(-.11f,.85f,0):Vector3.up*.13f;
                int v=i*4;vertices[v]=p-right;vertices[v+1]=p+right;vertices[v+2]=p+top-right;vertices[v+3]=p+top+right;
            }
            mesh.vertices=vertices;mesh.bounds=new Bounds(new Vector3(0,7,0),new Vector3(36,20,36));
        }
        public void Dispose(){if(mesh)Object.Destroy(mesh);if(material)Object.Destroy(material);}
    }
}
