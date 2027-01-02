using UnityEngine;
namespace TBC.Preview {
    // One emissive material and a single practical light for the hero home; no per-window light objects.
    public sealed class PoplarLighting041 : MonoBehaviour {
        Material window,pane;Light practical;float next;
        public void Setup(PreviewStage stage,Transform house,Renderer lamp,Light l){
            practical=l;window=new Material(stage.Paint(new Color(.15f,.23f,.26f)));window.EnableKeyword("_EMISSION");
            pane=new Material(window);lamp.sharedMaterial=pane;
            foreach(var r in house.GetComponentsInChildren<Renderer>(true))if(r.name=="Recessed glazing")r.sharedMaterial=window;
        }
        void LateUpdate(){
            if(!window||Time.time<next)return;next=Time.time+.22f;
            float dusk=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.15f,.75f,Shader.GetGlobalFloat("_TBCNight")));
            Color warm=new Color(1f,.61f,.25f);
            window.SetColor("_BaseColor",Color.Lerp(new Color(.13f,.23f,.28f),new Color(.6f,.37f,.16f),dusk));
            window.SetColor("_EmissionColor",warm*dusk*1.6f);pane.SetColor("_EmissionColor",warm*dusk*3f);
            if(practical){var cam=Camera.main;practical.enabled=dusk>.12f&&Shader.GetGlobalFloat("_TBCHigh")>.5f&&cam&&(cam.transform.position-transform.position).sqrMagnitude<45*45;practical.intensity=2.8f*dusk;}
        }
        void OnDestroy(){if(window)Destroy(window);if(pane)Destroy(pane);}
    }
}
