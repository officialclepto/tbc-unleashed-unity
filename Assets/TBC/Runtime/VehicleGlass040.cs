using UnityEngine;

namespace TBC.Preview {
    // A small independent game collider for each window; imported visual glass is only hidden
    // when a separate pane renderer can be matched. No arbitrary mesh destruction.
    public sealed class VehicleGlass040 : MonoBehaviour {
        Collider pane;Renderer glass;ParticleSystem particles;Renderer matched;
        public bool Broken{get;private set;}
        public static VehicleGlass040[] Build(PreviewStage stage,Transform root,Transform visual){
            var output=new VehicleGlass040[4];
            var glassColor=new Color(.16f,.31f,.40f);
            var sizes=new[]{new Vector3(.035f,.38f,1.30f),new Vector3(.035f,.38f,1.30f),new Vector3(1.30f,.40f,.035f),new Vector3(1.30f,.40f,.035f)};
            var centers=new[]{new Vector3(-.73f,.74f,-.22f),new Vector3(.73f,.74f,-.22f),new Vector3(0,.74f,.52f),new Vector3(0,.74f,-1.0f)};
            for(int i=0;i<4;i++){
                var g=stage.Box("Breakable vehicle window "+i,centers[i],sizes[i],glassColor,true,root);
                // A full solid blue box would hide the imported glazing; use small border/impact highlight only.
                var system=g.AddComponent<VehicleGlass040>();system.pane=g.GetComponent<Collider>();system.glass=g.GetComponent<Renderer>();
                system.glass.enabled=false;system.pane.gameObject.layer=0;
                string[] names={"left","right","front","rear"};
                foreach(var renderer in visual.GetComponentsInChildren<Renderer>(true)){
                    var name=renderer.gameObject.name.ToLowerInvariant();
                    if((name.Contains("glass")||name.Contains("window"))&&name.Contains(names[i])&&renderer.bounds.size.magnitude<3.3f){system.matched=renderer;break;}
                }
                var obj=stage.Group("Window fragment burst",Vector3.zero,root);system.particles=obj.gameObject.AddComponent<ParticleSystem>();
                system.particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);var main=system.particles.main;main.loop=false;main.playOnAwake=false;main.startLifetime=.65f;main.startSpeed=3.0f;main.startSize=.06f;main.maxParticles=24;main.simulationSpace=ParticleSystemSimulationSpace.World;main.gravityModifier=1.2f;main.startColor=new Color(.64f,.82f,.89f,.95f);main.duration=.2f;
                var emission=system.particles.emission;emission.enabled=false;var shape=system.particles.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=.14f;
                system.particles.GetComponent<ParticleSystemRenderer>().sharedMaterial=stage.Paint(new Color(.67f,.83f,.88f));
                system.particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);output[i]=system;
            }
            return output;
        }
        public void Shatter(Vector3 point){
            if(Broken)return;Broken=true;pane.enabled=false;if(matched)matched.enabled=false;
            particles.transform.position=point;particles.Emit(20);
        }
        public void Restore(){Broken=false;pane.enabled=true;if(matched)matched.enabled=true;particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);}
    }
}
