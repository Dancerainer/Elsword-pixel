using System.Collections.Generic;
using UnityEngine;

namespace ElswordPixel {
    public sealed partial class DemoScene {
        readonly List<SpriteRenderer> alteraAttackMarks=new List<SpriteRenderer>();
        int activeAlteraMarks;
        float attackMarkDepth;

        // Keep these in the same projected space and draw pass as other NPC shots.
        // The reusable sprites also hide cleanly when an attack is interrupted.
        void AlteraMark(Vector2 point,float width,float height,Color color,int order,float angle=0) {
            if(activeAlteraMarks==alteraAttackMarks.Count)
                alteraAttackMarks.Add(WorldSprite("Altera shot",effectsRoot,white,order,Vector3.zero));
            var mark=alteraAttackMarks[activeAlteraMarks++];
            mark.enabled=true;
            mark.sortingOrder=order;
            mark.color=color;
            var tr=mark.transform;
            tr.localPosition=point;
            tr.localRotation=Quaternion.Euler(0,0,angle);
            tr.localScale=new Vector3(.5f*width,.5f*height,1);
            npcEffectDepths[tr]=attackMarkDepth;
        }

        void AlteraBolt(Vector2 p,float radius,Color tint,float phase,bool ice) {
            var halo=tint;halo.a=.35f;
            AlteraMark(p,2.1f*radius,2.1f*radius,halo,42,45);
            AlteraMark(p,1.45f*radius,1.45f*radius,tint,43,45);
            AlteraMark(p,.9f*radius,.9f*radius,Color.white,44,45);
            float pulse=1+.13f*Mathf.Sin(phase*29);
            AlteraMark(p,2.25f*radius*pulse,2,Color.white,45);
            AlteraMark(p,2,radius*(ice?2.8f:1.64f)*pulse,Color.white,45);
        }

        void RenderAlteraAttacks(){
            activeAlteraMarks=0;
            if(game!=null&&NativeWorldActive&&(coreProductSessionR1147||factoryProductSessionR1179||plainProductSessionR1320)){
                var cold=C(0x4ecfff);var gold=C(0xffb527);var fire=C(0xff5029);
                foreach(var fx in game.npcEffects) {
                    if(fx.owner==null||fx.ended||fx.age<0||fx.age>=fx.lifetime)continue;
                    var p=new Vector2(fx.x,fx.y);
                    float time=fx.age;
                    attackMarkDepth=fx.owner.nativeDepth;
                    switch(fx.id) {
                        case "DamageEffect_NASOD_WATCH_ATTACK":
                            var line=game.NpcEffectLines(fx);
                            if(line.Length<6)break;
                            Vector2 a=new Vector2(line[0],line[1]), b=new Vector2(line[3],line[4]);
                            float length=(b-a).magnitude;
                            AlteraMark((a+b)*.5f,length,6,fire,42);
                            AlteraMark((a+b)*.5f,length,2,Color.white,43);
                            AlteraBolt(a,5,gold,time,false);
                            break;
                        case "DamageEffect_NASOD_WATCH_THUNDERBALL_ATTACK":
                            AlteraBolt(p,11,fx.reflected?Color.white:cold,time,true);
                            break;
                        case "MONSTER_RAVEN_MAXIMUM_CANNON":
                        case "MONSTER_RAVEN_MAXIMUM_CANNON_FLY":
                        case "MONSTER_RAVEN_CANNON_BLADE":
                            if(fx.owner.sourceNPC!="NUI_RAVEN_CLONE_B"&&fx.owner.sourceNPC!="NUI_RAVEN_CLONE")break;
                            var center=game.AlteraShotCenter(fx,out float radius);
                            AlteraBolt(center,.77f*radius,fire,time,false);
                            for(int n=0;n<6;n++){
                                float theta=(n*60+time*224)*Mathf.Deg2Rad;
                                var edge=center+new Vector2(Mathf.Cos(theta),Mathf.Sin(theta))*radius*.83f;
                                AlteraMark(edge,Mathf.Max(6,radius*.55f),3,n%2==0?gold:fire,44,theta*Mathf.Rad2Deg+70);
                            }
                            break;
                        case "NASOD_ELEMENT_ICE_FROZENMISSILE":
                            float angle=Mathf.Atan2(fx.dirY,fx.dirX)*Mathf.Rad2Deg;
                            var tail=new Vector2(fx.dirX,fx.dirY);
                            AlteraMark(p-tail*14,40,8,cold,42,angle);
                            AlteraMark(p-tail*12,35,3,Color.white,43,angle);
                            AlteraBolt(p,10,cold,time,true);
                            break;
                        case "DamageEffect_NASOD_ELEMENT_FIRE_SOLO_ATTACK_B":
                            var flame=game.AlteraShotCenter(fx,out float flameRadius);
                            AlteraBolt(flame,flameRadius*.8f,fire,time,false);
                            for(int n=-2;n<=2;n++){
                                float h=flameRadius*(.45f+.23f*Mathf.Sin(time*22+n));
                                AlteraMark(flame+new Vector2(n*flameRadius*.29f,h),7,h,gold,43,n*8);
                            }
                            break;
                        case "NASOD_ELEMENT_ICE_HELLSTONE":
                            for(int n=-2;n<=2;n++){
                                float h=115-Mathf.Abs(n)*25+Mathf.Sin(time*18+n)*8;
                                var pillar=p+new Vector2(n*18,h*.5f);
                                AlteraMark(pillar,15,h,new Color(.08f,.4f,.9f,.64f),42);
                                AlteraMark(pillar,7,h,cold,43);
                                AlteraMark(pillar+Vector2.up*h*.5f,12,12,Color.white,44,45);
                            }
                            break;
                        case "DamageEffect_NASOD_ELEMENT_FIRE_SOLO_SPECIAL_ATTACK_01":
                            float fall=336*(1-time*time/(fx.lifetime*fx.lifetime));
                            var impact=p-Vector2.up*fall;
                            AlteraMark(impact,63,3,fire,42);
                            AlteraMark(impact,59*time/fx.lifetime,2,gold,43);
                            AlteraMark(p+Vector2.up*16,9,39,fire,42);
                            AlteraBolt(p,14,gold,time,false);
                            break;
                        case "DamageEffect_NASOD_ELEMENT_FIRE_SOLO_SPECIAL_ATTACK_EXPLOSION":
                        case "DamageEffect_NASOD_SPRAY_ATTACK_B_EXPLOSION":
                            AlteraBolt(p,fx.id.Contains("SPRAY")?24:45,fire,time,false);
                            break;
                    }
                }
            }
            for(int i=activeAlteraMarks;i<alteraAttackMarks.Count;i++)alteraAttackMarks[i].enabled=false;
        }
    }

    public sealed partial class GameModel {
        internal Vector2 AlteraShotCenter(NpcEffectInstance fx,out float radius){
            if(fx.definition.baseSpheres==null||fx.definition.baseSpheres.Length<4){
                radius=8;
                return new Vector2(fx.x,fx.y);
            }
            NpcEffectSphere(fx,EffectAt(fx.definition,fx.age),0,out float x,out float y,out _,out radius);
            return new Vector2(x,y);
        }
    }
}
