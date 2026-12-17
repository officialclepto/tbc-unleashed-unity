using UnityEngine;
namespace TBC.Preview
{
    public sealed class SurveyGear : System.IDisposable
    {
        readonly Transform model,flash;readonly Transform[] visuals=new Transform[4];
        readonly PreviewAvatar avatar;readonly Transform player;readonly Camera camera;
        PortArsenal state;readonly PortArsenal freeRoam;
        readonly ShotTrail effects;
        readonly RaycastHit[] intersections=new RaycastHit[32];
        readonly System.Random rng=new System.Random(720);
        readonly Material shell,steel,accent,grip;
        float flashUntil,recoil,draw,walk,travel,aim;
        public int Selected=>state.Slot;
        public int Available=>state.Count;
        public bool Armed=>Selected!=0;
        public bool Reloading=>state.Reloading;
        public float ReloadPhase=>state.ReloadProgress;
        public float Aim=>aim;
        public float Kick=>recoil;
        public float Spread=>(state.Current.Spread+state.Bloom*1.42f+travel*.70f)*Mathf.Lerp(1,.21f,aim);
        public int Damage=>state.Current.Damage;
        public string Label=>state.Current.Name;
        public string Mode=>state.Current.Mode;
        public string Ammo=>!Armed?"":state.Loaded+"  /  "+state.Reserve;
        public bool Empty=>state.Loaded==0&&state.Reserve==0;
        public bool Select(int slot){
            if(!state.Select(slot))return false;
            draw=1;aim=0;recoil=0;flashUntil=0;return true;
        }
        public void Practice(bool active){
            Holster();state=active?new PortArsenal(true):freeRoam;
            if(active)state.Restock();
        }
        public void Cycle()=>Select((Selected+1)%state.Count);
        public void Holster(){state.Cancel();aim=recoil=0;flashUntil=0;}
        public SurveyGear(PreviewStage s,Transform player,PreviewAvatar avatar,Camera camera){
            this.player=player;this.avatar=avatar;this.camera=camera;
            freeRoam=state=new PortArsenal(PlayerPrefs.GetInt("TBC.Survey.Carbine",0)!=0);
            model=s.Group("Hand socket",Vector3.zero,player);effects=new ShotTrail(s);
            shell=Finish(s,new Color(.115f,.145f,.18f),.72f,.52f);
            steel=Finish(s,new Color(.36f,.39f,.40f),.82f,.65f);
            grip=Finish(s,new Color(.048f,.06f,.066f),.07f,.23f);
            accent=Finish(s,new Color(.93f,.36f,.078f),.26f,.47f);
            for(int i=1;i<4;i++)visuals[i]=Build(s,i);
            flash=s.Group("Light burst",Vector3.zero,model);
            var shape=s.Part("Short flash",PrimitiveType.Sphere,Vector3.zero,new Vector3(.084f,.075f,.22f),Color.white,false,flash);
            shape.GetComponent<Renderer>().sharedMaterial=effects.Glow;
            flash.gameObject.SetActive(false);Show(false);
        }
        static Material Finish(PreviewStage s,Color tint,float metallic,float smoothness){
            var m=new Material(s.Paint(tint));
            if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",metallic);
            if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",smoothness);return m;
        }
        Transform Build(PreviewStage s,int id){
            var root=s.Group(PortArsenal.Catalog[id].Name,Vector3.zero,model);
            var prefab=Resources.Load<GameObject>(id==1?"Gear/Sidearm":id==2?"Gear/Relay":"Gear/Carbine");
            if(prefab){
                var obj=Object.Instantiate(prefab,root,false);
                foreach(var c in obj.GetComponentsInChildren<Collider>(true))c.enabled=false;
            }else{
                // Fictional game silhouettes. Shared finishes, inset panels and luminous sight accents.
                void Part(string name,Vector3 p,Vector3 size,Material m,float angle=0){
                    var piece=s.Box(name,p,size,Color.gray,false,root);piece.GetComponent<Renderer>().sharedMaterial=m;
                    piece.transform.localRotation=Quaternion.Euler(angle,0,0);
                }
                float length=id==1?.225f:id==2?.355f:.52f;
                Part("Frame",new Vector3(0,.042f,length*.5f-.035f),new Vector3(.055f,.074f,length),shell);
                Part("Graphite inset",new Vector3(0,.082f,length*.5f-.034f),new Vector3(.042f,.016f,length*.97f),steel);
                Part("Grip",new Vector3(0,-.053f,.005f),new Vector3(.048f,.12f,.062f),grip,-11);
                for(int i=0;i<5;i++)Part("Grip rib",new Vector3(0,-.027f-i*.016f,-.023f+i*.003f),new Vector3(.052f,.005f,.006f),shell,-11);
                for(int i=0;i<6;i++)Part("Rear chevron",new Vector3(0,.039f,-.024f+i*.008f),new Vector3(.058f,.033f,.003f),grip,-15);
                Part("Orange trim",new Vector3(0,.058f,length*.57f),new Vector3(.058f,.01f,length*.32f),accent);
                Part("Sight",new Vector3(0,.097f,length-.062f),new Vector3(.009f,.019f,.013f),effects.Glow);
                for(int side=-1;side<=1;side+=2)Part("Sight hood",new Vector3(side*.015f,.097f,-.025f),new Vector3(.012f,.02f,.021f),grip);
                if(id>=2){
                    Part("Fore grip",new Vector3(0,.012f,length*.7f),new Vector3(.068f,.061f,length*.44f),grip);
                    Part("Rear pad",new Vector3(0,.018f,-.123f),new Vector3(.066f,.076f,.2f),id==2?accent:shell,6);
                    Part("Power cell",new Vector3(0,-.049f,.123f),new Vector3(.047f,.14f,.065f),steel,id==2?20:-5);
                    Part("Sight housing",new Vector3(0,.111f,.06f),new Vector3(.072f,.047f,.078f),shell);
                    Part("Lens",new Vector3(0,.111f,.019f),new Vector3(.038f,.025f,.007f),effects.Glow);
                    for(int j=0;j<7;j++)Part("Vented casing",new Vector3(0,.06f,length*.48f+j*.018f),new Vector3(.06f,.033f,.01f),grip);
                }
            }
            foreach(var t in root.GetComponentsInChildren<Transform>(true))t.gameObject.layer=2;
            root.gameObject.SetActive(false);return root;
        }
        public string Purchase(CityProgress progress){
            if(state.Carbine)return Refill(progress);
            if(!progress.Spend(220))return "Breakwater costs $220.";
            state.Unlock();PlayerPrefs.SetInt("TBC.Survey.Carbine",1);PlayerPrefs.Save();return "Breakwater unlocked.";
        }
        public string Refill(CityProgress progress){
            if(!progress.Spend(30))return "A refill costs $30.";
            state.Restock();return "Supplies restocked.";
        }
        public bool Reload()=>state.Reload();
        public void Tick(float dt,bool focus,float movement){
            effects.Tick();state.Advance(dt);
            travel=Mathf.Clamp01(movement);walk+=dt*(3+travel*9);
            draw=Mathf.MoveTowards(draw,0,dt*5);recoil=Mathf.MoveTowards(recoil,0,dt*7.7f);
            aim=Mathf.MoveTowards(aim,Armed&&focus&&!Reloading?1:0,dt*6);
        }
        // Exclude only the firing actor and its equipped model, so the player's parked coupe also stops shots.
        bool Trace(Vector3 from,Vector3 to,out RaycastHit hit){
            Vector3 delta=to-from;float length=delta.magnitude;hit=default;
            if(length<.001f)return false;
            float nearest=float.MaxValue;
            int count=Physics.RaycastNonAlloc(from,delta/length,intersections,length,~0,QueryTriggerInteraction.Ignore);
            for(int j=0;j<count;j++){
                var candidate=intersections[j];var t=candidate.collider.transform;
                if(candidate.distance>=nearest||t==player||t.IsChildOf(player)||t.IsChildOf(model))continue;
                nearest=candidate.distance;hit=candidate;
            }
            return nearest<float.MaxValue;
        }
        public bool Fire(bool press,bool hold,out RaycastHit contact){
            contact=default;
            if(!state.TryShot(press,hold))return false;
            var view=camera.transform;
            float theta=(float)rng.NextDouble()*Mathf.PI*2;
            float radius=Mathf.Sqrt((float)rng.NextDouble())*Mathf.Tan(Spread*Mathf.Deg2Rad);
            var dir=(view.forward+radius*(Mathf.Cos(theta)*view.right+Mathf.Sin(theta)*view.up)).normalized;
            var goal=view.position+dir*72;
            if(Trace(view.position,goal,out var center))goal=center.point;
            var chest=player.position+Vector3.up*1.32f;
            Vector3 muzzle=flash.position;
            if(Trace(chest,muzzle,out var obstruction)){contact=obstruction;muzzle=chest;}
            else if(Trace(muzzle,goal+(goal-muzzle).normalized*.045f,out var actual))contact=actual;
            Vector3 end=contact.collider?contact.point:goal;
            effects.Draw(muzzle,end,contact.collider!=null);
            recoil=1;flashUntil=Time.time+.048f;
            flash.gameObject.SetActive(true);return true;
        }
        public void Show(bool active,bool first=false){
            model.gameObject.SetActive(active&&Armed);
            if(!active||!Armed)return;
            float reload=Mathf.Sin(ReloadPhase*Mathf.PI);
            var socket=first?camera.transform:player;
            if(model.parent!=socket)model.SetParent(socket,false);
            if(first){
                float sway=(1-aim)*(.0035f+.014f*travel);
                model.localPosition=new Vector3(Mathf.Lerp(.22f,0,aim)+Mathf.Sin(walk)*sway,
                    Mathf.Lerp(-.207f,Selected==1?-.105f:-.112f,aim)-reload*.19f-draw*.20f+Mathf.Cos(walk*2)*sway,
                    Mathf.Lerp(.46f,.375f,aim)-recoil*.046f);
                model.localRotation=Quaternion.Euler(-recoil*7+reload*25+draw*25,-4*(1-aim),reload*23);
            }else{
                model.position=avatar.WeaponHandPosition;
                model.rotation=camera.transform.rotation*Quaternion.Euler(-recoil*7+reload*22+draw*18,0,reload*14);
            }
            for(int i=1;i<visuals.Length;i++)if(visuals[i].gameObject.activeSelf!=(Selected==i))visuals[i].gameObject.SetActive(Selected==i);
            flash.localPosition=new Vector3(0,.055f,Selected==1?.207f:Selected==2?.346f:.51f);
            flash.gameObject.SetActive(Time.time<flashUntil);
        }
        public void Dispose(){
            effects.Dispose();Object.Destroy(shell);Object.Destroy(steel);Object.Destroy(grip);Object.Destroy(accent);
        }
    }
}
