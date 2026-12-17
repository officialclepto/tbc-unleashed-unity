using UnityEngine;
namespace TBC.Preview
{
    public sealed partial class SurveyGear : System.IDisposable
    {
        readonly Transform model,flash;readonly Transform[] visuals=new Transform[PortArsenal.Catalog.Length];
        readonly PreviewAvatar avatar;readonly Transform player;readonly Camera camera;
        PortArsenal state;readonly PortArsenal freeRoam;
        readonly ShotTrail effects;
        readonly RaycastHit[] intersections=new RaycastHit[32];
        readonly System.Random rng=new System.Random(720);
        readonly Material shell,steel,accent,grip;
        float flashUntil,recoil,draw,walk,travel,aim,recoilVelocity;
        bool crouch,slide;
        float sprintRelease;
        public bool Assist=>PlayerPrefs.GetInt("TBC.Combat.Assist",Application.isMobilePlatform?1:0)==1;
        public int FireStyle=>Mathf.Clamp(PlayerPrefs.GetInt("TBC.Combat.FireStyle",0),0,2);
        public string FireStyleName=>FireStyle==0?"MANUAL":FireStyle==1?"HIP → ADS":"AUTO ON TARGET";
        public void ToggleAssist(){PlayerPrefs.SetInt("TBC.Combat.Assist",Assist?0:1);PlayerPrefs.Save();}
        public void CycleFireStyle(){PlayerPrefs.SetInt("TBC.Combat.FireStyle",(FireStyle+1)%3);PlayerPrefs.Save();}
        public bool HeadHit{get;private set;}
        public int DamageFor(RaycastHit hit){int damage=hit.collider?state.DamageAt(Vector3.Distance(player.position,hit.point),HeadHit):state.Current.Damage;return HeadHit?Mathf.Max(92,damage):damage;}
        public float MoveScalar=>Mathf.Lerp(1,.56f,aim)*(crouch?.65f:1);
        public void Stance(bool crouched,bool sliding){crouch=crouched;slide=sliding;}
        public bool AimOnTarget(Transform target){
            if(!target||!Trace(camera.transform.position,camera.transform.position+camera.transform.forward*state.Current.Range,out var h))return false;
            return h.transform==target||h.transform.IsChildOf(target);
        }
        public bool TargetInView(Transform candidate){
            if(!candidate)return false;
            var delta=candidate.position+Vector3.up*1.28f-camera.transform.position;
            if(delta.sqrMagnitude>state.Current.Range*state.Current.Range||Vector3.Dot(delta.normalized,camera.transform.forward)<.9915f)return false;
            return Trace(camera.transform.position,candidate.position+Vector3.up*1.28f,out var h)&&(h.transform==candidate||h.transform.IsChildOf(candidate));
        }
        public int Selected=>state.Slot;
        public int Available=>state.Count;
        public bool Armed=>Selected!=0;
        public bool Reloading=>state.Reloading;
        public float ReloadPhase=>state.ReloadProgress;
        public float Aim=>aim;
        public float Kick=>recoil;
        public float Spread=>(state.Current.Spread+state.Bloom*1.55f+travel*state.Current.MovePenalty+(slide?1.8f:0)+sprintOut*.85f)*(crouch?.78f:1)*Mathf.Lerp(1,.16f,aim);
        public float FieldOfView=>Mathf.Lerp(64,state.FocusFov,Mathf.SmoothStep(0,1,aim));
        public bool Scoped=>Selected==6&&aim>.95f&&!Reloading;
        public float Lift=>lift;
        public float SideKick=>sideKick;
        public bool TriggerReady=>!sprinting&&sprintRelease<=.001f;
        public int Damage=>state.Current.Damage;
        public string Label=>state.Current.Name;
        public string Mode=>state.Current.Mode;
        public string Ammo=>!Armed?"":state.Loaded+"  /  "+state.Reserve;
        public bool Empty=>state.Loaded==0&&state.Reserve==0;
        public bool Select(int slot){
            if(!state.Select(slot))return false;
            draw=1;aim=0;recoil=recoilVelocity=lift=sideKick=0;flashUntil=0;return true;
        }
        public void Practice(bool active){
            Holster();state=active?new PortArsenal(true):freeRoam;
            if(active)state.Restock();
        }
        public void Cycle()=>Select((Selected+1)%state.Count);
        public void Holster(){state.Cancel();sprintRelease=0;crouch=slide=false;aim=recoil=recoilVelocity=lift=sideKick=sprintOut=0;sprinting=false;flashUntil=0;ClearRocket();ClearCases();}
        public SurveyGear(PreviewStage s,Transform player,PreviewAvatar avatar,Camera camera){
            this.player=player;this.avatar=avatar;this.camera=camera;
            CombatTuning.Load();
            freeRoam=state=new PortArsenal(PlayerPrefs.GetInt("TBC.Survey.Carbine",0)!=0);
            model=s.Group("Hand socket",Vector3.zero,player);effects=new ShotTrail(s);
            shell=Finish(s,new Color(.115f,.145f,.18f),.72f,.52f);
            steel=Finish(s,new Color(.36f,.39f,.40f),.82f,.65f);
            grip=Finish(s,new Color(.048f,.06f,.066f),.07f,.23f);
            accent=Finish(s,new Color(.93f,.36f,.078f),.26f,.47f);
            for(int i=1;i<visuals.Length;i++)visuals[i]=Build(s,i);
            BuildViewHands(s);BuildRocket(s);BuildCases(s);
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
            if(InstallLocalModel(s,root,id)||InstallModel(s,root,id))return root;
            var prefab=Resources.Load<GameObject>(id==1?"Gear/Sidearm":id==2?"Gear/Relay":id==4?"Gear/Launcher":"Gear/Carbine");
            if(prefab){
                var obj=Object.Instantiate(prefab,root,false);
                foreach(var c in obj.GetComponentsInChildren<Collider>(true))c.enabled=false;
            }else{
                // Fictional game silhouettes. Shared finishes, inset panels and luminous sight accents.
                void Part(string name,Vector3 p,Vector3 size,Material m,float angle=0){
                    var piece=s.Box(name,p,size,Color.gray,false,root);piece.GetComponent<Renderer>().sharedMaterial=m;
                    piece.transform.localRotation=Quaternion.Euler(angle,0,0);
                }
                if(id==4){
                    var tube=s.Part("Atlas shell",PrimitiveType.Cylinder,new Vector3(0,.10f,-.1f),new Vector3(.14f,.48f,.14f),Color.gray,false,root);
                    tube.transform.localRotation=Quaternion.Euler(90,0,0);tube.GetComponent<Renderer>().sharedMaterial=shell;
                    Part("Sling",new Vector3(0,.03f,-.23f),new Vector3(.12f,.10f,.29f),grip);
                    Part("Band",new Vector3(0,.1f,.20f),new Vector3(.14f,.14f,.05f),accent);
                }
                float length=id==1?.225f:id==2?.355f:id==4?.37f:.52f;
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
            if(!progress.Spend(220))return "Full Volt armory access costs $220.";
            state.Unlock();PlayerPrefs.SetInt("TBC.Survey.Carbine",1);PlayerPrefs.Save();return "Volt armory unlocked: rifle, heavy, scatter, marksman and compact.";
        }
        public string Refill(CityProgress progress){
            if(!progress.Spend(30))return "A refill costs $30.";
            state.Restock();return "Supplies restocked.";
        }
        public bool CopyEventRifle(Transform rig){
            var local=Resources.Load<GameObject>("Combat035/Prefabs/Slot3");
            if(local&&local.transform.Find("Calibrated036")){var item=Object.Instantiate(local,rig,false);foreach(var c in item.GetComponentsInChildren<Collider>(true))c.enabled=false;return true;}
            if(!finishes[3])return false;
            var source=visuals[3].GetComponent<MeshFilter>();if(!source||!source.sharedMesh)return false;
            rig.gameObject.AddComponent<MeshFilter>().sharedMesh=source.sharedMesh;
            rig.gameObject.AddComponent<MeshRenderer>().sharedMaterial=finishes[3];return true;
        }
        public void Scavenge(){if(state!=freeRoam)state.Scavenge();}
        public bool Reload()=>state.Reload();
        public void Tick(float dt,bool focus,float movement,bool run=false){
            bool wasSprinting=sprinting;
            sprinting=Armed&&run&&!focus&&movement>.1f&&!Reloading&&!crouch&&!slide;
            if(wasSprinting&&!sprinting)sprintRelease=state.Current.SprintDelay;
            sprintRelease=Mathf.Max(0,sprintRelease-dt);
            sprintOut=Mathf.MoveTowards(sprintOut,sprinting?1:0,dt*(sprinting?7:9));
            lift=Mathf.Lerp(lift,0,1-Mathf.Exp(-dt*8.4f));
            sideKick=Mathf.Lerp(sideKick,0,1-Mathf.Exp(-dt*12));
            effects.Tick();StepCases(dt);state.Advance(dt);
            travel=Mathf.Clamp01(movement);walk+=dt*(3+travel*9);
            draw=Mathf.MoveTowards(draw,0,dt*5);recoil=Mathf.SmoothDamp(recoil,0,ref recoilVelocity,.095f,100,dt);
            aim=Mathf.MoveTowards(aim,Armed&&focus&&!Reloading?1:0,dt/Mathf.Max(.05f,state.FocusTime));
        }
        // Exclude only the firing actor and its equipped model, so the player's parked coupe also stops shots.
        bool Trace(Vector3 from,Vector3 to,out RaycastHit hit,bool throughGlass=false,bool shatter=false){
            Vector3 delta=to-from;float length=delta.magnitude;hit=default;
            if(length<.001f)return false;
            float nearest=float.MaxValue;
            int count=Physics.RaycastNonAlloc(from,delta/length,intersections,length,~0,QueryTriggerInteraction.Ignore);
            for(int j=0;j<count;j++){
                var candidate=intersections[j];var t=candidate.collider.transform;
                if(candidate.distance>=nearest||t==player||t.IsChildOf(player)||t.IsChildOf(model))continue;
                if(throughGlass&&candidate.collider.GetComponent<VehicleGlass040>())continue;
                nearest=candidate.distance;hit=candidate;
            }
            if(shatter){
                for(int j=0;j<count;j++){
                    var candidate=intersections[j];if(candidate.distance>nearest+.005f)continue;
                    var pane=candidate.collider.GetComponent<VehicleGlass040>();if(pane)pane.Shatter(candidate.point);
                }
            }
            return nearest<float.MaxValue;
        }
        public bool Fire(bool press,bool hold,out RaycastHit contact,Transform softTarget=null){
            contact=default;HeadHit=false;
            float cone=Spread;
            if(!TriggerReady||Selected==4&&launched||!state.TryShot(press,hold))return false;
            var view=camera.transform;
            float theta=(float)rng.NextDouble()*Mathf.PI*2;
            float radius=Mathf.Sqrt((float)rng.NextDouble())*Mathf.Tan(cone*Mathf.Deg2Rad);
            var dir=(view.forward+radius*(Mathf.Cos(theta)*view.right+Mathf.Sin(theta)*view.up)).normalized;
            // Optional soft game assist pulls only toward a visible actor near the camera center.
            if(Assist&&aim>.45f&&TargetInView(softTarget)){
                var assist=(softTarget.position+Vector3.up*1.30f-view.position).normalized;
                dir=Vector3.Slerp(dir,assist,.66f*aim).normalized;
            }
            var goal=view.position+dir*state.Current.Range;
            if(Trace(view.position,goal,out var center,Selected!=4))goal=center.point;
            var chest=player.position+Vector3.up*(crouch?.94f:1.32f);
            Vector3 muzzle=flash.position;
            if(Trace(chest,muzzle,out var obstruction)){contact=obstruction;muzzle=chest;}
            else if(Trace(muzzle,goal+(goal-muzzle).normalized*.045f,out var actual,Selected!=4,Selected!=4))contact=actual;
            Vector3 end=contact.collider?contact.point:goal;
            if(contact.collider is CharacterController body){
                float normalized=(body.transform.InverseTransformPoint(contact.point).y-(body.center.y-body.height*.5f))/Mathf.Max(.1f,body.height);
                HeadHit=normalized>.81f;
            }else if(contact.collider&&contact.collider.name=="Driver head")HeadHit=true;
            if(Selected==4)Launch(muzzle,end);
            else {effects.Draw(muzzle,end,contact.collider!=null);if(!Scoped)Eject();}
            lift=Mathf.Min(6,lift+state.Impulse*(1-.25f*aim));
            sideKick=Mathf.Clamp(sideKick+((float)rng.NextDouble()-.48f)*state.Impulse*.85f,-2,2);
            recoil=Mathf.Min(1,recoil+.88f);recoilVelocity=0;flashUntil=Time.time+.048f;
            flash.gameObject.SetActive(!Scoped);avatar.CombatShot(Selected);return true;
        }
        public void Show(bool active,bool first=false){
            bool visible=active&&Armed;
            if(model.gameObject.activeSelf!=visible)model.gameObject.SetActive(visible);
            bool gloves=visible&&first&&!Scoped;
            if(hands.gameObject.activeSelf!=gloves)hands.gameObject.SetActive(gloves);
            if(!active||!Armed)return;
            float phase=ReloadPhase;
            float reload=Reloading?Mathf.SmoothStep(0,1,Mathf.Min(phase/.26f,(1-phase)/.24f)):0;
            float release=Reloading?Mathf.Sin(Mathf.Clamp01((phase-.14f)/.64f)*Mathf.PI):0;
            var socket=first?camera.transform:player;
            if(model.parent!=socket)model.SetParent(socket,false);
            if(first){
                float sway=(1-aim)*(.0045f+.013f*travel);
                float depth=Selected==4?.73f:Selected==3?.56f:.415f;
                float height=Selected==4?.256f:Selected==3?.226f:.172f;
                float adsHeight=localMuzzles[Selected]?-localMuzzles[Selected].localPosition.y-.025f:Selected==1?-.109f:Selected==2?-.15f:Selected==4?-.242f:-.176f;
                model.localPosition=new Vector3(Mathf.Lerp(Selected==4?.30f:.203f,Selected==4?.17f:0,aim)+Mathf.Sin(walk)*sway,
                    Mathf.Lerp(-height,adsHeight,aim)-reload*.115f-draw*.20f+Mathf.Cos(walk*2)*sway-sprintOut*.07f,
                    depth-recoil*.055f);
                model.localRotation=Quaternion.Euler(-recoil*(Selected==1?6:3)+reload*16+draw*19+sprintOut*15,
                    -4*(1-aim)-sprintOut*18-reload*9,reload*12+sideKick*2+sprintOut*5);
                support.localPosition=Vector3.Lerp(new Vector3(-.031f,-.034f,Selected==1?.045f:Selected==4?.18f:.20f),
                    new Vector3(-.13f,-.20f,.045f),release);
            }else{
                model.rotation=camera.transform.rotation*Quaternion.Euler(-recoil*7+reload*22+draw*18+sprintOut*15,0,reload*8+sprintOut*4);
                avatar.FitWeapon(model.rotation,Selected,reload,Mathf.Max(draw,sprintOut),recoil);
                model.position=avatar.WeaponHandPosition;
            }
            for(int i=1;i<visuals.Length;i++)if(visuals[i].gameObject.activeSelf!=(Selected==i&&!Scoped))visuals[i].gameObject.SetActive(Selected==i&&!Scoped);
            flash.localPosition=new Vector3(0,Selected==4?.101f:Selected==2?.055f:.08f,
                Selected==1?.197f:Selected==2?.346f:Selected==4?.395f:Selected==5?.62f:Selected==6?.79f:Selected==7?.35f:.516f);
            if(localMuzzles[Selected]!=null)flash.position=localMuzzles[Selected].position;
            flash.gameObject.SetActive(!Scoped&&Time.time<flashUntil);
        }
        public void Dispose(){
            if(brass)Object.Destroy(brass);foreach(var m in finishes)if(m)Object.Destroy(m);effects.Dispose();Object.Destroy(shell);Object.Destroy(steel);Object.Destroy(grip);Object.Destroy(accent);
        }
    }
}
