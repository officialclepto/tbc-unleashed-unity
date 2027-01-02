using UnityEngine;

namespace TBC.Preview
{
    // Small runtime lights attached to the arcade collider, also work with imported car visuals.
    public sealed class CityVehicleLights : System.IDisposable
    {
        readonly Light[] beams=new Light[2];readonly Material tailMaterial;
        public CityVehicleLights(PreviewStage stage,Transform vehicle){
            var baseMat=stage.Paint(new Color(.38f,.025f,.035f));
            tailMaterial=new Material(baseMat){name="Runtime brake lamp"};
            if(tailMaterial.HasProperty("_EmissionColor"))tailMaterial.EnableKeyword("_EMISSION");
            for(int i=0;i<2;i++){
                float x=i==0?-.63f:.63f;
                var beam=new GameObject("Night headlamp beam").AddComponent<Light>();beam.transform.SetParent(vehicle,false);
                beam.transform.localPosition=new Vector3(x,.15f,2.03f);beam.transform.localRotation=Quaternion.Euler(6,0,0);
                beam.type=LightType.Spot;beam.range=23;beam.spotAngle=42;beam.intensity=4.1f;beam.color=new Color(.91f,.95f,1);beam.shadows=LightShadows.None;beam.enabled=false;beams[i]=beam;
                var lamp=stage.Box("Auxiliary rear lamp",new Vector3(x,.17f,-2.09f),new Vector3(.23f,.072f,.037f),new Color(.38f,.025f,.035f),false,vehicle);
                lamp.GetComponent<Renderer>().sharedMaterial=tailMaterial;
            }
        }
        public void Tick(bool night,bool driving,bool brake,bool auxiliary){
            bool on=night&&driving&&auxiliary;
            foreach(var beam in beams)if(beam.enabled!=on)beam.enabled=on;
            Color c=brake?new Color(1,.055f,.07f):night?new Color(.78f,.045f,.05f):new Color(.38f,.025f,.035f);
            if(tailMaterial.HasProperty("_BaseColor"))tailMaterial.SetColor("_BaseColor",c);
            if(tailMaterial.HasProperty("_EmissionColor"))tailMaterial.SetColor("_EmissionColor",c*(brake?3:night?1.1f:0));
        }
        public void Dispose(){if(tailMaterial)UnityEngine.Object.Destroy(tailMaterial);}
    }
}
