using UnityEngine;

namespace ElswordPixel {
    public sealed partial class DemoScene {
        SpriteRenderer motionSkillInk;
        readonly Sprite[] windEdges=new Sprite[12],thrustEdges=new Sprite[6];
        Texture2D edgeInk;

        // The spinning blade and the thrust both travel almost edge-on to the
        // camera. A narrow moving highlight keeps them legible over the target.
        // Bake the frames once. No per-cast textures, materials or emitters.
        void BuildEdgeInk(){
            if(edgeInk)return;
            const int width=384,height=224;
            var pixels=new Color32[width*height];
            var glint=new Color32(255,255,230,255);
            var gold=new Color32(255,207,111,230);
            var rim=new Color32(237,111,43,145);
            for(int f=0;f<windEdges.Length;f++){
                int cx=f%4*96+48,cy=f/4*64+32;
                for(int band=0;band<3;band++){
                    float phase=(f/12f+band*.34f)*2*Mathf.PI;
                    for(int step=0;step<=104;step++){
                        float t=step/104f,angle=phase+t*3.55f;
                        float x=Mathf.Cos(angle),depth=Mathf.Sin(angle);
                        // Keep the focus on the front lip. Break the far arc
                        // into flecks so that it never covers the eyes.
                        if(depth>.35f&&step%31>6)continue;
                        int px=Mathf.RoundToInt(x*(39+band*2));
                        int py=Mathf.RoundToInt(11*depth+(band-1)*12+4*(t-.5f)+x*3);
                        int k=(cy+py)*width+cx+px;
                        pixels[k]=t<.35f||depth>0?gold:glint;
                        if(t>.24f&&depth<.35f)pixels[k-width]=rim;
                        if(t>.63f&&depth<0)pixels[k+width]=gold;
                        if(t>.42f&&t<.82f&&depth<-.25f)pixels[k-3*width]=gold;
                    }
                }
            }
            for(int f=0;f<thrustEdges.Length;f++){
                int cx=f*64,cy=208;
                for(int lane=-2;lane<=2;lane++){
                    int head=56-5*Mathf.Abs(lane)+(lane==0?0:(f*4+lane+12)%12);
                    int length=lane==0?46:19+((lane+f+6)*7)%15;
                    for(int d=0;d<length;d++){
                        int offset=lane==0?0:Mathf.RoundToInt(lane*(1.65f+4f*d/length));
                        int k=(cy+offset)*width+cx+head-d;
                        pixels[k]=d<length*.38f?glint:d<length*.78f?gold:rim;
                        if(lane==0&&d<24){pixels[k-width]=gold;pixels[k+width]=gold;}
                    }
                }
            }
            edgeInk=new Texture2D(width,height,TextureFormat.RGBA32,false){name="Blade edge accents",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            edgeInk.SetPixels32(pixels);edgeInk.Apply(false,true);
            for(int f=0;f<windEdges.Length;f++)
                windEdges[f]=Sprite.Create(edgeInk,new Rect(f%4*96,f/4*64,96,64),new Vector2(.5f,.5f),1,0,SpriteMeshType.FullRect);
            for(int f=0;f<thrustEdges.Length;f++)
                thrustEdges[f]=Sprite.Create(edgeInk,new Rect(f*64,192,64,32),new Vector2(.5f,.5f),1,0,SpriteMeshType.FullRect);
        }

        void DisposeEdgeInk(){
            foreach(var sprite in windEdges)if(sprite)DestroyNativeWorldObject(sprite);
            foreach(var sprite in thrustEdges)if(sprite)DestroyNativeWorldObject(sprite);
            if(edgeInk)DestroyNativeWorldObject(edgeInk);
        }

        void DrawThrustEdge(EffectView view,float age,int facing){
            if(game.ActiveSkillId!="assault-slash"||!RenderedWeapon(out var hand,out var angle))return;
            var center=hand+RotateSkillOffset(new Vector2(22*facing,0),angle*facing);
            float alpha=Mathf.Clamp01((.4f-age)*16);
            MinorPart(view,3,thrustEdges[(int)(age*35)%6],center,Vector2.one,InkAlpha(alpha),facing,angle*facing,heroView.sortingOrder+2);
        }

        void DrawRepeatingBladeEdge(float clock,int facing){
            // A held blade has almost no swept area. Only light the moving
            // edge during the repeated contact window, including on a miss.
            var timing=game.GetActionTiming(game.player.clip);
            if(timing==null||timing.hitWindows.Count==0)return;
            var window=timing.hitWindows[0];
            if(clock<window.start||clock>window.end||!RenderedWeapon(out var hand,out var angle))return;
            float period=Mathf.Max(1f/30,window.repeatInterval);
            float phase=Mathf.Repeat((clock-window.start)/period,1);
            if(!motionSkillInk)motionSkillInk=WorldSprite("Skill movement ink",effectsRoot,null,43,Vector3.zero);
            var edge=motionSkillInk;
            edge.sprite=thrustEdges[Mathf.Min(5,(int)(phase*6))];
            BindSkillSpriteTexture(edge);
            edge.enabled=true;edge.flipX=facing<0;edge.sortingOrder=43;
            edge.color=InkAlpha(.82f-.46f*phase);
            edge.transform.localPosition=hand+RotateSkillOffset(new Vector2((23+phase*5)*facing,0),angle*facing);
            edge.transform.localScale=new Vector3(.84f,.58f,1);
            edge.transform.localRotation=Quaternion.Euler(0,0,angle*facing);
        }

        void RegisterGroundSkillInk(bool deferFrames) {
            BuildEdgeInk();
            var data=Resources.Load<TextAsset>("Pixel/skill-fx/ground-sheets");
            var sheets=JsonUtility.FromJson<ArtCatalog>(data.text);
            foreach(var sheet in sheets.effects)MakeLibrary(sheet,deferFrames);
        }

        bool DrawSkillInk(SpriteRenderer renderer,string id,int frame,Vector2 position,int facing,
                          Vector2 scale,Color color,int order) {
            if (!libraries.TryGetValue("skillfx-"+id,out var library) || !library.frames.ContainsKey("play"))
                return false;
            renderer.sprite=library.frames.At("play",frame,out _);
            BindSkillSpriteTexture(renderer);
            renderer.flipX=facing<0;
            renderer.color=color;
            renderer.sortingOrder=order;
            renderer.transform.localScale=new Vector3(scale.x,scale.y,1);
            renderer.transform.localRotation=Quaternion.identity;
            renderer.transform.localPosition=position+Vector2.Scale(SpriteOffset(renderer),scale);
            renderer.enabled=renderer.sprite;
            return renderer.enabled;
        }

        bool SkillInkPart(EffectView view,int slot,string id,int frame,Vector2 world,int facing,
                          Vector2 scale,Color color,int order=44) {
            return DrawSkillInk(SkillComponent(view,slot),id,frame,world-(Vector2)view.root.transform.localPosition,
                                facing,scale,color,order);
        }

        static Color InkAlpha(float opacity) {return new Color(1,1,1,Mathf.Clamp01(opacity));}

        // These short lead-ins belong to the moving actor's animation. The landing/shock
        // already has its own independent world-space Effect emitted by the combat model.
        void RenderMotionSkillInk() {
            if(motionSkillInk)motionSkillInk.enabled=false;
            if(game.player.hp<=0)return;
            string id=game.ActiveSkillId;
            float clock=RenderPlayerClock;
            int facing=game.player.facing;
            if(!game.IsBladeMaster && id=="" && (game.player.clip=="combo-x5"||game.player.clip=="dash-zx"||game.player.clip=="dash-xx")){
                DrawRepeatingBladeEdge(clock,facing);
                return;
            }
            Vector2 position=RenderPlayerPosition,scale;
            int frame;
            if(id=="roll" && game.player.clip=="roll" && clock<.4f) {
                frame=clock<.11f?0:1;
                position.x-=facing*(6+clock*28);
                scale=new Vector2(.36f,.20f);
            } else if(id=="impact-smash" && clock>=.266f/1.1f && clock<.713f/1.1f) {
                frame=clock<.46f?0:1;
                position.x+=facing*25;
                scale=new Vector2(.31f,.28f);
            } else return;

            if(!motionSkillInk)motionSkillInk=WorldSprite("Skill movement ink",effectsRoot,null,43,Vector3.zero);
            DrawSkillInk(motionSkillInk,id,frame,position,facing,scale,InkAlpha(id=="roll"?.65f:.87f),
                         id=="roll"?heroView.sortingOrder-1:43);
        }
    }
}
