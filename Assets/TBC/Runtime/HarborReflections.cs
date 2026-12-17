using UnityEngine;
using UnityEngine.Rendering;

namespace TBC.Preview
{
    // A single time-sliced local probe, enabled only for the Quality preset.
    // Lower tiers still shade the wet roads with the sky, lamps and moving sun.
    public sealed class HarborReflections : System.IDisposable
    {
        readonly ReflectionProbe probe;
        int request=-1;float nextTime;bool hasImage;
        Vector3 lastPosition;
        public HarborReflections(Transform root){
            Shader.SetGlobalFloat("_TBCHasCapture",0);
            if(!QualitySettings.realtimeReflectionProbes)return;
            var go=new GameObject("River district reflections");go.transform.SetParent(root,false);
            probe=go.AddComponent<ReflectionProbe>();probe.enabled=false;
            probe.mode=ReflectionProbeMode.Realtime;probe.refreshMode=ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode=ReflectionProbeTimeSlicingMode.IndividualFaces;
            probe.resolution=Application.isMobilePlatform?64:128;probe.hdr=false;probe.renderDynamicObjects=true;
            probe.nearClipPlane=.45f;probe.farClipPlane=108;probe.shadowDistance=0;
            probe.size=new Vector3(130,45,130);probe.cullingMask=~(1<<2);
        }
        public void Tick(Vector3 focus,bool quality){
            if(!probe)return;
            if(!quality){
                if(probe.enabled){probe.enabled=false;hasImage=false;request=-1;Shader.SetGlobalFloat("_TBCHasCapture",0);}
                return;
            }
            probe.enabled=true;
            if(request>=0){
                if(!probe.IsFinishedRendering(request))return;
                request=-1;
                if(probe.texture){
                    Shader.SetGlobalTexture("_TBCCapture",probe.texture);
                    Shader.SetGlobalFloat("_TBCHasCapture",1);hasImage=true;
                }
            }
            if(Time.time<nextTime)return;
            var position=focus+Vector3.up*2.25f;
            if(hasImage&&(position-lastPosition).sqrMagnitude<49&&Time.time<nextTime+4f)return;
            nextTime=Time.time+(Application.isMobilePlatform?3.8f:1.4f);lastPosition=position;
            probe.transform.position=position;request=probe.RenderProbe();
        }
        public void Dispose(){
            Shader.SetGlobalFloat("_TBCHasCapture",0);Shader.SetGlobalTexture("_TBCCapture",(Texture)null);
            if(probe)Object.Destroy(probe.gameObject);
        }
    }
}
