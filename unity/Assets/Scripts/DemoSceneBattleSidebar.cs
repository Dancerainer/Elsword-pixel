using UnityEngine;
using UnityEngine.UI;

namespace ElswordPixel {
    public sealed partial class DemoScene {
        const int SidebarLeft=736, SidebarWidth=212, EffectMeterWidth=SidebarWidth-31;
        static readonly string[] BattleTools={"Dungeon Button","Loadout Button","Guide Button","Sound Button","Touch Toggle"};
        RectTransform battleEffects;
        Image soundEmblem;
        Sprite soundOnArt,soundOffArt;

        sealed class EffectRow {
            public RectTransform panel,meter;
            public Image icon;
            public Text label,clock;
            public int seconds=-1;
            public string skill;
        }
        EffectRow awakeningRow,primaryRow,secondaryRow;

        // Reuse the serialized input targets. Only the toolbar faces and their captions change.
        void ConfigureBattleSidebar(){
            if(battleEffects)return;
            var status=labels["Combat State"];
            PlaceMenuItem(status.transform,new Rect(166,427,171,18));
            FitSidebarText(status,10);
            var info=images["Dungeon Panel"];
            PlaceMenuItem(info.transform,new Rect(SidebarLeft,464,SidebarWidth,64));
            SetPanelFace(info,PaintSidebarFrame("Stage plate",SidebarWidth,64,true));
            Visible("Dungeon Accent",false);
            PlaceMenuItem(labels["Zone"].transform,new Rect(SidebarLeft+22,509,168,13));
            PlaceMenuItem(labels["Title"].transform,new Rect(SidebarLeft+6,483,200,25));
            PlaceMenuItem(labels["Mission"].transform,new Rect(SidebarLeft+6,469,200,14));
            FitSidebarText(labels["Zone"],9);
            FitSidebarText(labels["Mission"],9);
            var tile=PaintSidebarFrame("Toolbar tile",40,40,false);
            string[] captions={"MAP","SKILLS","COMBOS","ON","SETUP"};
            var emblems=PaintToolEmblems();
            for(int i=0;i<BattleTools.Length;i++){
                string name=BattleTools[i];
                var button=images[name];
                if(name=="Touch Toggle")button.GetComponent<TouchControl>().action="settings";
                PlaceMenuItem(button.transform,new Rect(SidebarLeft+i*43,419,40,40));
                // PixelButtonFeedback tints the inlay on hover and press.
                var inset=button.transform.Find("Pixel Inlay");
                if(inset){
                    var surface=inset.GetComponent<Image>();
                    surface.sprite=tile;
                    surface.type=Image.Type.Simple;
                    surface.raycastTarget=false;
                    surface.color=Color.white;
                    button.color=Color.clear;
                }else SetPanelFace(button,tile);
                var caption=labels[name+" Text"];
                PlaceMenuItem(caption.transform,new Rect(1,2,38,12));
                caption.text=captions[i];
                caption.color=C(0xe7f3ff);
                FitSidebarText(caption,8);
                var emblem=ControlImage(name+" emblem",new Rect(9,14,22,22),emblems[i],button.transform);
                if(name=="Sound Button"){
                    soundEmblem=emblem;
                    soundOnArt=emblems[i];
                    soundOffArt=emblems[BattleTools.Length];
                }
            }
            RefreshBattleSoundFace();
            // A single right anchor keeps labels, icons and timers together on wide displays.
            battleEffects=UIRect("Battle effects",safeRoot,new Rect(SidebarLeft,0,SidebarWidth,540));
            var banner=safeRoot.Find("Banner Panel");
            if(banner)battleEffects.SetSiblingIndex(banner.GetSiblingIndex());
            awakeningRow=BuildEffectRow("Awakened Buff",C(0xff7885));
            primaryRow=BuildEffectRow("Buff",C(0x6dedcf));
            secondaryRow=BuildEffectRow("Blade Buff",C(0xd3a4ff));
            StyleHudText(battleEffects,"Performance",new Rect(0,315,SidebarWidth,20),null,10,C(0x95f2d4),TextAnchor.MiddleRight);
        }

        static void FitSidebarText(Text text,int size){
            text.fontSize=size;
            text.horizontalOverflow=HorizontalWrapMode.Wrap;
            text.verticalOverflow=VerticalWrapMode.Truncate;
            text.resizeTextForBestFit=true;
            text.resizeTextMinSize=7;
            text.resizeTextMaxSize=size;
        }

