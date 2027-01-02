using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TBC.Preview
{
    // Local ornamental plants only: one combined mesh per group, no physics, no global quality changes.
    public static class LocalFoliage043
    {
        static readonly Color[] Tones={
            new Color(.105f,.205f,.075f),new Color(.16f,.30f,.105f),
            new Color(.23f,.37f,.14f),new Color(.29f,.42f,.17f)
        };
        static float Range(System.Random r,float min,float max)=>min+(max-min)*(float)r.NextDouble();
        static Vector3 Direction(System.Random r){
            float y=Range(r,-1,1),a=Range(r,0,Mathf.PI*2),s=Mathf.Sqrt(Mathf.Max(0,1-y*y));
            return new Vector3(s*Mathf.Cos(a),y,s*Mathf.Sin(a));
        }
        public static void Plant(PreviewStage stage,Transform parent,Vector3 ground,float size,int seed){
            Hedge(stage,parent,new[]{ground},size,seed);
        }
        public static void Hedge(PreviewStage stage,Transform parent,Vector3[] grounds,float size,int seed){
            var rand=new System.Random(seed);
            var vertices=new List<Vector3>();var normals=new List<Vector3>();
            var indices=new List<int>[Tones.Length];var materials=new Material[Tones.Length];
            for(int i=0;i<Tones.Length;i++){indices[i]=new List<int>();materials[i]=stage.Paint(Tones[i]);}
            void LeafFace(Vector3 a,Vector3 b,Vector3 c,int shade){
                var normal=Vector3.Cross(b-a,c-a).normalized;
                int start=vertices.Count;
                vertices.Add(a);vertices.Add(b);vertices.Add(c);
                normals.Add(normal);normals.Add(normal);normals.Add(normal);
                indices[shade].Add(start);indices[shade].Add(start+1);indices[shade].Add(start+2);
                // Actual back face, not a single-sided plane that vanishes from half the views.
                vertices.Add(a);vertices.Add(c);vertices.Add(b);
                normals.Add(-normal);normals.Add(-normal);normals.Add(-normal);
                indices[shade].Add(start+3);indices[shade].Add(start+4);indices[shade].Add(start+5);
            }
            const int leavesPerShrub=480;
            foreach(var ground in grounds){
                float height=size*Range(rand,.83f,1.00f),rx=size*Range(rand,.47f,.53f),rz=size*.46f;
                for(int i=0;i<leavesPerShrub;i++){
                    var radial=Direction(rand);
                    // Most leaves on the irregular outer canopy, with interior foliage to fill gaps.
                    float dist=i<leavesPerShrub*3/4?Range(rand,.72f,1.04f):Range(rand,.18f,.76f);
                    float bumps=1+.10f*Mathf.Sin(radial.x*13+radial.z*8+radial.y*6);
                    var center=ground+Vector3.up*(height*.52f)+Vector3.Scale(radial,new Vector3(rx,height*.45f,rz))*dist*bumps;
                    var axis=(Direction(rand)+Vector3.up*.26f).normalized;
                    var right=Vector3.Cross(axis,Mathf.Abs(axis.y)>.90f?Vector3.forward:Vector3.up).normalized;
                    var fold=Vector3.Cross(right,axis).normalized;
                    float length=size*Range(rand,.105f,.205f),width=length*Range(rand,.27f,.48f);
                    Vector3 tip=center+axis*length*.57f,basePoint=center-axis*length*.43f;
                    Vector3 left=center-right*width,rightPoint=center+right*width,ridge=center+fold*length*.11f;
                    int shade=radial.y>.25f?rand.Next(1,4):rand.Next(0,3);
                    LeafFace(basePoint,left,ridge,shade);LeafFace(left,tip,ridge,shade);
                    LeafFace(tip,rightPoint,ridge,shade);LeafFace(rightPoint,basePoint,ridge,shade);
                }
            }
            var mesh=new Mesh{name="TBC local broadleaf planting"};
            if(vertices.Count>65535)mesh.indexFormat=IndexFormat.UInt32;
            mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.subMeshCount=indices.Length;
            for(int i=0;i<indices.Length;i++)mesh.SetTriangles(indices[i],i,false);
            mesh.RecalculateBounds();
            var plant=stage.Group("Detailed broadleaf hedge",Vector3.zero,parent).gameObject;
            var near=stage.Group("Near foliage",Vector3.zero,plant.transform).gameObject;
            near.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=near.AddComponent<MeshRenderer>();renderer.sharedMaterials=materials;
            renderer.shadowCastingMode=ShadowCastingMode.On;renderer.receiveShadows=true;
            stage.TrackMesh(mesh);
            // Use actual individual leaves at distance too, not a green sphere. Each leaf is 24
            // indices (four folded triangles and backs). Keep one in three, gently enlarge,
            // and compact the vertex buffer rather than duplicate the whole near mesh.
            var lowVerts=new List<Vector3>();var lowNormals=new List<Vector3>();
            var lowIndices=new List<int>[Tones.Length];
            for(int shade=0;shade<Tones.Length;shade++){
                var source=indices[shade];lowIndices[shade]=new List<int>();
                for(int i=0;i+23<source.Count;i+=72){
                    Vector3 center=Vector3.zero;
                    for(int k=0;k<24;k++)center+=vertices[source[i+k]];
                    center/=24;
                    for(int k=0;k<24;k++){
                        int original=source[i+k];lowIndices[shade].Add(lowVerts.Count);
                        lowVerts.Add(center+(vertices[original]-center)*1.32f);lowNormals.Add(normals[original]);
                    }
                }
            }
            var low=new Mesh{name="TBC distance broadleaf planting"};
            if(lowVerts.Count>65535)low.indexFormat=IndexFormat.UInt32;
            low.SetVertices(lowVerts);low.SetNormals(lowNormals);low.subMeshCount=Tones.Length;
            for(int i=0;i<Tones.Length;i++)low.SetTriangles(lowIndices[i],i,false);
            low.RecalculateBounds();stage.TrackMesh(low);
            var far=stage.Group("Distance foliage",Vector3.zero,plant.transform).gameObject;
            far.AddComponent<MeshFilter>().sharedMesh=low;
            var farRenderer=far.AddComponent<MeshRenderer>();farRenderer.sharedMaterials=materials;farRenderer.shadowCastingMode=ShadowCastingMode.Off;farRenderer.receiveShadows=true;
            var lod=plant.AddComponent<LODGroup>();
            lod.SetLODs(new[]{new LOD(.12f,new Renderer[]{renderer}),new LOD(.009f,new Renderer[]{farRenderer})});
            lod.RecalculateBounds();
        }
    }
}
