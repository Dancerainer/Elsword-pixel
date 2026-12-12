using System;
using UnityEngine;

namespace ElswordPixel {
    public sealed partial class DemoScene {
        // Rows are hand-keyed pixel animations from paint_bm_skill_ink.py.
        enum BmSkillInk { Sweep, Rush, Cut, HyperCut, ExtraCuts, Ready, Dive, Cross, Hit, FlameCut, Hearth, Explosion, Extreme, Finale, Drive, Cannon }
        const int BmSkillInkFrames=8;
        Sprite[,] bmSkillInk;

        void EnsureBladeMasterSkillInk(){
            if(bmSkillInk!=null)return;
            var atlas=AtlasTexture(BladeMasterResourceRoot+"effects/skill-ink");
            if(!atlas||atlas.width!=1024||atlas.height!=1024)throw new InvalidOperationException("Missing BM painted skill atlas.");
            atlas.filterMode=FilterMode.Point;
            var sprites=new Sprite[(int)BmSkillInk.Cannon+1,BmSkillInkFrames];
            for(int row=0;row<sprites.GetLength(0);row++)for(int frame=0;frame<BmSkillInkFrames;frame++){
                var rect=new Rect(frame*128,atlas.height-(row+1)*64,128,64);
                var sprite=Sprite.Create(atlas,rect,new Vector2(.5f,.5f),1,0,SpriteMeshType.FullRect);
                sprite.name="BM ink/"+(BmSkillInk)row+"/"+frame;
                sprites[row,frame]=sprite;
            }
            bmSkillInk=sprites;
        }
        void DisposeBladeMasterSkillInk(){
            if(bmSkillInk==null)return;
            foreach(var sprite in bmSkillInk)if(sprite)Destroy(sprite);
            bmSkillInk=null;
        }
        void DrawBmSkillInk(EffectView view,int slot,BmSkillInk ink,float phase,Vector2 world,int facing,int order,float scale=1,float angle=0,float opacity=1){
            int frame=Mathf.Min(BmSkillInkFrames-1,(int)(Mathf.Clamp01(phase)*BmSkillInkFrames));
            MinorPart(view,slot,bmSkillInk[(int)ink,frame],world,Vector2.one*scale,C(0xffffff,opacity),facing,angle,order);
        }
        void DrawBmDashInk(EffectView view,Effect e,Vector2 center,int facing,int front,float age){
            bool hyper=e.type=="bm-hypersonic-stab";
            float phase=age/e.lifetime;
            if(e.phase==21){
                DrawBmSkillInk(view,0,BmSkillInk.Ready,phase*.78f,center+new Vector2(-facing*9,3),facing,front,.73f);
            }else if(e.phase==20){
                if(hyper)DrawBmSkillInk(view,0,BmSkillInk.Rush,phase,center,facing,front,1.30f);
                else DrawBmSkillInk(view,0,BmSkillInk.Sweep,phase,center+Vector2.up*10,facing,front,1.10f);
            }else{
                // Model contacts carry their own impact position, receipt count and
                // pulse index. The six/ten ink flashes are never animation guesses.
                float angle=(((e.phase*41+18)%83)-28)*facing;
                DrawBmSkillInk(view,0,hyper?BmSkillInk.HyperCut:BmSkillInk.Cut,phase,center,facing,front+1,hyper?.84f:.67f,angle);
                if(e.amount>2)DrawBmSkillInk(view,1,BmSkillInk.ExtraCuts,phase,center,facing,front,.71f,angle,.85f);
            }
        }
    }
}
