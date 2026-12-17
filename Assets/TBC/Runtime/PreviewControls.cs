using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TBC.Preview
{
    // Touch visual and hit test share exactly the same safe-area coordinates.
    public sealed class PreviewControls : IDisposable
    {
        public struct ActionKey {
            public string Label;public Key Key;
            public ActionKey(string label,Key key){Label=label;Key=key;}
        }
        readonly ActionKey[] actions;readonly bool[] held,pressed,previous,found,edge;
        readonly int[] actionTouches;int moveId=-1,lookId=-1;
        Vector2 moveOrigin,lookPrevious;Texture2D ring,disc;GUIStyle textStyle,smallStyle;
        public Vector2 Move{get;private set;}public Vector2 Look{get;private set;}
        public bool IsHeld(int i)=>held[i];public bool Pressed(int i)=>pressed[i];
        public Rect Safe{get{var r=Screen.safeArea;return new Rect(r.x,Screen.height-r.yMax,r.width,r.height);}}
        float Scale=>Mathf.Max(.35f,Mathf.Min(Safe.width/900f,Safe.height/500f));
        float StickRadius=>68*Scale;
        Vector2 StickCenter=>new Vector2(Safe.x+102*Scale,Safe.yMax-105*Scale);
        public PreviewControls(params ActionKey[] a){
            actions=a;held=new bool[a.Length];pressed=new bool[a.Length];previous=new bool[a.Length];
            found=new bool[a.Length];edge=new bool[a.Length];actionTouches=new int[a.Length];Array.Fill(actionTouches,-1);
        }
        bool flying;public bool SurveyTheme{get;set;}
        bool Visible(int i,bool driving)=>flying?i!=4&&i!=7&&i!=8:!driving||(i!=2&&i!=4&&i!=8);
        Rect ButtonRect(int i,bool driving){
            float s=Scale;Vector2 anchor=new Vector2(Safe.xMax,Safe.yMax);float x=0,y=0,size=62;
            switch(i){
                case 0:x=49;y=235;break;
                case 1:x=57;y=55;size=78;break;
                case 2:x=176;y=62;size=75;break;
                case 3:x=135;y=235;break;
                case 4:x=67;y=148;size=86;break;
                case 5:x=220;y=235;size=54;break;
                case 6:x=284;y=235;size=54;break;
                case 7:x=170;y=145;size=70;break;
                case 8:x=257;y=147;size=64;break;
            }
            if(driving&&i==1){size=94;x=70;y=82;}
            if(driving&&i==7){x=167;y=82;size=68;}
            return new Rect(anchor.x-(x+size*.5f)*s,anchor.y-(y+size*.5f)*s,size*s,size*s);
        }
        static Vector2 Top(Vector2 p)=>new Vector2(p.x,Screen.height-p.y);
        public void Poll(bool driving,bool flight=false){
            flying=flight;
            Move=Vector2.zero;Look=Vector2.zero;Array.Clear(held,0,held.Length);Array.Clear(edge,0,edge.Length);
            var k=Keyboard.current;
            if(k!=null){
                Move=new Vector2((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0));
                for(int i=0;i<actions.Length;i++){held[i]=k[actions[i].Key].isPressed;edge[i]=k[actions[i].Key].wasPressedThisFrame;}
            }
            var mouse=Mouse.current;
            if(mouse!=null&&mouse.rightButton.isPressed)Look=mouse.delta.ReadValue();
            var screen=Touchscreen.current;bool moveFound=false,lookFound=false;Array.Clear(found,0,found.Length);
            if(screen!=null)foreach(var t in screen.touches){
                bool fresh=t.press.wasPressedThisFrame;
                if(!t.press.isPressed&&!fresh)continue;
                int id=t.touchId.ReadValue();Vector2 p=Top(t.position.ReadValue());
                if(fresh){
                    bool button=false;
                    for(int i=0;i<actions.Length;i++)if(Visible(i,driving)&&ButtonRect(i,driving).Contains(p)&&actionTouches[i]<0){actionTouches[i]=id;button=true;edge[i]=true;break;}
                    if(!button&&moveId<0&&p.x<Safe.x+Safe.width*.35f&&p.y>Safe.y+Safe.height*.48f){moveId=id;moveOrigin=p;}
                    else if(!button&&lookId<0){lookId=id;lookPrevious=p;}
                }
                if(t.press.isPressed){
                    if(id==moveId){moveFound=true;var d=p-moveOrigin;Move=Vector2.ClampMagnitude(new Vector2(d.x,-d.y)/StickRadius,1);}
                    if(id==lookId){lookFound=true;var d=p-lookPrevious;Look+=new Vector2(d.x,-d.y);lookPrevious=p;}
                    for(int i=0;i<actions.Length;i++)if(id==actionTouches[i]&&Visible(i,driving)){held[i]=true;found[i]=true;}
                }
            }
            if(!moveFound)moveId=-1;if(!lookFound)lookId=-1;
            for(int i=0;i<actions.Length;i++){if(!found[i])actionTouches[i]=-1;pressed[i]=edge[i]||(held[i]&&!previous[i]);previous[i]=held[i];}
            Move=Vector2.ClampMagnitude(Move,1);
        }
        static Texture2D Circle(bool outline){
            const int n=128;var t=new Texture2D(n,n,TextureFormat.RGBA32,false){name=outline?"Touch outline":"Touch disc",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            var p=new Color32[n*n];for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                float d=new Vector2((x+.5f-n*.5f)/(n*.5f),(y+.5f-n*.5f)/(n*.5f)).magnitude;
                float a=Mathf.Clamp01((.99f-d)*90);if(outline)a*=Mathf.Clamp01((d-.92f)*90);
                p[y*n+x]=new Color32(255,255,255,(byte)(a*255));
            }t.SetPixels32(p);t.Apply(false,true);return t;
        }
        void Paint(Rect rect,Texture2D texture,Color tint){GUI.color=tint;GUI.DrawTexture(rect,texture);}
        string Label(int i,bool driving){
            if(flying){if(i==0)return "EXIT";if(i==1)return "DOWN";if(i==2)return "UP";}
            switch(i){case 0:return driving?"EXIT":"ENTER";case 1:return driving?"BRAKE":"JUMP";case 2:return "RUN";case 3:return "VIEW";case 4:return "STRIKE";case 5:return "LIGHT";case 6:return "RESET";case 7:return SurveyTheme&&!driving?"USE":"USE";default:return actions[i].Label;}
        }
        public void Draw(bool driving,bool flight=false){
            flying=flight;
            if(!ring){ring=Circle(true);disc=Circle(false);}
            float s=Scale;var old=GUI.color;var c=moveId>=0?moveOrigin:StickCenter;
            var baseRect=new Rect(c.x-StickRadius,c.y-StickRadius,StickRadius*2,StickRadius*2);
            Paint(baseRect,disc,new Color(.025f,.045f,.065f,.50f));Paint(baseRect,ring,new Color(.78f,.87f,.91f,.50f));
            var stick=c+new Vector2(Move.x,-Move.y)*StickRadius*.62f;float knob=54*s;
            var handle=new Rect(stick.x-knob*.5f,stick.y-knob*.5f,knob,knob);
            Paint(handle,disc,new Color(.12f,.17f,.21f,.91f));Paint(handle,ring,new Color(.89f,.94f,.94f,.8f));
            if(textStyle==null){textStyle=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};smallStyle=new GUIStyle(textStyle);}
            textStyle.fontSize=Mathf.Max(9,Mathf.RoundToInt(13*s));smallStyle.fontSize=Mathf.Max(8,Mathf.RoundToInt(11*s));
            textStyle.normal.textColor=Color.white;smallStyle.normal.textColor=new Color(.85f,.92f,.96f);
            for(int i=0;i<actions.Length;i++){
                if(!Visible(i,driving))continue;var r=ButtonRect(i,driving);bool primary=i==4||driving&&i==1;
                Color accent=SurveyTheme?(primary?new Color(1,.66f,.24f,.98f):new Color(.20f,.87f,.82f,.92f)):primary?new Color(1,.67f,.25f,.95f):new Color(.74f,.86f,.94f,.65f);
                Paint(r,disc,held[i]?new Color(.63f,.35f,.12f,.94f):SurveyTheme?new Color(.015f,.037f,.060f,.82f):new Color(.035f,.055f,.08f,.68f));
                Paint(r,ring,accent);GUI.color=Color.white;GUI.Label(r,Label(i,driving),r.width<65*s?smallStyle:textStyle);
            }
            GUI.color=Color.white;
            GUI.Label(new Rect(c.x-70*s,c.y+StickRadius+3*s,140*s,20*s),flying?"FLIGHT":driving?"STEER / THROTTLE":"MOVE",smallStyle);
            GUI.color=old;
        }
        public void Dispose(){if(ring)UnityEngine.Object.Destroy(ring);if(disc)UnityEngine.Object.Destroy(disc);}
    }
}
