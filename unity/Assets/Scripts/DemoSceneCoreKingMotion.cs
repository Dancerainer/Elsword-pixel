using System.Collections.Generic;
using UnityEngine;

namespace ElswordPixel {
    public sealed partial class DemoScene {
        // Preserve the size of the throne independently of its parallax.
        // The two detached gauntlets advance onto the combat plane at contact.
        const float KingDepthScale = .52f;
        readonly List<SpriteRenderer> coreKingSignals = new List<SpriteRenderer>();
        int kingSignalsUsed;
        NpcDefinition coreKingProfile;

        void RenderCoreKingBackdrop(Enemy king, SpriteRenderer body, Vector3 world) {
            var camera = worldCamera.transform.position;
            var throne = ProjectNativePoint(world);
            var root = new Vector3(Mathf.Lerp(camera.x,throne.x,.25f),
                camera.y - 274 - .22f*(camera.y-320),world.z);
            body.transform.position = root;
            body.transform.localScale = Vector3.Scale(body.transform.localScale, new Vector3(KingDepthScale,KingDepthScale,1));
            if(!body.enabled || king.hp<=0)return;

            RenderKingLaserCharge(king,root);
            if(king.npcState=="NASOD_KING_ATTACK2")
                RenderKingSlam(king,body,root);
            if(king.npcState=="NASOD_KING_SPELLATTACK")
                RenderKingSpell(king,root);
            else if(coreKingProfile!=null)
                foreach(var state in coreKingProfile.states)
                    if(state.id==king.npcState){
                        RenderKingMelee(king,state);
                        break;
                    }
            foreach(var fx in game.npcEffects){
                if(fx.owner!=king||fx.ended)continue;
                if(fx.id=="NASOD_KING_LASER")RenderKingLaser(fx,king,root);
                if(fx.id=="NASOD_KING_GUIDED_MISSILE"&&fx.age<.21f){
                    var nozzle=(Vector2)root+KingDepthScale*new Vector2(fx.x-king.x,fx.y-king.y);
                    float length=1-fx.age/.21f;
                    KingMark(nozzle,10*length,16*length,C(0xff8327),16,45);
                    KingMark(nozzle+Vector2.up*5,3,24*length,C(0xfff9bc),17);
                }
            }
        }

        Vector2 KingLane(float x,float y) {
            return ProjectNativePoint(actorsRoot.TransformPoint(new Vector3(x,y,0)));
        }

        bool CoreKingMissileInLane(NpcEffectInstance fx) {
            // Missiles retain their launcher's depth even after entering the
            // player's 2D hit plane. Keep both the projectile and plume aligned.
            return fx.id=="NASOD_KING_GUIDED_MISSILE"&&coreProductSessionR1147&&
                   game.SimpleDangerIntroductions&&NativeWorldActive;
        }

        // Each fist has its own half of the source sphere list. Preview the
        // next contact on a real platform using the same 60 Hz attack poses.
        void RenderKingMelee(Enemy king,NpcStateDefinition state) {
            if(state.hits.Length==0||state.samples.Length==0)return;
            // There are overlapping platforms under a single fist. Select
            // the hero's tier instead of the highest platform below the wrist.
            var floor=game.SurfaceBelow(game.player.x,game.player.y+1);
            if(floor==null)return;
            float y=floor.Y(game.player.x);
            const float lead=.42f;
            for(int hand=0;hand<2;hand++){
                bool drawn=false;
                foreach(var hit in state.hits){
                    if(hit.nextDamageCallbackPending||hit.end<king.npcTime||hit.start>king.npcTime+lead)continue;
                    int start=Mathf.RoundToInt(Mathf.Max(hit.start,king.npcTime)*60);
                    int end=Mathf.Min(state.samples.Length-1,Mathf.RoundToInt(Mathf.Min(hit.end,king.npcTime+lead)*60));
                    for(int i=start;i<=end;i++){
                        var spheres=state.samples[i].spheres;
                        int stride=spheres.Length/2;
                        if(stride<4||stride%4!=0)continue;
                        int first=hand*stride;
                        float left=float.PositiveInfinity,right=float.NegativeInfinity;
                        for(int j=first;j<first+stride;j+=4){
                            float cy=king.y+spheres[j+1],radius=spheres[j+3];
                            float dy=cy-Mathf.Clamp(cy,y,y+42);
                            if(Mathf.Abs(dy)>radius)continue;
                            float dx=Mathf.Sqrt(radius*radius-dy*dy);
                            left=Mathf.Min(left,king.x+spheres[j]-dx);
                            right=Mathf.Max(right,king.x+spheres[j]+dx);
                        }
                        if(right<=left)continue;
                        // Clip to actual walkable spans, including neighbouring
                        // coplanar segments that share this floor.
                        float min=float.PositiveInfinity,max=float.NegativeInfinity;
                        foreach(var surface in game.CurrentRoom.surfaces){
                            if(surface.npcOnly||surface.hamelDisabled||surface.x2<left||surface.x1>right)continue;
                            if(Mathf.Abs(surface.y1-y)>1||Mathf.Abs(surface.y2-y)>1)continue;
                            min=Mathf.Min(min,Mathf.Max(left,surface.x1));
                            max=Mathf.Max(max,Mathf.Min(right,surface.x2));
                        }
                        if(max-min<4)continue;
                        var lane=KingLane((min+max)*.5f,y);
                        if(Mathf.Abs(lane.x-worldCamera.transform.position.x)>worldCamera.orthographicSize*worldCamera.aspect+(max-min)*.5f)continue;
                        float remaining=Mathf.Clamp01((i/60f-king.npcTime)/lead);
                        KingTarget(lane,(max-min)*.5f,C(0xff6330),remaining);
                        if(remaining<.05f)KingMark(lane+Vector2.up*6,max-min,15,C(0xff8328,.27f),44);
                        drawn=true;
                        break;
                    }
                    if(drawn)break;
                }
            }
        }

