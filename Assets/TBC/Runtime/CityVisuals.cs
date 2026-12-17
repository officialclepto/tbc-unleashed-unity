using UnityEngine;
using UnityEngine.Rendering;

namespace TBC.Preview
{
    // Runtime-only visual presets: no project URP settings or user model assets are edited.
    public sealed class CityVisuals : System.IDisposable
    {
        readonly Light sun;readonly Camera camera;readonly bool edison;
        readonly Material previousSky,sky;
        int quality=1;bool night;
        public string Label=>quality==0?"Performance":quality==1?"Balanced":"Quality";
        public bool AllowAuxiliaryLights=>quality>0;
        public CityVisuals(Light sun,Camera camera,bool edison){
            this.sun=sun;this.camera=camera;this.edison=edison;previousSky=RenderSettings.skybox;
            var shader=Shader.Find("Skybox/Procedural");
            if(shader){sky=new Material(shader){name="Runtime TBC sky"};RenderSettings.skybox=sky;}
            quality=Mathf.Clamp(PlayerPrefs.GetInt("TBC.UnityPreview.Graphics",1),0,2);
            Apply();
        }
        public void Cycle(){quality=(quality+1)%3;PlayerPrefs.SetInt("TBC.UnityPreview.Graphics",quality);PlayerPrefs.Save();Apply();}
        public void SetNight(bool value){night=value;Apply();}
        void Apply(){
            Application.targetFrameRate=quality==0?30:60;
            var fog=night?new Color(.075f,.115f,.21f):new Color(.58f,.69f,.77f);
            RenderSettings.fogColor=fog;
            camera.backgroundColor=fog;
            if(sky){
                camera.clearFlags=CameraClearFlags.Skybox;
                if(sky.HasProperty("_SkyTint"))sky.SetColor("_SkyTint",night?new Color(.10f,.16f,.30f):new Color(.50f,.64f,.78f));
                if(sky.HasProperty("_GroundColor"))sky.SetColor("_GroundColor",night?new Color(.035f,.045f,.065f):new Color(.38f,.39f,.40f));
                if(sky.HasProperty("_AtmosphereThickness"))sky.SetFloat("_AtmosphereThickness",night?.3f:.95f);
                if(sky.HasProperty("_Exposure"))sky.SetFloat("_Exposure",night?.24f:1.05f);
                if(sky.HasProperty("_SunSize"))sky.SetFloat("_SunSize",night?.012f:.035f);
            }else camera.clearFlags=CameraClearFlags.SolidColor;
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=night?new Color(.20f,.26f,.43f):new Color(.53f,.63f,.73f);
            RenderSettings.ambientEquatorColor=night?new Color(.16f,.20f,.31f):new Color(.47f,.49f,.51f);
            RenderSettings.ambientGroundColor=night?new Color(.09f,.12f,.18f):new Color(.32f,.30f,.27f);
            sun.color=night?new Color(.42f,.57f,.90f):new Color(1,.91f,.79f);
            sun.intensity=night?.30f:1.65f;
            sun.transform.rotation=Quaternion.Euler(night?24:42,-42,0);
            sun.shadows=quality==0?LightShadows.None:LightShadows.Soft;
            sun.shadowStrength=quality==2?.88f:.72f;
            float distance=edison?(quality==0?170:quality==1?270:360):(quality==0?120:quality==1?210:310);
            camera.farClipPlane=distance+20;
            RenderSettings.fogStartDistance=distance*.48f;
            RenderSettings.fogEndDistance=distance;
        }
        public void Dispose(){
            if(sky){if(RenderSettings.skybox==sky)RenderSettings.skybox=previousSky;UnityEngine.Object.Destroy(sky);}
        }
    }
}
