using UnityEngine;
namespace TBC.Preview
{
    // Original fictional game props, arcade inventory and effects. Existing licensed models can replace either visual.
    public sealed class SurveyGear
    {
        readonly Transform model,flash;readonly Transform[] visuals;
        readonly PreviewAvatar avatar;readonly Transform player;readonly Camera camera;
        readonly int[] magazine={0,12,24};readonly int[] reserve={0,36,48};readonly int[] capacity={0,12,24};
        bool carbine;float nextShot,reloadAt,flashUntil,recoil;
        public int Selected{get;private set;}
        public bool Armed=>Selected!=0;
        public string Label=>Selected==0?"FISTS":Selected==1?"SIDEARM":"CARBINE";
        public string Ammo=>!Armed?"UNARMED":reloadAt>0?"RELOADING":magazine[Selected]+" / "+reserve[Selected];
        public SurveyGear(PreviewStage s,Transform player,PreviewAvatar avatar,Camera camera){
            this.player=player;this.avatar=avatar;this.camera=camera;
            model=s.Group("Equipped gear visual",Vector3.zero,player);visuals=new Transform[3];
            visuals[1]=Build(s,model,false);visuals[2]=Build(s,model,true);
            flash=s.Group("Brief arcade shot effect",Vector3.zero,model);
            s.Part("Flash",PrimitiveType.Sphere,Vector3.zero,new Vector3(.075f,.075f,.17f),new Color(1,.72f,.20f),false,flash);
            flash.gameObject.SetActive(false);carbine=PlayerPrefs.GetInt("TBC.Survey.Carbine",0)!=0;Show(false);
        }
        Transform Build(PreviewStage s,Transform root,bool longGun){
            var r=s.Group(longGun?"Fictional carbine":"Fictional sidearm",Vector3.zero,root);
            var prefab=Resources.Load<GameObject>(longGun?"Gear/Carbine":"Gear/Sidearm");
            if(prefab){var o=Object.Instantiate(prefab,r,false);foreach(var c in o.GetComponentsInChildren<Collider>(true))c.enabled=false;}
            else{
                Color dark=new Color(.07f,.085f,.095f),metal=new Color(.22f,.25f,.26f),poly=new Color(.13f,.15f,.16f);
                s.Box("Upper body",new Vector3(0,.065f,longGun?.19f:.055f),new Vector3(.046f,.060f,longGun?.43f:.18f),metal,false,r);
                s.Box("Lower body",new Vector3(0,.018f,longGun?.15f:.043f),new Vector3(.048f,.042f,longGun?.33f:.15f),dark,false,r);
                var grip=s.Box("Textured grip",new Vector3(0,-.06f,.005f),new Vector3(.047f,.115f,.053f),poly,false,r);grip.transform.localEulerAngles=new Vector3(-12,0,0);
                for(int j=0;j<5;j++)s.Box("Grip accent",new Vector3(0,-.027f-j*.017f,-.024f),new Vector3(.05f,.006f,.006f),metal,false,r);
                if(longGun){
                    s.Box("Fore-end",new Vector3(0,.035f,.36f),new Vector3(.06f,.07f,.24f),poly,false,r);
                    s.Box("Rear stock",new Vector3(0,.028f,-.145f),new Vector3(.054f,.085f,.27f),poly,false,r);
                    s.Box("Magazine",new Vector3(0,-.055f,.14f),new Vector3(.048f,.13f,.067f),poly,false,r);
                }
                var barrel=s.Part("Dark muzzle",PrimitiveType.Cylinder,new Vector3(0,.065f,longGun?.49f:.155f),new Vector3(.027f,.038f,.027f),dark,false,r);barrel.transform.localRotation=Quaternion.Euler(90,0,0);
                s.Box("Front sight",new Vector3(0,.11f,longGun?.35f:.12f),new Vector3(.015f,.023f,.022f),dark,false,r);
                s.Box("Rear sight",new Vector3(0,.11f,.00f),new Vector3(.032f,.021f,.024f),dark,false,r);
            }
            // Child colliders already disabled; set all visuals to excluded player layer.
            foreach(var t in r.GetComponentsInChildren<Transform>(true))t.gameObject.layer=2;
            r.gameObject.SetActive(false);return r;
        }
        public void Cycle(){Selected=(Selected+1)%(carbine?3:2);reloadAt=0;}
        public string Purchase(CityProgress progress){
            if(carbine){return Refill(progress);}
            if(!progress.Spend(220))return "Carbine unlock costs $220.";
            carbine=true;PlayerPrefs.SetInt("TBC.Survey.Carbine",1);PlayerPrefs.Save();Selected=2;return "Carbine unlocked.";
        }
        public string Refill(CityProgress progress){
            if(!progress.Spend(30))return "Ammo refill costs $30.";
            reserve[1]=72;reserve[2]=120;return "Supplies restocked.";
        }
        public void Reload(){if(Armed&&reserve[Selected]>0&&magazine[Selected]<capacity[Selected]&&reloadAt==0)reloadAt=Time.time+1.05f;}
        public void Tick(){if(reloadAt>0&&Time.time>=reloadAt){if(Armed){int n=Mathf.Min(capacity[Selected]-magazine[Selected],reserve[Selected]);magazine[Selected]+=n;reserve[Selected]-=n;}reloadAt=0;}}
        public bool Fire(out Ray ray){
            ray=new Ray(camera.transform.position,camera.transform.forward);
            if(!Armed||Time.time<nextShot||reloadAt>0)return false;
            if(magazine[Selected]==0){Reload();return false;}
            magazine[Selected]--;recoil=1;nextShot=Time.time+(Selected==1?.32f:.18f);flashUntil=Time.time+.055f;return true;
        }
        public void Show(bool active,bool first=false){
            model.gameObject.SetActive(active&&Armed);
            if(!active||!Armed)return;
            recoil=Mathf.MoveTowards(recoil,0,Time.deltaTime*7);
            float reload=reloadAt>Time.time?Mathf.Sin(Mathf.Clamp01((reloadAt-Time.time)/1.05f)*Mathf.PI):0;
            if(first){model.SetParent(camera.transform,false);model.localPosition=new Vector3(.24f,-.23f-reload*.18f,.48f-recoil*.045f);model.localRotation=Quaternion.Euler(-recoil*8+reload*22,0,reload*14);}
            else{model.SetParent(player,false);model.position=avatar.WeaponHandPosition;model.rotation=player.rotation*Quaternion.Euler(-recoil*8+reload*22,0,reload*14);}
            for(int i=1;i<visuals.Length;i++)visuals[i].gameObject.SetActive(Selected==i);
            flash.localPosition=new Vector3(0,.065f,Selected==1?.20f:.55f);
            flash.gameObject.SetActive(Time.time<flashUntil);
        }
    }
}
