using UnityEngine;

namespace ElswordPixel {
    public sealed partial class DemoScene {
        // Centers of the chest lamp in the cropped Laser poses. The crouch
        // ends just as the muzzle opens, before the actual sweep starts.
        static Vector2 KingLaserSocket(Enemy king, Vector2 root) {
            float t=king.npcTime;
            float y=t<5.8f?Mathf.Lerp(372,381,Mathf.InverseLerp(4.8f,5.8f,t)):
                t<6?Mathf.Lerp(381,447,Mathf.InverseLerp(5.8f,6,t)):
                t<7.5f?Mathf.Lerp(447,459,Mathf.InverseLerp(6.2f,7.3f,t)):
                Mathf.Lerp(459,417,Mathf.InverseLerp(7.6f,8.3f,t));
            return root+Vector2.up*(y*KingDepthScale);
        }

        void RenderKingLaserCharge(Enemy king, Vector2 root) {
            if(king.npcState!="NASOD_KING_LASER"||king.npcTime>=5.9f)return;
            float power=Mathf.InverseLerp(3.5f,5.9f,king.npcTime);
            if(power<=0)return;
            var socket=KingLaserSocket(king,root);
            for(int i=0;i<12;i++){
                float angle=i*2.4f+king.npcTime;
                var dir=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                float d=Mathf.Repeat(i*.39f-king.npcTime*(1.3f+power*.2f),1);
                var p=socket+dir*(18+72*d);
                KingRay(p,p+dir*(4+power*11),1.6f,C(0xffdd68,power*(1-d)),16);
            }
            KingMuzzle(socket,power,king.npcTime);
        }

        void KingMuzzle(Vector2 socket,float power,float t) {
            float pulse=Mathf.PingPong(t*8,1);
            float size=(90+pulse*15)*KingDepthScale*power;
            KingMark(socket,2*size,2*size,C(0xff6323,.16f),16,45);
            KingMark(socket,1.35f*size,1.35f*size,C(0xff8e18,.45f),16,45);
            KingMark(socket,size,size,C(0xffbf28,.93f),17,45);
            KingMark(socket,.68f*size,.68f*size,C(0xffffb0),18,45);
            KingMark(socket,size*3.3f,3,C(0xfff29b,.9f),18);
            KingMark(socket,3,size*1.9f,C(0xfff7de,.86f),18);
        }

