using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TBC.Preview
{
    // Runtime-only visual presets: no project URP settings or user model assets are edited.
    public sealed class CityVisuals : System.IDisposable
    {
        readonly Light sun;readonly Camera camera;readonly bool edison;readonly bool survey;
        readonly Material previousSky,sky;
        readonly VolumeProfile postProfile;readonly Volume volume;readonly ColorAdjustments grading;readonly Bloom bloom;readonly Vignette vignette;readonly UniversalAdditionalCameraData cameraData;
        int quality=1,weather;bool night;
        public string Label=>quality==0?"Performance":quality==1?"Balanced":"Quality";
        public bool AllowAuxiliaryLights=>quality>0;
        public CityVisuals(Light sun,Camera camera,bool edison,bool survey=false){
            this.sun=sun;this.camera=camera;this.edison=edison;this.survey=survey;previousSky=RenderSettings.skybox;
            var shader=Shader.Find("Skybox/Procedural");
            if(shader){sky=new Material(shader){name="Runtime TBC sky"};RenderSettings.skybox=sky;}
            cameraData=camera.GetUniversalAdditionalCameraData();
            volume=camera.gameObject.AddComponent<Volume>();volume.isGlobal=true;volume.priority=20;
            postProfile=ScriptableObject.CreateInstance<VolumeProfile>();volume.sharedProfile=postProfile;
            grading=postProfile.Add<ColorAdjustments>(true);bloom=postProfile.Add<Bloom>(true);vignette=postProfile.Add<Vignette>(true);
            quality=Mathf.Clamp(PlayerPrefs.GetInt("TBC.UnityPreview.Graphics",Application.isMobilePlatform?0:1),0,2);
            Apply();
        }
        public void Cycle(){quality=(quality+1)%3;PlayerPrefs.SetInt("TBC.UnityPreview.Graphics",quality);PlayerPrefs.Save();Apply();}
        public void SetNight(bool value){night=value;Apply();}
        public void SetWeather(int value){weather=value;Apply();}
        void Apply(){
            Application.targetFrameRate=quality==0?30:60;
            cameraData.renderPostProcessing=quality>0;
            cameraData.antialiasing=quality==0?AntialiasingMode.None:AntialiasingMode.FastApproximateAntialiasing;
            volume.enabled=quality>0;grading.postExposure.Override(night?.08f:-.14f);grading.contrast.Override(survey?14f:9f);grading.saturation.Override(survey?-3f:-6f);
            bloom.active=quality==2;bloom.threshold.Override(1.2f);bloom.intensity.Override(night?.32f:.13f);
            vignette.intensity.Override(.12f);vignette.smoothness.Override(.42f);
            var fog=night?new Color(.075f,.115f,.21f):new Color(.58f,.69f,.77f);
            if(weather!=0)fog=Color.Lerp(fog,night?new Color(.12f,.17f,.24f):new Color(.49f,.56f,.60f),.65f);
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
            sun.intensity=(night?.30f:1.65f)*(weather==0?1f:.56f);
            sun.transform.rotation=Quaternion.Euler(night?24:survey?34:42,-42,0);
            sun.shadows=quality==0?LightShadows.None:LightShadows.Soft;
            sun.shadowStrength=quality==2?.88f:.72f;
            float distance=survey?(quality==0?190:quality==1?340:460):edison?(quality==0?170:quality==1?270:360):(quality==0?120:quality==1?210:310);
            if(weather!=0)distance*=weather==1?.72f:.57f;
            camera.farClipPlane=distance+20;
            RenderSettings.fogStartDistance=distance*.48f;
            RenderSettings.fogEndDistance=distance;
        }
        public void Dispose(){
            if(volume)volume.sharedProfile=null;
            if(postProfile){foreach(var component in postProfile.components)if(component)UnityEngine.Object.Destroy(component);UnityEngine.Object.Destroy(postProfile);}
            if(sky){if(RenderSettings.skybox==sky)RenderSettings.skybox=previousSky;UnityEngine.Object.Destroy(sky);}
        }
    }
}
