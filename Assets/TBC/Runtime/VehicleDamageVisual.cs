using UnityEngine;

namespace TBC.Preview
{
    // Non-destructive visual damage overlays on the existing imported vehicle.
    public sealed class VehicleDamageVisual
    {
        readonly Transform[] scuffs=new Transform[4],smoke=new Transform[5];
        readonly Transform root; readonly Transform[] sideScuffs=new Transform[4];
        public VehicleDamageVisual(PreviewStage s,Transform car){
            root=car;
            Color scrape=new Color(.065f,.07f,.075f),haze=new Color(.28f,.30f,.32f);
            for(int i=0;i<4;i++){
                float sign=i<2?1:-1;
                scuffs[i]=s.Box("Impact scuff",new Vector3((i%2==0?-.54f:.54f),.13f,sign*2.09f),new Vector3(.47f,.13f,.04f),scrape,false,car).transform;
                scuffs[i].gameObject.SetActive(false);
            }
            for(int i=0;i<sideScuffs.Length;i++){
                float x=i<2?-.92f:.92f,z=i%2==0?-.75f:.75f;
                sideScuffs[i]=s.Box("Side collision scrape",new Vector3(x,.22f,z),new Vector3(.045f,.12f,.7f),scrape,false,car).transform;
                sideScuffs[i].gameObject.SetActive(false);
            }
            for(int i=0;i<smoke.Length;i++){
                smoke[i]=s.Part("Engine damage smoke",PrimitiveType.Sphere,new Vector3(0,.65f,1),Vector3.one*.28f,haze,false,car).transform;
                smoke[i].GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                smoke[i].gameObject.SetActive(false);
            }
        }
        public void Tick(float health,float time,VehicleCondition condition=null){
            for(int i=0;i<scuffs.Length;i++){
                float zone=condition==null?100-health:condition.Zones[i<2?0:1];
                scuffs[i].gameObject.SetActive(zone>(i%2==0?6:28));
            }
            for(int i=0;i<sideScuffs.Length;i++){
                float zone=condition==null?0:condition.Zones[i<2?2:3];
                sideScuffs[i].gameObject.SetActive(zone>(i%2==0?6:28));
            }
            for(int i=0;i<smoke.Length;i++){
                bool active=health<45&&(i<3||health<20);var p=smoke[i];p.gameObject.SetActive(active);
                if(!active)continue;
                float t=Mathf.Repeat(time*.7f+i*.2f,1);
                p.localPosition=new Vector3(Mathf.Sin(t*5+i)*.18f,.7f+t*1.75f,1.15f-t*.7f);
                p.localScale=Vector3.one*(.14f+t*.42f);
            }
        }
    }
}