        void RenderKingLaser(NpcEffectInstance fx,Enemy king,Vector2 root) {
            var socket=KingLaserSocket(king,root);
            float t=fx.age;
            bool live=t>=fx.definition.damageFrom&&t<=fx.definition.damageUntil;
            var section=game.KingLaserSweep(fx,t);
            var top=KingLane(section.topX,section.topY);
            var bottom=KingLane(section.bottomX,section.bottomY);
            // The camera follows the hero up the platforms. Keep the brightest
            // part of the plasma front at the tier in view, without retargeting.
            float height=Mathf.Clamp(worldCamera.transform.position.y-20,section.bottomY+38,section.topY);
            var center=KingLane(section.X(height),height);
            var axis=(top-bottom).normalized;
            var side=new Vector2(axis.y,-axis.x);
            const float radius=GameModel.KingLaserSection.Radius;
            float wave=Mathf.PingPong(t*14,1);
            KingMuzzle(socket,1+.18f*wave,king.npcTime);

            if(!live){
                KingRay(socket,center,5,C(0xff6627,.56f),16);
                KingRay(socket,center,1.6f,C(0xffed88),17);
            }else{
                // Travel from the moving chest socket to the play plane.
                // These layers sit behind the player and the active Plant.
                KingRay(socket,center,110+wave*12,C(0xe6381b,.24f),15);
                KingRay(socket,center,85,C(0xff6218,.45f),16);
                KingRay(socket,center,64,C(0xffad20,.74f),16);
                KingRay(socket,center,44,C(0xffdb4c,.83f),17);
                KingRay(socket,center,22,C(0xfff59a,.9f),17);
                KingRay(socket,center,7,C(0xffffdc),18);
                var across=new Vector2(socket.y-center.y,center.x-socket.x).normalized;
                for(int i=0;i<12;i++){
                    float flow=Mathf.Repeat(t*2.2f+i*.37f,1);
                    var offset=across*((i%2==0?1:-1)*(24+(i%4)*9));
                    KingRay(Vector2.Lerp(socket,center,flow)+offset,
                        Vector2.Lerp(socket,center,flow+.15f)+offset,2+i%3,C(0xffeb8c,.8f),17);
                }

                // The beam travels out of the screen. Show its footprint as
                // a pressure front, with hot edges on both sides of Contact.
                KingRay(bottom,top,2*radius,C(0xff5720,.21f),17);
                KingRay(bottom,top,2*radius-16,C(0xff9422,.14f),43);
                KingBurst(center,axis,side,radius,t);
                for(int sign=-1;sign<=1;sign+=2){
                    var cap=sign<0?bottom:top;
                    KingMark(cap,1.42f*radius,1.42f*radius,C(0xff8d27,.24f),17,45);
                    var rim=side*sign*radius;
                    KingRay(bottom+rim,top+rim,3,C(0xffbd4a,.68f),18);
                    for(int i=0;i<8;i++){
                        float fraction=Mathf.Repeat(i*.31f+t*(i%2==0?2.5f:-2.2f),1);
                        var p=Vector2.Lerp(bottom,top,fraction)+sign*side*(radius-24+i%4*8);
                        KingRay(p,p+axis*(12+5*(i%5)),2+i%3,C(0xffed8a,.72f),44);
                    }
                }
            }
            float ahead=live?.21f:0;
            var next=game.KingLaserSweep(fx,t+ahead);
            var floor=game.SurfaceBelow(game.player.x,game.player.y+1);
            if(floor!=null){
                float y=floor.Y(game.player.x);
                if(y<=next.topY+radius){
                    var point=KingLane(next.X(y+21),y);
                    float remaining=live?.6f:Mathf.Clamp01((fx.definition.damageFrom-t)/fx.definition.damageFrom);
                    KingTarget(point,radius,C(0xff7230),remaining);
                }
            }
        }

        void KingBurst(Vector2 center,Vector2 axis,Vector2 side,float radius,float t) {
            float beat=Mathf.PingPong(t*10,1);
            float angle=Mathf.Atan2(side.y,side.x)*Mathf.Rad2Deg;
            // Stepped concentric bands preserve a pixel silhouette at any zoom.
            for(int band=0;band<4;band++){
                float r=radius*(1-band*.21f);
                float h=r*(1.4f+beat*.18f);
                var tint=band==0?C(0xff611b,.56f):band==1?C(0xffac20,.94f):
                    band==2?C(0xffe365):C(0xfffbc0);
                int order=band<2?17:18;
                KingMark(center,2*r,h,tint,order,angle);
                KingMark(center,1.6f*r,1.62f*h,tint,order,angle);
                KingMark(center,.94f*r,2*h,tint,order,angle);
            }
            KingRay(center-axis*56,center+axis*56,10,C(0xffffed),19);
            KingRay(center-side*72,center+side*72,4,C(0xffffba),19);
            for(int i=0;i<14;i++){
                float a=i*2.4f+t*.68f;
                float d=Mathf.Repeat(i*.31f+t*2.7f,1);
                var dir=side*Mathf.Cos(a)+axis*(1.5f*Mathf.Sin(a));
                var p=center+dir*(38+45*d);
                KingRay(p,p+dir*(16+25*d),2+4*(1-d),C(0xffef81,1-d),19);
            }
        }

        void KingRay(Vector2 from,Vector2 to,float width,Color color,int order) {
            var delta=to-from;
            KingMark((from+to)*.5f,delta.magnitude,width,color,order,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
        }
    }
}