        void RenderKingSpell(Enemy king, Vector2 root) {
            float t=king.npcTime;
            if(t<2.03f||t>6.04f)return;
            int element=game.CoreHardCallbackUserIntV21(king,2);
            if(element<1||element>4)return;
            var tint=element==1?C(0xff5327):element==2?C(0x40deff):element==3?C(0xffba53):C(0xbe8dff);
            float radius=element==1?22:element==2?18:element==3?36:14;
            float charge=Mathf.InverseLerp(2.03f,4.43f,t);
            float fade=Mathf.InverseLerp(6.04f,5.64f,t);
            var focus=root+Vector2.up*(KingDepthScale*Mathf.Lerp(490,585,Mathf.SmoothStep(0,1,Mathf.InverseLerp(4.8f,5.7f,t))));
            // The hands converge, then three pulses accompany the releases.
            float pulse=t<4.43f?charge:1-Mathf.Repeat(t-4.43f,.6f)/.6f;
            float size=(5+charge*6+pulse*6)*fade;
            for(int i=0;i<8;i++){
                float angle=i*Mathf.PI*.25f+t*1.9f;
                float distance=(size+Mathf.Repeat(i*.37f-t*1.2f,1)*Mathf.Lerp(76,24,charge))*fade;
                var dot=focus+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle)*.65f)*distance;
                KingMark(dot,3*fade,3*fade,tint,16,45);
            }
            KingMark(focus,size*1.6f,size*1.6f,new Color(tint.r,tint.g,tint.b,.42f),16,45);
            KingMark(focus,size,size,tint,17,45);
            KingMark(focus,size*.55f,size*.55f,Color.white,18,45);
            KingMark(focus,size*2.8f,1.4f*fade,Color.white,18);
            for(int i=0;i<game.CoreKingWarningCount;i++){
                if(!game.TryGetCoreKingWarning(i,out float x,out float y,out float seconds))continue;
                var lane=KingLane(x,y);
                KingTarget(lane,radius,tint,Mathf.Clamp01(seconds*2));
            }
        }

        void KingTarget(Vector2 point, float radius, Color tint, float remaining) {
            var dark=C(0x26172e,.9f);
            var edge=Color.Lerp(tint,Color.white,.7f*(1-remaining));
            point.y+=2;
            KingMark(point,2*radius+3,5,dark,45);
            KingMark(point,2*radius,3,tint,46);
            KingMark(point,2*radius*(1-remaining),1,Color.white,47);
            for(int sign=-1;sign<=1;sign+=2){
                var side=point+new Vector2(radius*sign,3);
                KingMark(side,3,8,edge,47);
                var arrow=point+new Vector2(3*sign,10+remaining*14);
                KingMark(arrow,11,5,dark,46,45*sign);
                KingMark(arrow,9,3,edge,47,45*sign);
            }
        }

        void KingMark(Vector2 point,float width,float height,Color color,int order,float angle=0) {
            if(kingSignalsUsed==coreKingSignals.Count)
                coreKingSignals.Add(WorldSprite("King attack cue",transform,white,order,Vector3.zero));
            var mark=coreKingSignals[kingSignalsUsed++];
            mark.enabled=true;
            mark.sortingOrder=order;
            mark.color=color;
            mark.transform.position=point;
            mark.transform.localRotation=Quaternion.Euler(0,0,angle);
            mark.transform.localScale=new Vector3(width*.5f,height*.5f,1);
        }

        void FinishCoreKingSignals() {
            if(kingSlamRenderer)kingSlamRenderer.enabled=kingSlamDrawn;
            kingSlamDrawn=false;
            for(int i=kingSignalsUsed;i<coreKingSignals.Count;i++)coreKingSignals[i].enabled=false;
            kingSignalsUsed=0;
        }

        void ReleaseCoreKingSignals() {
            ReleaseKingSlam();
            foreach(var mark in coreKingSignals)if(mark)RemoveSceneObject(mark.gameObject);
            coreKingSignals.Clear();
            kingSignalsUsed=0;
            coreKingProfile=null;
        }
    }
}