        static void SetPanelFace(Image image,Sprite sprite){
            var inset=image.transform.Find("Pixel Inlay");
            if(inset)inset.gameObject.SetActive(false);
            image.sprite=sprite;
            image.type=Image.Type.Simple;
            image.color=Color.white;
        }

        void RefreshBattleSoundFace(){
            if(!soundEmblem)return;
            bool muted=AudioMuted;
            var art=muted?soundOffArt:soundOnArt;
            if(soundEmblem.sprite==art&&labels["Sound Button Text"].text==(muted?"OFF":"ON"))return;
            soundEmblem.sprite=art;
            TextValue("Sound Button Text",muted?"OFF":"ON");
        }

        EffectRow BuildEffectRow(string name,Color accent){
            var back=MakeVitalsSprite(name+" trim",SidebarWidth,23,(x,y)=>{
                int edge=Mathf.Min(x,SidebarWidth-1-x);
                int depth=Mathf.Min(y,22-y);
                if(edge+depth<3)return Color.clear;
                if(edge==0||depth==0||edge+depth==3)return C(0x0c1424);
                if(edge==1||y==21)return Color.Lerp(C(0x1d3044),accent,.46f);
                if(x==24||x==172)return C(0x3a455f);
                return Color.Lerp(C(0x0d192e,.95f),accent,x<24?.27f:y>11?.13f:.07f);
            });
            var panel=StyleHudImage(battleEffects,name+" Panel",new Rect(0,0,SidebarWidth,23),Color.white,back).rectTransform;
            bool crystal=name=="Awakened Buff";
            var icon=StyleHudImage(panel,name+" Icon",new Rect(4,3,17,17),crystal?C(0xff7285):Color.white,crystal?jewel:null);
            icon.preserveAspect=true;
            StyleHudText(panel,name,new Rect(30,2,139,20),null,10,Color.Lerp(accent,Color.white,.56f));
            FitSidebarText(labels[name],10);
            StyleHudText(panel,name+" Time",new Rect(174,2,32,20),null,11,Color.white,TextAnchor.MiddleRight);
            var meter=StyleHudImage(panel,name+" Timer",new Rect(25,1,0,2),accent);
            panel.gameObject.SetActive(false);
            return new EffectRow{panel=panel,meter=meter.rectTransform,icon=icon,label=labels[name],clock=labels[name+" Time"]};
        }

        void PlaceEffectRow(EffectRow row,ref int y,bool active,string title,float left,float total,string skill){
            if(row.panel.gameObject.activeSelf!=active)row.panel.gameObject.SetActive(active);
            if(!active)return;
            if(row.panel.anchoredPosition.y!=y)row.panel.anchoredPosition=new Vector2(0,y);
            y-=26;
            if(row.label.text!=title)row.label.text=title;
            if(skill!=null&&row.skill!=skill){
                row.icon.sprite=SkillIcon(skill);
                row.skill=skill;
            }
            int seconds=Mathf.CeilToInt(left);
            if(row.seconds!=seconds){
                row.seconds=seconds;
                row.clock.text=seconds>0?seconds+"s":"...";
            }
            int width=Mathf.RoundToInt(EffectMeterWidth*Mathf.Clamp01(left/Mathf.Max(.01f,total)));
            if(row.meter.sizeDelta.x!=width)row.meter.sizeDelta=new Vector2(width,2);
        }

        void RenderBattleEffects(){
            if(!battleEffects)return;
            int y=KeyboardMode?392:436;
            PlaceEffectRow(awakeningRow,ref y,game.AwakeningActive,"AWAKENED   DMG +20%",game.AwakeningRemaining,game.AwakeningDuration,null);
            if(game.IsBladeMaster){
                PlaceEffectRow(primaryRow,ref y,game.BloodyAccelRemaining>0,"BLOODY ACCEL   ATK +20%",game.BloodyAccelRemaining,30,"bm-bloody-accel");
                PlaceEffectRow(secondaryRow,ref y,game.GigaDriveRemaining>0,"GIGA DRIVE   ATK +20%",game.GigaDriveRemaining,20,"bm-giga-drive");
            }else{
                PlaceEffectRow(primaryRow,ref y,game.armor>0,"IRON BODY   DMG -38.6%",game.armor,GameModel.ArmorDuration,"iron-body");
                PlaceEffectRow(secondaryRow,ref y,game.ArmageddonActive,game.ArmageddonRemaining>0?"ARMAGEDDON":"ARMAGEDDON / SUMMONING",game.ArmageddonRemaining,25,"armageddon-blade");
            }
            var fps=labels["Performance"].rectTransform;
            if(fps.anchoredPosition.y!=y+3)fps.anchoredPosition=new Vector2(0,y+3);
        }

