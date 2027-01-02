using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TBC.Preview
{
    // Bounded, near-player mesh tiles instead of scattering thousands of GameObjects.
    // A blade patch can spawn only on the actual land collider, clear of all mapped roads.
    public sealed class NearFieldGrass : IDisposable
    {
        const int Side=8,Radius=2;
        readonly SurveyRoadNetwork roads;
        readonly Transform root;
        readonly Material material;
        readonly Dictionary<Vector2Int,MeshFilter> tiles=new Dictionary<Vector2Int,MeshFilter>();
        readonly List<Vector2Int> remove=new List<Vector2Int>();
        public NearFieldGrass(Transform parent,SurveyRoadNetwork net)
        {
            roads=net;
            var shader=Resources.Load<Shader>("Combat035/Meadow");
            if(!shader||!shader.isSupported)return;
            material=new Material(shader);
            root=new GameObject("Near-field meadow detail").transform;root.SetParent(parent,false);
        }
        public void Tick(Vector3 focus,bool enabled,bool high,float snow)
        {
            if(!root)return;
            root.gameObject.SetActive(enabled&&snow<.78f&&focus.y<8);
            if(!root.gameObject.activeSelf)return;
            var center=new Vector2Int(Mathf.FloorToInt(focus.x/Side),Mathf.FloorToInt(focus.z/Side));
            int radius=high?Radius:1;
            remove.Clear();foreach(var pair in tiles){
                var d=pair.Key-center;if(Mathf.Abs(d.x)>radius||Mathf.Abs(d.y)>radius)remove.Add(pair.Key);
            }
            foreach(var key in remove){var item=tiles[key];if(item){UnityEngine.Object.Destroy(item.sharedMesh);UnityEngine.Object.Destroy(item.gameObject);}tiles.Remove(key);}
            // One new tile/frame, nearest-first; terrain streamed or teleported recently gets time to catch up.
            for(int ring=0;ring<=radius;ring++)for(int z=-ring;z<=ring;z++)for(int x=-ring;x<=ring;x++){
                if(Mathf.Max(Mathf.Abs(x),Mathf.Abs(z))!=ring)continue;
                var key=center+new Vector2Int(x,z);if(tiles.ContainsKey(key))continue;
                tiles[key]=Build(key);return;
            }
        }
        MeshFilter Build(Vector2Int key)
        {
            var rng=new System.Random(unchecked(key.x*73856093^key.y*19349663^74201));
            float Next()=>(float)rng.NextDouble();
            var vs=new List<Vector3>(1024);var colors=new List<Color>(1024);var uv=new List<Vector2>(1024);var tris=new List<int>(2048);
            for(int i=0;i<120;i++){
                Vector3 p=new Vector3((key.x+Next())*Side,0,(key.y+Next())*Side);
                if(!roads.InBounds(p)||roads.Unsafe(p)||roads.InWater(p)||roads.Clearance(p)<2.35f)continue;
                if(!Physics.Raycast(p+Vector3.up*2.5f,Vector3.down,out var h,2.8f,~(1<<2),QueryTriggerInteraction.Ignore)
                    ||!h.collider.name.Contains("Concept flat land"))continue;
                p=h.point+Vector3.up*.008f;
                float brightness=.63f+Next()*.42f;
                for(int blade=0;blade<4;blade++){
                    float a=Next()*Mathf.PI*2;
                    Vector3 across=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                    Vector3 at=p+across*(Next()*.11f);float tall=.07f+Next()*.16f,width=.007f+Next()*.014f;
                    int v=vs.Count;vs.Add(at-across*width);vs.Add(at+across*width);vs.Add(at+Vector3.up*tall+across*(.035f+Next()*.04f));
                    float hue=Next();
                    Color baseColor=Color.Lerp(new Color(.073f,.15f,.034f),new Color(.13f,.22f,.055f),hue)*brightness;
                    Color tipColor=Color.Lerp(new Color(.23f,.37f,.075f),new Color(.39f,.47f,.14f),hue)*brightness;
                    colors.Add(baseColor);colors.Add(baseColor);colors.Add(tipColor);
                    uv.Add(Vector2.zero);uv.Add(Vector2.zero);uv.Add(Vector2.up);
                    tris.Add(v);tris.Add(v+1);tris.Add(v+2);
                }
            }
            if(vs.Count==0)return null;
            var mesh=new Mesh{name="Meadow "+key};mesh.SetVertices(vs);mesh.SetColors(colors);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);
            mesh.RecalculateBounds();mesh.UploadMeshData(true);
            var go=new GameObject(mesh.name);go.transform.SetParent(root,false);
            var f=go.AddComponent<MeshFilter>();f.sharedMesh=mesh;
            var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=material;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=true;return f;
        }
        public void Dispose(){foreach(var f in tiles.Values)if(f)UnityEngine.Object.Destroy(f.sharedMesh);tiles.Clear();if(root)UnityEngine.Object.Destroy(root.gameObject);if(material)UnityEngine.Object.Destroy(material);}
    }
}
