using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ElswordPixel {
    public sealed partial class DemoScene {
        RectTransform touchHUD,keyboardHUD,potionDock;
        RectTransform touchJump,touchAwaken,stickUpArrow;
        Vector2 defaultAwakenPosition;
        BattleJoystick battleStick;
        readonly List<Sprite> controlSprites=new List<Sprite>();
        readonly Image[] wheelIcons=new Image[GameModel.SkillSlotCount],wheelCooldown=new Image[GameModel.SkillSlotCount];
        readonly Text[] wheelTimers=new Text[GameModel.SkillSlotCount],potionTimers=new Text[GameModel.PotionSlotCount];
        readonly Image[] potionShades=new Image[GameModel.PotionSlotCount];
        readonly List<RectTransform> rightTouchWidgets=new List<RectTransform>();
        bool? drawnKeyboardMode;
        readonly int[] drawnPotionSeconds={-1,-1,-1};

        static readonly string[] legacyTouchButtons={"Touch Left","Touch Right","Touch Dash","Touch Jump","Touch Attack","Touch Attack X"};
        static readonly string[] leftHudWidgets={"Combat State","Awakening Button"};
        static readonly string[] rightHudWidgets={
            "Dungeon Panel","Dungeon Accent","Zone","Title","Mission","Touch Toggle","Sound Button",
            "Dungeon Button","Loadout Button","Guide Button"
        };
        static readonly Vector2[] lowerSkillArc={
            new Vector2(707,143),new Vector2(774,182),new Vector2(841,200),new Vector2(908,183)
        };
        static readonly Vector2 upperSkillArcOffset=new Vector2(-13,102);
        // Non-shipping recording fixtures replay the old independent directional buttons by name.
#if (ROOT_REDRAW_CHECK_V32 || ROOT_FACTORY_RAVEN_PLAYER_R1464 || ROOT_CARGO_BOSS_PLAYER_R1467 || ROOT_RECYCLE_NATURAL_PLAYER_R1471 || ROOT_OCCLUSION_CHECK_R1462) && !UNITY_EDITOR && !UNITY_ANDROID
        static readonly bool FixtureTouchLayout=System.Array.Exists(System.Environment.GetCommandLineArgs(),arg=>
            (arg.StartsWith("--root-",System.StringComparison.Ordinal)&&arg.Contains("-check-v"))
            ||arg=="--factory-raven-check-r1464"||arg=="--cargo-boss-check-r1467"
            ||arg=="--recycle-natural-check-r1471"||arg=="--below-lying-contact-check-r1483"
            ||arg=="--native-occlusion-check-r1462"||arg=="--below-core-readability-check-r1482"
            ||arg=="--check-dungeon-list");
#else
        bool FixtureTouchLayout {get{return false;}}
#endif
        internal bool CanMoveStick {get{return !KeyboardMode&&!settingsOpen&&string.IsNullOrEmpty(openMenu)&&!game.paused&&game.player.hp>0&&!BossIntroductionActive;}}
        internal void StickVerticalPressed(int sign){
            // Filter only the stick's upward edge, after diagonal sprint detection.
            if(sign<0)Action("drop");
            else if(sign>0&&!useTouchJumpButton)Action("jump");
        }
        internal void StickDirectionChanged(int sign,bool dash){
            tappedDashDirection=dash?sign:0;
            pending.dashPressed=dash;
        }
        void DirectionPressed(int sign){
            float last=sign<0?lastLeftTap:lastRightTap;
            tappedDashDirection=0;
            if(wallClock-last<.26f){tappedDashDirection=sign;pending.dashPressed=true;}
            // Any opposite direction breaks a repeated-direction command.
            lastLeftTap=sign<0?wallClock:-10;lastRightTap=sign>0?wallClock:-10;
        }
        void ResetBattleGesture(){
            if(battleStick)battleStick.ResetGesture();
            lastLeftTap=lastRightTap=-10;tappedDashDirection=0;
        }
        BattleHudArt battleArt;
        Sprite KeepControlSprite(Sprite sprite){controlSprites.Add(sprite);return sprite;}
        void DisposeBattleControls(){
            foreach(var sprite in controlSprites)if(sprite)Destroy(sprite);
            controlSprites.Clear();
            if(battleArt!=null){Destroy(battleArt.texture);battleArt=null;}
        }
        static Rect CenterBox(float x,float y,float diameter){return new Rect(x-diameter/2,y-diameter/2,diameter,diameter);}
        Image ControlImage(string name,Rect rect,Sprite sprite,Transform parent,bool target=false){
            var image=UIRect(name,parent,rect).gameObject.AddComponent<Image>();image.sprite=sprite;image.raycastTarget=target;
            if(sprite)image.preserveAspect=true;
            return image;
        }
        void BindAction(Image image,string action){
            var button=image.gameObject.AddComponent<TouchControl>();button.owner=this;button.action=action;button.pulseOnPress=true;
        }
        void BuildBattleControls(){
            battleArt=new BattleHudArt();
            var full=new Rect(0,0,960,540);
            touchHUD=UIRect("Touch battle controls",safeRoot,full);
            keyboardHUD=UIRect("Keyboard battle controls",safeRoot,full);
            touchHUD.gameObject.AddComponent<CanvasGroup>().alpha=.80f;
            keyboardHUD.gameObject.AddComponent<CanvasGroup>().alpha=.70f;
            potionDock=UIRect("Potion rack",safeRoot,new Rect(0,0,178,58));
            Transform banner=safeRoot.Find("Banner Panel");
            foreach(Transform group in new[]{touchHUD,keyboardHUD,potionDock})group.SetSiblingIndex(banner?banner.GetSiblingIndex():0);
            foreach(string name in new[]{"Footer","Keyboard Hint","System Hint","Skill Bar","Awakening Button"})MoveToKeyboard(name);
            for(int i=0;i<GameModel.SkillSlotCount;i++)
                foreach(string part in new[]{"Skill ","Skill Icon ","Skill Glyph ","Skill Key ","Skill Name ","Cooldown Shade ","Cooldown "})MoveToKeyboard(part+i);
            foreach(string name in legacyTouchButtons)safeRoot.Find(name)?.gameObject.SetActive(FixtureTouchLayout);
            safeRoot.Find("Potion Button")?.gameObject.SetActive(false);

            var steel=KeepControlSprite(battleArt.Disc(C(0xc6deef)));
            var amber=KeepControlSprite(battleArt.Disc(C(0xff9952)));
            var crimson=KeepControlSprite(battleArt.Disc(C(0xff626b)));
            var blue=KeepControlSprite(battleArt.Disc(C(0x6bafff)));
            var thumb=KeepControlSprite(battleArt.Disc(C(0xdbdff4),true));
            BuildJoystick(blue,thumb);
            var skillPlate=PaintSkillPlate();
            for(int i=0;i<GameModel.SkillSlotCount;i++)
                BuildWheelSlot(i,i<lowerSkillArc.Length?steel:blue,skillPlate);
            BuildCommand("Touch Light","attack","LIGHT",893,70,86,amber,BattleHudArt.Blade,C(0xff7239));
            BuildCommand("Touch Heavy","attackX","HEAVY",796,70,86,steel,BattleHudArt.GreatBlade,C(0x8eceff));
            touchAwaken=BuildCommand("Touch Awaken","awaken","AWAKEN",708,63,44,crimson,BattleHudArt.Crystal,C(0xff3f53));
            defaultAwakenPosition=touchAwaken.anchoredPosition;
            touchJump=BuildCommand("Touch Jump Button","jump","JUMP",706,64,80,blue,BattleHudArt.Jump,C(0x47e5ed));
            BuildPotions();BuildEnemyGuide();battleArt.Upload();
            touchHUD.gameObject.SetActive(false);keyboardHUD.gameObject.SetActive(false);potionDock.gameObject.SetActive(false);
        }
        void ApplyTouchJumpLayout(){
            touchJump.gameObject.SetActive(useTouchJumpButton);
            stickUpArrow.gameObject.SetActive(!useTouchJumpButton);
            touchAwaken.anchoredPosition=useTouchJumpButton?new Vector2(636,86)-touchAwaken.sizeDelta*.5f:defaultAwakenPosition;
        }
        void MoveToKeyboard(string name){
            var child=safeRoot.Find(name);
            if(child)child.SetParent(keyboardHUD,false);
        }
        void BuildJoystick(Sprite disc,Sprite thumbSprite){
            const float size=256;
            var pad=ControlImage("Movement pad",CenterBox(138,140,size),null,touchHUD,true);
            // Keep the movement area translucent while the action icons stand out on bright maps.
            pad.gameObject.AddComponent<CanvasGroup>().alpha=.75f;
            pad.color=Color.clear;
            ControlImage("Movement inner pad",new Rect((size-176)/2,(size-176)/2,176,176),disc,pad.transform);
            battleStick=pad.gameObject.AddComponent<BattleJoystick>();battleStick.owner=this;
            battleStick.sprintRing=ControlImage("Movement sprint ring",new Rect(0,0,size,size),KeepControlSprite(battleArt.SprintRing()),pad.transform);
            battleStick.sprintRing.color=new Color(.65f,.78f,1,.70f);
            Label("Movement sprint hint","SPRINT",new Rect((size-72)/2,9,72,14),8,C(0xb9d7ff),TextAnchor.MiddleCenter,pad.transform);
            var arrow=KeepControlSprite(battleArt.Stamp(BattleHudArt.Arrow,C(0x9cafe3)));
            for(int axis=0;axis<4;axis++){
                float angle=axis*90;Vector2 offset=Quaternion.Euler(0,0,angle)*(Vector2.up*65);
                var mark=ControlImage("Stick arrow "+axis,new Rect(0,0,14,9),arrow,pad.transform);
                if(axis==0)stickUpArrow=mark.rectTransform;
                var r=mark.rectTransform;r.pivot=new Vector2(.5f,.5f);r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.anchoredPosition=offset;r.localRotation=Quaternion.Euler(0,0,angle);
            }
            var thumb=ControlImage("Stick thumb",new Rect(0,0,58,58),thumbSprite,pad.transform);
            var tr=thumb.rectTransform;tr.pivot=new Vector2(.5f,.5f);tr.anchorMin=tr.anchorMax=tr.pivot;tr.anchoredPosition=Vector2.zero;
            battleStick.thumb=tr;
        }
        void BuildWheelSlot(int index,Sprite frame,Sprite plate){
            const int size=56;
            var center=lowerSkillArc[index%lowerSkillArc.Length];
            if(index>=lowerSkillArc.Length)center+=upperSkillArcOffset;
            var button=ControlImage("Wheel slot "+(index+1),CenterBox(center.x,center.y,size),frame,touchHUD,true);
            rightTouchWidgets.Add(button.rectTransform);
            BindAction(button,"skill"+index);
            // The rectangular source icons are clipped to the inner edge of their circular bezel.
            var mask=ControlImage("Wheel aperture "+index,new Rect(4,4,size-8,size-8),frame,button.transform);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic=false;
            wheelIcons[index]=ControlImage("Wheel skill art "+index,new Rect(0,0,size-8,size-8),null,mask.transform);
            wheelIcons[index].color=Color.white;
            wheelCooldown[index]=ControlImage("Wheel cooldown shade "+index,new Rect(0,0,size-8,size-8),null,mask.transform);
            wheelCooldown[index].color=C(0x091126,.76f);
            wheelTimers[index]=Label("Wheel cooldown "+index,"",new Rect(0,7,size,size-14),15,Color.white,TextAnchor.MiddleCenter,button.transform);
            var badge=ControlImage("Wheel number plate "+index,new Rect(18,-4,20,14),plate,button.transform);
            Label("Wheel number "+index,(index+1).ToString(),new Rect(0,0,20,14),10,C(0xffedba),TextAnchor.MiddleCenter,badge.transform);
        }
        RectTransform BuildCommand(string name,string action,string title,float x,float y,int size,Sprite frame,string[] pixels,Color color){
            var button=ControlImage(name,CenterBox(x,y,size),frame,touchHUD,true);BindAction(button,action);
            rightTouchWidgets.Add(button.rectTransform);
            int art=Mathf.RoundToInt(size*.50f);
            ControlImage(name+" emblem",new Rect((size-art)/2,(size-art)/2+5,art,art),KeepControlSprite(battleArt.Stamp(pixels,color)),button.transform);
            Label(name+" caption",title,new Rect(2,5,size-4,Mathf.RoundToInt(size*.28f)),size>=75?10:8,C(0xffedcc),TextAnchor.MiddleCenter,button.transform);
            return button.rectTransform;
        }

        static void AnchorBattleHorizontally(RectTransform widget,float anchor){
            if(!widget)return;
            var lower=widget.anchorMin;
            var upper=widget.anchorMax;
            widget.anchorMin=new Vector2(anchor,lower.y);
            widget.anchorMax=new Vector2(anchor,upper.y);
        }

        void AnchorBattleWidgets(string[] names,float anchor){
            foreach(string name in names){
                if(images.TryGetValue(name,out var image))AnchorBattleHorizontally(image.rectTransform,anchor);
                else if(labels.TryGetValue(name,out var label))AnchorBattleHorizontally(label.rectTransform,anchor);
            }
        }

        void FitBattleEdges(float extraWidth){
            // All widgets retain their authored offsets from a 960-unit frame.
            // Move that frame for each edge group while leaving center content in place.
            float anchor=extraWidth/(2*960);
            AnchorBattleHorizontally(safeRoot.Find("Player Vitals") as RectTransform,-anchor);
            AnchorBattleHorizontally(comboReadout,-anchor);
            if(battleStick)AnchorBattleHorizontally(battleStick.transform as RectTransform,-anchor);
            AnchorBattleWidgets(leftHudWidgets,-anchor);
            AnchorBattleWidgets(rightHudWidgets,anchor);
            AnchorBattleHorizontally(battleEffects,anchor);
            foreach(var widget in rightTouchWidgets)AnchorBattleHorizontally(widget,anchor);
        }
        void BuildPotions(){
            var rack=Panel("Medicine case",new Rect(0,0,178,58),C(0x19273d,.79f),potionDock);
            string[] labels={"50 MP","100 MP","FULL"};
            uint[] colors={0x53c9f7,0x6d83ff,0xf783a3};
            for(int i=0;i<GameModel.PotionSlotCount;i++){
                var button=Panel("Medicine "+i,new Rect(4+i*57,4,56,50),C(0x152335,.83f),rack.transform);
                button.raycastTarget=true;BindAction(button,"potion"+(i+1));
                var bottle=KeepControlSprite(battleArt.Stamp(BattleHudArt.Bottle,C(colors[i])));
                if(i==0)recoveryMpBottle=bottle;
                if(i==2)recoveryHpBottle=bottle;
                ControlImage("Medicine bottle "+i,new Rect(15,13,26,32),bottle,button.transform);
                Label("Medicine key "+i,(i+1).ToString(),new Rect(4,32,12,13),8,C(0xffdf98),TextAnchor.MiddleLeft,button.transform);
                Label("Medicine dose "+i,labels[i],new Rect(2,1,52,13),8,C(0xdce9f6),TextAnchor.MiddleCenter,button.transform);
                potionShades[i]=ControlImage("Medicine cooldown shade "+i,new Rect(3,3,50,44),null,button.transform);
                potionShades[i].color=C(0x0b1325,.73f);
                potionTimers[i]=Label("Medicine cooldown "+i,"",new Rect(0,0,56,50),14,Color.white,TextAnchor.MiddleCenter,button.transform);
            }
        }
        void RefreshBattleControls(){
            bool keyboard=KeyboardMode;
            if(drawnKeyboardMode!=keyboard){
                touchHUD.gameObject.SetActive(!keyboard&&!FixtureTouchLayout);
                keyboardHUD.gameObject.SetActive(keyboard||FixtureTouchLayout);
                potionDock.gameObject.SetActive(true);
                potionDock.anchoredPosition=keyboard?new Vector2(213,30):new Vector2(391,13);
                foreach(string name in BattleTools)Visible(name,keyboard);
                PlaceMenuItem(images["Pause Button"].transform,new Rect(407,483,146,48));
                PlaceMenuItem(images["Progress Track"].transform,new Rect(423,480,114,3));
                images["Progress Fill"].rectTransform.anchoredPosition=new Vector2(423,480);
                drawnKeyboardMode=keyboard;
            }
            for(int i=0;i<GameModel.PotionSlotCount;i++){
                int seconds=Mathf.CeilToInt(Mathf.Max(0,game.potionCooldowns[i]));
                if(drawnPotionSeconds[i]==seconds)continue;
                drawnPotionSeconds[i]=seconds;potionShades[i].enabled=seconds>0;
                potionTimers[i].text=seconds>0?seconds.ToString():"";
            }
        }
    }
}