        Sprite PaintSidebarFrame(string name,int width,int height,bool stage){
            return MakeVitalsSprite(name,width,height,(x,y)=>{
                int edge=Mathf.Min(x,width-1-x),depth=Mathf.Min(y,height-1-y);
                int bevel=edge+depth;
                if(bevel<4)return Color.clear;
                if(edge==0||depth==0||bevel==4)return C(0x091126);
                if(edge==1||depth==1||bevel==5)return y>=height/2?C(0x93accc):C(0x485e81);
                if(y==height-3)return C(0x506281);
                if(stage){
                    if(Mathf.Abs(edge-16)+Mathf.Abs(y-52)<=3)return C(0xffce73);
                    if(edge>6&&edge<23&&y==52)return C(0xc28a53);
                    if(y==45)return C(0x39506b);
                    if(y>45)return C(0x223650);
                }
                if(depth==2||edge==2)return C(0x182439);
                if(!stage&&y<=13)return C(0x111f35);
                return Color.Lerp(C(0x111d30,.96f),C(0x2e445f,.98f),y/(float)height);
            });
        }

        Sprite[] PaintToolEmblems(){
            // Each tile is drawn at 2x. Share a point-sampled atlas for the whole toolbar.
            string[][] tiles={
                new[]{".......rrr.","..oo..r+w+r","oo++oo+r+rr","o++o##orrr#","o++o##o+r+#","o++o##o+x+#","o++ox#o+++#","o+xo#xo+x+#","ox+o##o+oo#","oo#xxxooxxx","xxx..xxx..."},
                new[]{".....w.....","....owo..ow","...oowo..o.","..o++w++o..",".o++owo++o.","owwwwwwwwwo","x#++owo++#x",".x#++w++#x.","w.x##w##x..","...x#w#x...","....xxx...."},
                new[]{"...+..w..+w","..+o.w+.w+#",".+o.w+.w+#.",".o.w+.w+#..","..w+.w+#..o",".w+.w+#..o.","w+.w+#..+..","+.w+#..+...","..+#..o....",".+#..o.....",".#........."},
                new[]{".....w..o..","....ww...o.","...w+w.o..o","www++w..o.o","w+o++w..o.o","w+o++w..o.o","woo+#w..o.o","ooo##w..o.o","...o#w.o..o","....ow...o.",".....o..o.."},
                new[]{"....www....",".ww.ooo.ww.",".wooooooow.","..oo+++oo..","woo+...+oow","oo#+...+#oo","oo#+...+#oo","..o#+++#o..",".oo#####oo.",".##.###.##.","....###...."},
                new[]{".....w.....","....ww.....","...w+w.....","www++wr...r","w+o++w.r.r.","w+o++w..r..","woo+#w.r.r.","ooo##wr...r","...o#w.....","....ow.....",".....o....."}
            };
            Color[] ink={C(0xffc15c),C(0x38cbf5),C(0xff7238),C(0x59dfad),C(0x89b4e5),C(0x95a5b7)};
            var atlas=PaintVitalsTexture("Battle tools",tiles.Length*11,11,(x,y)=>{
                int id=x/11;
                Color color=ink[id];
                switch(tiles[id][10-y][x%11]){
                    case 'w':return C(0xf5fdff);
                    case '+':return Color.Lerp(color,Color.white,.60f);
                    case 'o':return color;
                    case '#':return Color.Lerp(color,C(0x241b38),.38f);
                    case 'x':return Color.Lerp(color,C(0x241b38),.69f);
                    case 'r':return C(0xff5669);
                    default:return Color.clear;
                }
            });
            var sprites=new Sprite[tiles.Length];
            for(int i=0;i<tiles.Length;i++)
                sprites[i]=MakeVitalsSprite(i<BattleTools.Length?BattleTools[i]:"Sound off",atlas,new Rect(i*11,0,11,11));
            return sprites;
        }

        Sprite PaintSkillPlate(){
            return MakeVitalsSprite("Skill number tab",20,14,(x,y)=>{
                int edge=Mathf.Min(x,19-x),depth=Mathf.Min(y,13-y);
                if(edge+depth<3)return Color.clear;
                if(edge==0||depth==0||edge+depth==3)return C(0x091127);
                if(edge==1||depth==1||edge+depth==4)return C(0xc3a575);
                return C(0x142338);
            });
        }
    }
}
