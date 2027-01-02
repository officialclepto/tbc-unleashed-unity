using UnityEngine;
using UnityEngine.InputSystem;

namespace TBC.Preview
{
    public sealed partial class SurveyCityPreview
    {
        bool phone041;float splashStart041=-10;int loadoutPage041;
        bool StudioSplash041(Rect safe){
            float elapsed=Time.unscaledTime-splashStart041;
            if(started||elapsed>=2.8f)return false;
            var old=GUI.color;
            front.Paint(safe,Color.black);
            float alpha=Mathf.Min(Mathf.Clamp01(elapsed/.45f),Mathf.Clamp01((2.8f-elapsed)/.55f));
            GUI.color=new Color(1,1,1,alpha);
            if(!OverdriveArt041.Draw(new Rect(safe.center.x-300,safe.center.y-105,600,158),"Brand/Studio"))Center(new Rect(safe.center.x-300,safe.center.y-65,600,80),"CHRISTOPHER HOFFMAN FILMS",29,Color.white);
            Center(new Rect(safe.center.x-250,safe.center.y+67,500,30),"P R E S E N T S",17,new Color(.94f,.81f,.57f,alpha));
            GUI.color=old;return true;
        }
        bool Utility041(Rect r,string icon,string fallback){
            bool hit=front.Hit(r);front.Paint(r,new Color(.03f,.095f,.135f,.89f),7);
            if(!OverdriveArt041.Icon(new Rect(r.x+4,r.y+4,r.width-8,r.height-8),icon))Center(r,fallback,10,front.Mint);
            return hit;
        }
        void DrawUtility041(Rect safe){
            float right=safe.xMax-11, x=right-36;
            if(Utility041(new Rect(x,12,36,34),"pause","II")){frontOpen=true;front.Settings=false;SyncPause(true);}
            if(Utility041(new Rect(x,50,36,34),"settings","SET")){frontOpen=true;front.Settings=true;SyncPause(true);}
            if(Competitive||batting||hockey040||inside>=0)return;
            string[] keys={"phone","backpack","garage","radio","map"};
            string[] labels={"PHONE","BAG","CAR","RADIO","MAP"};
            for(int i=0;i<keys.Length;i++){
                if(!Utility041(new Rect(x,100+i*35,36,32),keys[i],labels[i]))continue;
                if(i==0||i==3){phone041=true;SyncPause(true);}
                else if(i==1&&mode==Mode.Foot){loadout=true;SyncPause(true);}
                else if(i==2){if(mode==Mode.Foot&&Vector3.Distance(Flat(Focus),locations.Places[2].Marker)<12){garage=true;SyncPause(true);}else message="Garage available at Poplar home.";}
                else if(i==4){menu=true;SyncPause(true);}
            }
        }
        void DrawPhone041(Rect safe){
            front.Paint(safe,new Color(.008f,.024f,.038f,.87f));
            var r=new Rect(safe.center.x-180,safe.center.y-205,360,410);
            front.Paint(r,front.Ink,16);front.Text(new Rect(r.x+22,r.y+12,280,37),"CLEPTO  /  PHONE",22,front.Mint);
            front.Text(new Rect(r.x+22,r.y+46,310,25),climate.Clock+"   •   "+streetName,13,front.Fog);
            if(front.Button(new Rect(r.x+22,r.y+92,316,42),"MAP / JOBS")){phone041=false;menu=true;}
            if(front.Button(new Rect(r.x+22,r.y+141,316,42),"BACKPACK")){phone041=false;loadout=mode==Mode.Foot;}
            if(front.Button(new Rect(r.x+22,r.y+190,316,42),"RETURN TO POPLAR")){phone041=false;StartSession(1);SyncPause(false);}
            if(front.Button(new Rect(r.x+22,r.y+239,316,42),"SETTINGS")){phone041=false;frontOpen=true;front.Settings=true;}
            front.Text(new Rect(r.x+22,r.y+290,316,43),"RADIO  •  Music stations not installed",13,front.Fog,TextAnchor.MiddleCenter,false);
            if(front.Button(new Rect(r.x+22,r.y+350,316,43),"CLOSE",true)){phone041=false;SyncPause(false);}
        }
        bool HotbarVisible0411()=>showTouch&&!Paused&&mode==Mode.Foot&&!gym041&&!race041&&!people.SparringActive&&!batting&&!hockey040&&inside<0;
        static Rect HotbarRect0411(Rect safe)=>new Rect(safe.center.x-213,safe.yMax-63,426,63);
        static Rect HotbarCell0411(Rect r,int i)=>new Rect(r.x+29+i*74,r.y+5,68,53);
        Rect HotbarScreen0411(){
            var a=input.Safe;float scale=Mathf.Max(.35f,Mathf.Min(a.width/960f,a.height/500f));
            var r=HotbarRect0411(new Rect(0,0,a.width/scale,a.height/scale));
            return new Rect(a.x+r.x*scale,a.y+r.y*scale,r.width*scale,r.height*scale);
        }
        bool KitAvailable0411(int slot)=>slot<PortArsenal.Catalog.Length&&slot<gear.Available&&(!signalActive||SignalHasKit(slot))&&(!rangeActive||slot!=0);
        void PollHotbar0411(){
            if(!HotbarVisible0411()||!Application.isMobilePlatform||Touchscreen.current==null)return;
            var screen=HotbarScreen0411();float scale=screen.width/426;
            foreach(var t in Touchscreen.current.touches){
                if(!t.press.wasPressedThisFrame)continue;
                var pos=t.position.ReadValue();var point=(new Vector2(pos.x,Screen.height-pos.y)-screen.position)/scale;
                var r=new Rect(0,0,426,63);if(!r.Contains(point))continue;
                if(new Rect(0,8,24,48).Contains(point))loadoutPage041=Mathf.Max(0,loadoutPage041-1);
                else if(new Rect(402,8,24,48).Contains(point))loadoutPage041=(loadoutPage041+1)%2;
                else for(int i=0;i<5;i++)if(HotbarCell0411(r,i).Contains(point)){
                    int slot=i+5*loadoutPage041;if(KitAvailable0411(slot))Equip(slot);break;
                }
                break;
            }
        }
        void DrawHotbar041(Rect safe){
            if(!HotbarVisible0411())return;
            var r=HotbarRect0411(safe);
            if(!OverdriveArt041.Draw(r,"UI/loadout",ScaleMode.StretchToFill))front.Paint(r,front.Ink,12);
            if(!Application.isMobilePlatform&&front.Hit(new Rect(r.x,r.y+8,24,48)))loadoutPage041=Mathf.Max(0,loadoutPage041-1);
            if(!Application.isMobilePlatform&&front.Hit(new Rect(r.xMax-24,r.y+8,24,48)))loadoutPage041=(loadoutPage041+1)%2;
            Center(new Rect(r.x,r.y+6,24,50),"‹",24,front.Mint);Center(new Rect(r.xMax-24,r.y+6,24,50),"›",24,front.Mint);
            for(int i=0;i<5;i++){
                int slot=i+5*loadoutPage041;var cell=HotbarCell0411(r,i);
                bool available=KitAvailable0411(slot);
                bool chosen=slot==gear.Selected;front.Paint(cell,chosen?new Color(.05f,.57f,.64f,.82f):new Color(.015f,.045f,.064f,.66f),6);
                string icon=!available?"locked":slot==0?"fists":slot==1?"pistol":slot==4||slot==5?"grenade":"rifle";
                var iconRect=new Rect(cell.x+13,cell.y+1,42,33);
                if(!OverdriveArt041.Icon(iconRect,icon))Center(iconRect,available?slot.ToString():"LOCK",12,front.Fog);
                Center(new Rect(cell.x,cell.y+33,cell.width,19),available?(chosen&&gear.Armed?gear.Ammo:PortArsenal.Catalog[slot].Name.ToUpperInvariant()):"LOCKED",9,chosen?Color.white:front.Fog);
                if(available&&!Application.isMobilePlatform&&front.Hit(cell))Equip(slot);
            }
        }
    }
}
