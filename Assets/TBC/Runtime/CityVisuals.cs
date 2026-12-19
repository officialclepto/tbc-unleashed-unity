using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TBC.Preview
{
    // Runtime-only visual presets: no project URP settings or user model assets are edited.
    public sealed class CityVisuals : System.IDisposable
    {
        readonly Light sun;readonly Camera camera;readonly bool edison;readonly bool survey;
        readonly Material previousSky,sky;readonly Texture3D cloudVolume;readonly UniversalRenderPipelineAsset pipeline;readonly float previousScale;
        readonly float previousShadowDistance;readonly int previousCascades,previousMsaa;readonly bool previousHdr;readonly float previousQualityShadow;
        readonly VolumeProfile postProfile;readonly Volume volume;readonly ColorAdjustments grading;readonly Bloom bloom;readonly Vignette vignette;readonly UniversalAdditionalCameraData cameraData;
        readonly WhiteBalance whiteBalance047;readonly ShadowsMidtonesHighlights tone047;
        int quality=1,weather;bool night;float hour=8.2f,cloud=.08f,wet,snow,nextEnvironment;
        public Color SkyColor{get;private set;}=new Color(.28f,.48f,.71f);
        public Color HorizonColor{get;private set;}=new Color(.70f,.77f,.82f);
        public float SunStrength{get;private set;}=1;
        public string Label=>quality==0?"Performance":quality==1?"Balanced":"Quality";
        public bool UseReflections=>quality==2;
        public bool AllowAuxiliaryLights=>quality>0;
        public CityVisuals(Light sun,Camera camera,bool edison,bool survey=false){
            this.sun=sun;this.camera=camera;this.edison=edison;this.survey=survey;previousSky=RenderSettings.skybox;pipeline=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;previousScale=pipeline?pipeline.renderScale:1;
            previousShadowDistance=pipeline?pipeline.shadowDistance:50;previousCascades=pipeline?pipeline.shadowCascadeCount:1;previousMsaa=pipeline?pipeline.msaaSampleCount:1;previousHdr=pipeline&&pipeline.supportsHDR;previousQualityShadow=QualitySettings.shadowDistance;
            var shader=survey?Resources.Load<Shader>("SurveySky"):null;if(!shader||!shader.isSupported)shader=Shader.Find("Skybox/Procedural");
            if(shader){sky=new Material(shader){name="Runtime TBC sky"};RenderSettings.skybox=sky;}
            if(survey&&sky&&sky.HasProperty("_CloudDensity")){
                cloudVolume=CloudVolume036.Create();if(cloudVolume)sky.SetTexture("_CloudDensity",cloudVolume);
                var clear=Resources.Load<Texture2D>("Atmosphere036/Textures/ClearSky");
                var overcast=Resources.Load<Texture2D>("Atmosphere036/Textures/OvercastSky");
                if(clear&&overcast){sky.SetTexture("_ClearSky",clear);sky.SetTexture("_OvercastSky",overcast);sky.SetFloat("_PhotoReady",1);}
            }
            cameraData=camera.GetUniversalAdditionalCameraData();
            volume=camera.gameObject.AddComponent<Volume>();volume.isGlobal=true;volume.priority=20;
            postProfile=ScriptableObject.CreateInstance<VolumeProfile>();volume.sharedProfile=postProfile;
            if(survey)postProfile.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES);
            grading=postProfile.Add<ColorAdjustments>(true);bloom=postProfile.Add<Bloom>(true);vignette=postProfile.Add<Vignette>(true);
            // Build 047 grade components exist only in the survey city and stay inactive unless 047 is on.
            if(survey){whiteBalance047=postProfile.Add<WhiteBalance>(false);whiteBalance047.active=false;tone047=postProfile.Add<ShadowsMidtonesHighlights>(false);tone047.active=false;}
            quality=Mathf.Clamp(PlayerPrefs.GetInt("TBC.UnityPreview.Graphics",1),0,2);
            Apply();
        }
        public void Cycle(){quality=(quality+1)%3;PlayerPrefs.SetInt("TBC.UnityPreview.Graphics",quality);PlayerPrefs.Save();Apply();}
        public void SetNight(bool value){night=value;Apply();}
        public void SetWeather(int value){weather=value;Apply();}
        void Apply(){
            Application.targetFrameRate=quality==0?30:60;
            if(survey&&pipeline){
                pipeline.renderScale=quality==0?.75f:quality==1?.90f:1f;
                pipeline.shadowDistance=quality==0?0:quality==1?58:115;
                pipeline.shadowCascadeCount=quality==2?4:quality==1?2:1;
                pipeline.msaaSampleCount=quality==0?1:2;
                pipeline.supportsHDR=quality>0;
            }
            if(sky&&sky.HasProperty("_CloudSteps"))sky.SetFloat("_CloudSteps",cloudVolume?(quality==2?18:quality==1?10:0):0);
            camera.allowHDR=quality>0;camera.allowMSAA=quality>0;
            if(survey){QualitySettings.shadowDistance=quality==0?0:quality==1?58:115;}
            cameraData.renderPostProcessing=quality>0;
            cameraData.antialiasing=quality==0?AntialiasingMode.None:AntialiasingMode.FastApproximateAntialiasing;
            volume.enabled=quality>0;grading.postExposure.Override(night?.08f:-.14f);grading.contrast.Override(survey?14f:9f);grading.saturation.Override(survey?-3f:-6f);
            bloom.active=quality>0;bloom.threshold.Override(1.08f);bloom.intensity.Override(night?.37f:.17f);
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
            float distance=survey?(quality==0?240:quality==1?540:760):edison?(quality==0?170:quality==1?270:360):(quality==0?120:quality==1?210:310);
            if(weather!=0)distance*=weather==1?.72f:.57f;
            camera.farClipPlane=distance+20;
            RenderSettings.fogStartDistance=distance*.48f;
            RenderSettings.fogEndDistance=distance;
            if(survey)SetAtmosphere(hour,cloud,wet,snow);
        }
        public void SetAtmosphere(float time,float cover,float wetness,float snowCover){
            if(!survey)return;
            hour=Mathf.Repeat(time,24);cloud=Mathf.Clamp01(cover);wet=wetness;snow=snowCover;
            // World +X = east and +Z = north. Compressed daylight arc with morning/evening colors.
            float theta=(hour-6f)*Mathf.PI/12f;
            float elevation=Mathf.Sin(theta)*.87f;
            var solar=new Vector3(Mathf.Cos(theta),elevation,-.25f*Mathf.Max(0,Mathf.Sin(theta))).normalized;
            float day=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.16f,.38f,elevation));
            Shader.SetGlobalFloat("_TBCNight",1-day);
            Shader.SetGlobalFloat("_TBCHigh",quality>0?1:0);
            float twilight=Mathf.Clamp01(1-Mathf.Abs(elevation)/.35f)*Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.24f,.025f,elevation));
            night=elevation<.02f;
            SkyColor=Color.Lerp(new Color(.035f,.058f,.13f),new Color(.21f,.47f,.76f),day);
            SkyColor=Color.Lerp(SkyColor,new Color(.19f,.25f,.40f),twilight*.50f);
            HorizonColor=Color.Lerp(new Color(.065f,.10f,.19f),new Color(.67f,.76f,.85f),day);
            HorizonColor=Color.Lerp(HorizonColor,new Color(1f,.48f,.19f),twilight*.82f);
            SkyColor=Color.Lerp(SkyColor,new Color(.32f,.40f,.52f)*Mathf.Lerp(.35f,1f,day),cloud*.72f);
            HorizonColor=Color.Lerp(HorizonColor,new Color(.53f,.59f,.65f)*Mathf.Lerp(.32f,1f,day),cloud*.65f);
            Color warm=Color.Lerp(new Color(1,.94f,.81f),new Color(1,.50f,.17f),twilight);
            Color illumination=Color.Lerp(new Color(.42f,.54f,.86f),warm,day);
            sun.color=illumination;
            sun.intensity=Mathf.Lerp(.16f,1.9f,day)*Mathf.Lerp(1f,.34f,cloud);
            // At night use a soft overhead fill, but don't draw a false daytime sun disc.
            sun.transform.rotation=Quaternion.LookRotation(-(elevation>.01f?solar:new Vector3(-.35f,.52f,.28f).normalized));
            SunStrength=Mathf.Clamp01(day*(1-cloud*.84f));
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=Color.Lerp(new Color(.12f,.17f,.29f),Color.Lerp(new Color(.53f,.64f,.75f),warm,.21f),day);
            RenderSettings.ambientEquatorColor=Color.Lerp(new Color(.09f,.12f,.19f),Color.Lerp(new Color(.46f,.51f,.56f),warm,.19f),day);
            RenderSettings.ambientGroundColor=Color.Lerp(new Color(.055f,.07f,.11f),new Color(.36f,.34f,.30f),day);
            RenderSettings.fogColor=Color.Lerp(HorizonColor,new Color(.41f,.46f,.53f)*Mathf.Lerp(.4f,1f,day),cloud*.32f);
            camera.backgroundColor=RenderSettings.fogColor;
            float far=(quality==0?240:quality==1?540:760)*Mathf.Lerp(1,.59f,Mathf.Max(wet,snow));
            camera.farClipPlane=far+20;RenderSettings.fogStartDistance=far*Mathf.Lerp(.50f,.23f,Mathf.Max(wet,snow));
            RenderSettings.fogEndDistance=far;
            sun.shadows=quality==0?LightShadows.None:LightShadows.Soft;sun.shadowStrength=Mathf.Lerp(.83f,.30f,cloud);
            if(sky){
                if(sky.HasProperty("_SunDir")){
                    sky.SetVector("_SunDir",new Vector4(solar.x,solar.y,solar.z,0));sky.SetColor("_SkyColor",SkyColor);
                    sky.SetColor("_HorizonColor",HorizonColor);sky.SetColor("_SunColor",warm);sky.SetFloat("_Cloud",cloud);sky.SetFloat("_Day",day);
                }else{
                    if(sky.HasProperty("_SkyTint"))sky.SetColor("_SkyTint",SkyColor);
                    if(sky.HasProperty("_Exposure"))sky.SetFloat("_Exposure",Mathf.Lerp(.23f,1.05f,day));
                }
            }
            grading.postExposure.Override(Mathf.Lerp(.55f,.12f,day));grading.contrast.Override(12);grading.saturation.Override(7-cloud*11);
            bloom.intensity.Override(Mathf.Lerp(.42f,.18f,day));
            ApplyLook047(day,twilight);
            // Throttle actual environment refresh to quality desktop only, not every frame or phone GPU.
            if(quality==2&&!Application.isMobilePlatform&&Time.unscaledTime>=nextEnvironment){
                nextEnvironment=Time.unscaledTime+18f;DynamicGI.UpdateEnvironment();
            }
        }
        void ApplyLook047(float day,float twilight){
            var s=CityLook047.Settings;CityLook047.HighQuality=quality==2;
            CityLook047.LampLevel=s?LookMath047.LampLevel(hour,s.lampOnHour,s.lampFullHour,s.lampOffStartHour,s.lampOffHour):LookMath047.LampLevel(hour,17.35f,18.35f,5.6f,6.5f);
            bool look=s&&CityLook047.On&&s.grading;
            if(whiteBalance047)whiteBalance047.active=look;if(tone047)tone047.active=look;
            if(!look||!whiteBalance047||!tone047)return;
            var g=LookMath047.Grade(day,twilight,cloud,wet,snow,s.gradeStrength,s.nightExposure);
            grading.postExposure.Override(g.exposure);grading.contrast.Override(g.contrast);grading.saturation.Override(g.saturation);
            bloom.intensity.Override(g.bloom);
            whiteBalance047.temperature.Override(g.temperature);whiteBalance047.tint.Override(g.tint);
            tone047.shadows.Override(new Vector4(g.shadowR,g.shadowG,g.shadowB,0));tone047.highlights.Override(new Vector4(g.highlightR,g.highlightG,g.highlightB,0));
        }
        public void Dispose(){
            if(survey&&pipeline){
                pipeline.renderScale=previousScale;pipeline.shadowDistance=previousShadowDistance;
                pipeline.shadowCascadeCount=previousCascades;pipeline.msaaSampleCount=previousMsaa;pipeline.supportsHDR=previousHdr;
            }
            if(survey)QualitySettings.shadowDistance=previousQualityShadow;
            if(volume)volume.sharedProfile=null;
            if(postProfile){foreach(var component in postProfile.components)if(component)UnityEngine.Object.Destroy(component);UnityEngine.Object.Destroy(postProfile);}
            if(cloudVolume)UnityEngine.Object.Destroy(cloudVolume);
            if(sky){if(RenderSettings.skybox==sky)RenderSettings.skybox=previousSky;UnityEngine.Object.Destroy(sky);}
        }
    }
}
