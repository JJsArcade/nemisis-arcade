using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace Nemesis.Boxing
{
    [DefaultExecutionOrder(950)]
    public sealed class GoldArenaHud : MaskableGraphic
    {
        MatchManager match;
        Text clock, round, mode, message, combo, damage, warning, count;
        Text[] heatLabel=new Text[2], rageLabel=new Text[2];
        Text[] vitality = new Text[2];
        float[] hp = {100,100}, trail = {100,100}, guard = {100,100}, stamina = {100,100};
        int[] wins = new int[2];
        int serial=-1, streak;
        float last, sum, notice;
        CanvasGroup group;
        Transform old, intro;
        static Color C(uint rgb) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        static readonly Color dark=C(0x0A101D), gold=C(0xF8C361), light=C(0xFFF4B2);
        static readonly Color[] corner={ C(0x28B7FF), C(0xFF483E) };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= Install;
            SceneManager.sceneLoaded += Install;
        }
        static void Install(Scene s,LoadSceneMode mode)
        {
            if(s.name!="Phase6_NemesisArena") return;
            var m=Object.FindAnyObjectByType<MatchManager>();
            if(!m) return;
            var root=new GameObject("Gold Arena",typeof(RectTransform),typeof(CanvasGroup),typeof(CanvasRenderer));
            var rt=(RectTransform)root.transform;
            rt.SetParent(m.transform,false);
            rt.anchorMin=rt.anchorMax=rt.pivot=Vector2.one*.5f;
            rt.sizeDelta=new Vector2(1600,900);
            var h=root.AddComponent<GoldArenaHud>();
            h.match=m;
            h.raycastTarget=false;
            h.group=root.GetComponent<CanvasGroup>();
            h.group.blocksRaycasts=false;
            h.group.alpha=0;
        }

        Text Write(string value,float x,float y,float w,float height,int size,Color tint,bool italic=true)
        {
            var label=ArenaUI.Label(transform,"HUD "+value,value,size,tint,x,-y,w,height);
            label.fontStyle=italic?FontStyle.BoldAndItalic:FontStyle.Bold;
            label.horizontalOverflow=HorizontalWrapMode.Overflow;
            label.verticalOverflow=VerticalWrapMode.Overflow;
            var outline=label.gameObject.AddComponent<Outline>();
            outline.effectColor=new Color(0,0,0,.85f);
            outline.effectDistance=new Vector2(1.5f,-1.5f);
            return label;
        }

        protected override void Start()
        {
            base.Start();
            if(!match || !match.Arcade) { gameObject.SetActive(false); return; }
            if(!match.hud) match.hud=Object.FindAnyObjectByType<ArenaHud>();
            if(!match.hud) { gameObject.SetActive(false); return; }
            old=match.hud.transform;
            transform.SetParent(old,false);
            rectTransform.anchorMin=rectTransform.anchorMax=rectTransform.pivot=Vector2.one*.5f;
            rectTransform.anchoredPosition3D=Vector3.zero;
            rectTransform.sizeDelta=new Vector2(1600,900);
            rectTransform.localScale=Vector3.one*1.2f;
            intro=match.transform.Find("Round announcements");
            transform.SetSiblingIndex(1);
            for(int side=0;side<2;side++)
            {
                bool a=side==0;
                var photo=ArenaUI.Rect(transform,"Portrait",a?48:1436,-46,116,114).gameObject.AddComponent<RawImage>();
                photo.texture=Resources.Load<Texture2D>("NemesisHUD/"+(a?"Blue":"Red"));
                photo.raycastTarget=false;
                Write(a?"P1   /   PLAYER":"CPU   /   CYBORG",a?182:1166,33,252,39,24,Color.white);
                vitality[side]=Write("100",a?590:921,77,89,34,25,Color.white);
                Write("GUARD",a?190:1320,117,90,25,17,C(0x9BE6FF));
                heatLabel[side]=Write("",a?40:1350,773,210,38,18,C(0x8BEAFF));
                rageLabel[side]=Write("",a?252:1218,773,130,38,17,Color.white);
                Write("STAMINA",a?46:1424,829,130,40,19,light);
            }
            clock=Write("90",721,54,158,94,76,light);
            round=Write("",720,22,160,34,19,gold,false);
            mode=Write("",510,119,164,26,15,light);
            message=Write("",460,825,680,40,22,Color.white);
            warning=Write("",480,759,640,45,29,gold);
            combo=Write("",35,262,380,68,43,light);
            damage=Write("",35,326,380,44,28,C(0xFF8C72));
            count=Write("",320,384,960,135,100,light);
            var shadow=count.gameObject.AddComponent<Shadow>();
            shadow.effectColor=C(0x8A250C);
            shadow.effectDistance=new Vector2(0,-6);
            Write("J   JAB      K   CROSS      I   LOW KICK      O   HIGH KICK      L   GUARD      SPACE   SLIP      H   HELP",388,865,824,28,15,C(0xDEE8FC));

        }

        void LateUpdate()
        {
            if(!old) return;
            var area=((RectTransform)old).rect;
            float factor=Mathf.Min(area.width/1600f,area.height/900f);
            if(factor>0) rectTransform.localScale=Vector3.one*factor;
            bool visible=!match.IsMatchOver && !match.Reviewing && Time.timeScale>0;
            group.alpha=visible?1:0;
            foreach(Transform child in old)
            {
                if(child.name=="Fight HUD" || child.name=="Link" || child.name=="Keys" || child.name=="Arcade keys")
                    if(child.gameObject.activeSelf) child.gameObject.SetActive(false);
            }
            if(!visible) return;
            if(!intro) intro=match.transform.Find("Round announcements");
            count.text="";
            if(intro && intro.gameObject.activeSelf)
            {
                var cg=intro.GetComponent<CanvasGroup>();
                var src=intro.GetComponentInChildren<Text>();
                if(cg && src)
                {
                    cg.alpha=0;
                    count.text= !match.InIntro && !string.IsNullOrEmpty(match.Finish) ? match.Finish : src.text;
                    count.color=src.text=="FIGHT!" ? C(0xFFB338) : light;
                    count.rectTransform.localScale=Vector3.one*Mathf.Clamp(src.rectTransform.localScale.x,.75f,1.19f);
                }
            }
            bool reset=serial!=match.ResetSerial;
            serial=match.ResetSerial;
            if(reset){streak=0;sum=0;notice=0;}
            float now=Time.time;
            if(!reset && match.RedHp<hp[1])
            {
                if(now-last>.76f){streak=0;sum=0;}
                streak++; sum+=hp[1]-match.RedHp;
                last=now;notice=now+1.05f;
            }
            if(!reset && match.BlueHp<hp[0]) { streak=0; sum=0; }
            combo.text=now<notice && streak>1 ? streak+" HIT COMBO":"";
            damage.text=now<notice && streak>1 ? Mathf.RoundToInt(sum)+" DAMAGE":"";
            hp[0]=match.BlueHp; hp[1]=match.RedHp;
            guard[0]=match.BlueGuard;guard[1]=match.RedGuard;
            stamina[0]=match.BlueStamina;stamina[1]=match.RedStamina;
            wins[0]=match.BlueRoundsWon;wins[1]=match.RedRoundsWon;
            for(int i=0;i<2;i++)
            {
                trail[i]=reset?hp[i]:Mathf.MoveTowards(trail[i],hp[i],24*Time.deltaTime);
                PowerMeter power=i==0?match.PlayerPower:match.RivalPower;
                heatLabel[i].text=(i==0?"[U] ":"")+"HEAT  "+(power.Heat==100?"READY":power.Heat+"%");
                rageLabel[i].text=(i==0?"[P] ":"")+"RAGE "+(power.Spent?"USED":power.Rage(hp[i])?"ON":"");
                rageLabel[i].color=power.Rage(hp[i])?light:Color.white;
                vitality[i].text=Mathf.CeilToInt(hp[i]).ToString();
            }
            round.text="ROUND "+match.Round;
            clock.text=Mathf.CeilToInt(match.SecondsLeft).ToString("00");
            clock.color=match.SecondsLeft<10?corner[1]:light;
            mode.text=match.Round==1?"OBSERVING":match.Round==2?"ADAPTING":"COUNTERING";
            message.text=match.CombatActive ? match.Readout : "A  /  D     MOVE";
            warning.text=match.RedWindup && match.CombatActive?match.Threat+"    /    GUARD OR SLIP":"";
            SetVerticesDirty();
        }

        VertexHelper builder;
        bool mirror;
        void Quad(float x,float y,float w,float h,float skew,Color top,Color bottom)
        {
            if(w<=0) return;
            int n=builder.currentVertCount;
            void V(float a,float b,Color c) => builder.AddVert(new Vector3(mirror?800-a:a-800,450-b,0),c,Vector2.zero);
            V(x,y,top); V(x+skew,y+h,bottom); V(x+w+skew,y+h,bottom); V(x+w,y,top);
            builder.AddTriangle(n,n+1,n+2); builder.AddTriangle(n,n+2,n+3);
        }
        void Plate(float x,float y,float w,float h,float s,Color color)
        {
            Quad(x-3,y-3,w+6,h+7,s,dark,Color.black);
            Quad(x,y,w,h,s,light,C(0x835120));
            Quad(x+3,y+3,w-6,h-6,s,color,dark);
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); builder=vh;
            for(int i=0;i<2;i++)
            {
                mirror=i==1;
                Plate(140,36,514,47,27,C(0x343949));
                Quad(160,39,267,33,23,corner[i],dark);
                Plate(144,71,535,45,29,dark);
                float fill=Mathf.Clamp01(hp[i]/100f)*515;
                Quad(154,77,515*Mathf.Clamp01(trail[i]/100f),32,21,C(0xF85A33),C(0x750905));
                Quad(154,77,fill,16,10,light,C(0xFFAF0B));
                Quad(164,93,fill,16,11,C(0xFDB723),C(0xEE4612));
                Quad(156,78,fill,3,2,Color.white,light);
                Plate(181,116,481,28,17,C(0x183145));
                for(int k=0;k<5;k++)
                {
                    Quad(280+45*k,122,42,15,9,C(0x263F53),dark);
                    Quad(280+45*k,122,42*Mathf.Clamp01(guard[i]/20f-k),15,9,C(0xBEFFFF),C(0x159EDC));
                }
                for(int k=0;k<3;k++)
                {
                    float x=619+32*k;
                    Color c=wins[i]>k?gold:dark;
                    Quad(x,151,16,10,-7,light,gold); Quad(x-7,161,16,10,7,gold,C(0x825322));
                    Quad(x+2,154,12,7,-5,c,c); Quad(x-3,161,12,7,5,c,c);
                }
                Plate(18,32,157,148,18,corner[i]);
                Quad(44,43,124,121,0,dark,dark);
                Quad(42,169,127,5,2,corner[i],Color.white);
                if(match && heatLabel[i])
                {
                    var energy=i==0?match.PlayerPower:match.RivalPower;
                    Plate(28,770,355,45,16,dark);
                    Quad(35,775,205,34,12,C(0x154870),dark);
                    Quad(35,775,2.05f*energy.Heat,34,12,C(0x13A9D9),C(0x093A70));
                    Quad(244,775,130,34,12,energy.Rage(hp[i])?C(0xFF4933):C(0x652132),dark);
                }
                Plate(28,819,342,59,26,corner[i]);
                for(int j=0;j<5;j++)
                {
                    Quad(178+35*j,834,32,28,14,dark,dark);
                    Quad(178+35*j,834,32*Mathf.Clamp01(stamina[i]/20f-j),28,14,light,C(0xF58D12));
                }
                for(int k=0;k<3;k++) Quad(624+19*k,24+11*k,61,8,12,light,C(0xAB6B26));
                Quad(672,49,128,54,31,light,C(0xA96A24));
                Quad(703,103,97,56,42,C(0xA96A24),gold);
                Quad(684,54,116,49,28,C(0x33313C),dark);
                Quad(712,103,88,48,37,dark,C(0x302124));
            }
            mirror=false;
            Plate(724,18,152,37,0,C(0x342518));
            Plate(426,824,726,44,21,C(0x18253D));
            Quad(385,867,830,26,0,new Color(0,0,0,.78f),new Color(0,0,0,.62f));
            if(match && Time.time-match.LastSpecial < .35f)
            {
                float f=Mathf.Clamp01((Time.time-match.LastSpecial)/.35f);
                Color glow=match.ImpactColor; glow.a=(1-f)*.7f;
                for(int j=0;j<8;j++)
                {
                    float y=260+j*51;
                    float w=(1-f)*(120+(j*47)%114);
                    Quad(0,y,w,4,12,glow,Color.clear);
                    Quad(1600-w,y,w,4,-12,glow,Color.clear);
                }
            }
            if(combo && combo.text.Length>0) Quad(45,322,355,3,-5,gold,light);
            if(count && count.text.Length>0)
            {
                Quad(230,394,1100,128,-44,new Color(.09f,.025f,.01f,.15f),new Color(.24f,.05f,.01f,.7f));
                Quad(319,521,934,4,-6,gold,light);
            }
        }
    }
}
