using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace Gust
{
    public sealed partial class Arena
    {
        RectTransform sheet;
        Font display, japanese;
        readonly List<Band> bands = new();
        readonly List<Text> labels = new();
        int bandCount, labelCount, depth;
        Vector2 mousePos;
        static readonly Color Fog = RGB(0xA8CEDD), Navy = RGB(0x1D3C57);

        void Interface()
        {
            var canvas = new GameObject("Flight board", typeof(Canvas)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            sheet = new GameObject("16-9",typeof(RectTransform)).GetComponent<RectTransform>();
            sheet.SetParent(canvas.transform, false);
            sheet.sizeDelta = new Vector2(1600,900);
            display = Font.CreateDynamicFontFromOSFont(new[] {"Arial Black","Arial","Segoe UI"},90);
            japanese = Font.CreateDynamicFontFromOSFont(new[] {"Meiryo","Yu Gothic","MS Gothic","Segoe UI"},36);
        }

        T Slot<T>(List<T> list, int i, Color tint, float x, float y, float w, float h, float angle) where T:Graphic
        {
            if (i==list.Count)
            {
                var g = new GameObject(typeof(T).Name,typeof(RectTransform)).AddComponent<T>();
                g.rectTransform.SetParent(sheet,false);
                g.raycastTarget = false;
                list.Add(g);
            }
            var item = list[i];
            if (!item.gameObject.activeSelf) item.gameObject.SetActive(true);
            var t = item.rectTransform;
            if (t.GetSiblingIndex()!=depth) t.SetSiblingIndex(depth);
            depth++;
            t.anchoredPosition = new Vector2(x+w*.5f-800,450-y-h*.5f);
            t.sizeDelta = new Vector2(w,h);
            t.localRotation = Quaternion.Euler(0,0,angle);
            item.color = tint;
            return item;
        }

        void Stripe(float x,float y,float w,float h,Color color,float skew=0,float angle=0)
            => Slot(bands,bandCount++,color,x,y,w,h,angle).Shape(skew,0,0);

        void Arc(Vector2 p,float radius,float width,Color color,float arc=360,float angle=0)
            => Slot(bands,bandCount++,color,p.x-radius,p.y-radius,radius*2,radius*2,angle).Shape(0,width,arc);

        void Label(string value,float x,float y,float width,int size,Color color,bool jp=false,bool middle=false,bool italic=false)
        {
            var t=Slot(labels,labelCount++,color,x,y-size,width,size*2,0);
            t.font = jp ? japanese : display;
            t.fontStyle = italic ? FontStyle.BoldAndItalic : FontStyle.Bold;
            t.fontSize = size;
            t.alignment = middle ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.text = value;
        }

        void Button(int id,string label,float x,float y,float w,string hint=null)
        {
            bool current = row==id;
            if (new Rect(x,y,w,70).Contains(mousePos)) hover=id;
            float left = x+(current ? 14 : 0);
            Stripe(left,y,w,70,current ? Gold : Navy,11);
            if (current) Stripe(left-15,y,8,70,Cream,11);
            Label(label,left+32,y+36,w-32,29,current?Ink:Cream,true);
            if (hint!=null) Label(hint,left+w-181,y+35,168,21,current?Ink:Fog,false,true,true);
        }

        void HomeBoard()
        {
            Stripe(-200,-5,866,910,Gold,103);
            Stripe(-200,-5,855,910,Team[0],103);
            Stripe(-200,-5,835,910,Ink,103);
            for (int j=0;j<3;j++) Stripe(87+29*j,101,19,44,j==2?Gold:Team[0],11);
            Label("PORT  07",195,123,245,26,Cream,false,false,true);
            Label("GUSTLINE",57,218,630,107,Cream,false,false,true);
            Label("ガストライン",85,303,400,24,Gold,true);
            Stripe(280,300,292,3,Navy);
            Button(0,"CPUと対戦",80,374,469,"<  "+Names[human]+"  >");
            Button(1,"ふたりで対戦",80,458,451,"1P  +  2P");
            Button(2,"操作とルール",80,542,433);
            Button(3,"終了",80,626,415);
            Label("左右で選手を変更    /    Enter で決定",73,790,490,20,Cream,true);
            Label(muted ? "M   サウンド OFF" : "M   サウンド ON",74,837,355,18,Fog,true);
            for (int i=0;i<2;i++)
            {
                float x = i==0 ? 926 : 1302;
                Stripe(x-110,673,220,64,Ink,12);
                Stripe(x-110,673,12,64,Team[i],12);
                Label(Names[i],x-98,705,195,39,Cream,false,true,true);
            }
        }

        void HelpBoard()
        {
            Stripe(0,0,1600,900,Ink);
            Label("FLIGHT MANUAL",126,106,870,60,Cream,false,false,true);
            Label("相手を3回場外に出すと勝利。ダメージが高いほど遠くに飛びます。",134,193,1320,29,Gold,true);
            Label("150秒で決着がつかない場合は残機数、次にダメージの少なさで判定します。",134,247,1330,23,Fog,true);
            string[] moves = { "操作", "左右に移動", "ジャンプ（空中でも1回）", "足場を降りる・急降下","弱攻撃  /  強攻撃","ガード  /  方向と同時で回避" };
            string[] p1 = { "1P","A   D","W   /   Space","S","F   /   G","H" };
            string[] p2 = { "2P","←   →","↑","↓","J   /   K","L" };
            string[] pad = { "ゲームパッド","左スティック / 十字キー","下ボタン","スティック下","左ボタン / 上ボタン","LB  /  RB" };
            for (int i=0;i<6;i++)
            {
                int y=330+i*58;
                if (i%2==0) Stripe(131,y-28,1334,56,Navy,6);
                Label(moves[i],154,y,365,23,i==0?Gold:Cream,true);
                Label(p1[i],585,y,260,23,i==0?Team[0]:Cream,true);
                Label(p2[i],882,y,150,23,i==0?Team[1]:Cream,true);
                Label(pad[i],1095,y,370,23,i==0?Gold:Cream,true);
            }
            Label("場外では空中ジャンプと空中回避で復帰。ガードは長く続けると崩れます。",134,695,1380,24,Cream,true);
            Label("パッド1台での対人戦は2Pが使用    /    Esc で一時停止    /    M で消音",134,791,1000,21,Fog,true);
            Button(0,"戻る",1190,754,252,"ESC");
        }

        Vector2 Project(float x,float y)
        {
            Vector3 p=lens.WorldToViewportPoint(new Vector3(x,y,0));
            return new Vector2(p.x*1600,900-p.y*900);
        }

        void Readout()
        {
            int seconds = Max(0,150-match.Tick/60);
            Stripe(698,27,204,71,Ink,12);
            Label($"{seconds/60}:{seconds%60:00}",700,62,200,44,Cream,false,true,true);
            for (int i=0;i<2;i++)
            {
                var f=match.Players[i];
                int x=i==0?71:1183;
                Stripe(x,755,346,103,Ink,17);
                Stripe(x+4,740,175,36,Team[i],6);
                string tag = duo ? (i==0?"1P":"2P") : human==i ? "1P" : "CPU";
                Label(tag+"   "+Names[i],x+7,757,169,20,Ink,false,true,true);
                for (int j=0;j<3;j++) Stripe(x+27+j*32,802,23,28,j<f.Stocks ? Team[i] : Navy,5);
                Label(((int)f.Damage)+"%",x+119,804,204,54+(int)(impact[i]*12),f.Damage>=85?Team[0]:Cream,false,true,true);
                if (f.Respawn>0) continue;
                var p=Project(f.X,f.Y+2.70f);
                float px=Clamp(p.x,38,1562);
                float py=Clamp(p.y,40,829);
                if (Abs(px-800)<136) py=Max(py,136);
                Stripe(px-33,py-16,66,29,Ink,5);
                Label(tag,px-32,py-2,64,18,f.Invincible>0 ? Gold : Team[i],false,true);
                var at = Project(f.X,f.Y+1);
                float unit=450/zoom;
                if (f.State==ActionState.Guard)
                {
                    Arc(at,unit*1.23f,6,Team[i], 360f*f.Shield/Match.FullShield,90);
                    Arc(at,unit*1.13f,2,Cream);
                }
                else if (f.Invincible>0) Arc(at,unit*1.16f,3,Gold,250,clock*310);
            }
            Effects();
            if (screen==Page.Ready || match.Tick<32)
            {
                string count = countdown>0 ? ((countdown+47)/48).ToString() : "GO!";
                Stripe(670,307,260,133,Ink,21);
                Label(count,665,371,260,87,Gold,false,true,true);
            }
        }

        void Draw()
        {
            float s = Min(Screen.width/1600f,Screen.height/900f);
            sheet.localScale=Vector3.one*s;
            var m = Mouse.current;
            if (m!=null)
            {
                Vector2 v=m.position.ReadValue();
                mousePos=new Vector2((v.x-Screen.width*.5f)/s+800,450-(v.y-Screen.height*.5f)/s);
            }
            hover=-1;
            labelCount=bandCount=depth=0;
            if (screen==Page.Home) HomeBoard();
            else if (screen==Page.Help) HelpBoard();
            else if (screen==Page.Fight || screen==Page.Ready) Readout();
            else
            {
                Stripe(0,0,1600,900,new Color(.02f,.08f,.16f,.82f));
                bool pause = screen==Page.Pause;
                string result = pause ? "PAUSE" : match.Winner==2 ? "DRAW" : Names[match.Winner]+"  WINS";
                Stripe(390,162,820,142,Ink,30);
                Stripe(390,304,820,8,pause || match.Winner==2 ? Gold : Team[match.Winner],2);
                Label(result,0,235,1600,92,Cream,false,true,true);
                if (pause)
                {
                    Button(0,"試合を続ける",580,360,440);
                    Button(1,"最初から",580,444,440);
                    Button(2,"操作とルール",580,528,440);
                    Button(3,"タイトルへ",580,612,440);
                }
                else
                {
                    Label("KITE    "+match.Players[0].Stocks+"     /     "+match.Players[1].Stocks+"    MICA",0,350,1600,36,Gold,false,true);
                    Button(0,"もう一度対戦",580,470,440);
                    Button(1,"タイトルへ",580,554,440);
                }
                Label(muted ? "M   サウンド OFF" : "M   サウンド ON",0,774,1600,21,Cream,true,true);
            }
            for (int i=labelCount;i<labels.Count;i++) labels[i].gameObject.SetActive(false);
            for (int i=bandCount;i<bands.Count;i++) bands[i].gameObject.SetActive(false);
        }
    }
}
