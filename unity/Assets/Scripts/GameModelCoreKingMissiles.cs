using System;

namespace ElswordPixel {
    public sealed partial class GameModel {
        // Both launchers point out of the background. At yaw 90 the missile
        // initially comes straight out of depth, rising only by its pitch.
        // Keep a unit heading for the sprite and hit helpers, and project
        // the original velocity onto the lane separately.
        static float ProjectKingLaunch(float yawDegrees,ref float pitchDegrees) {
            double pitch=pitchDegrees*Math.PI/180;
            double x=Math.Cos(yawDegrees*Math.PI/180)*Math.Cos(pitch);
            double y=Math.Sin(pitch);
            pitchDegrees=(float)(Math.Atan2(y,x)*180/Math.PI);
            return (float)Math.Sqrt(x*x+y*y);
        }

        void SteerKingMissile(NpcEffectInstance fx,CoreHardCasterRuntimeV21 flight,float dt) {
            float dx=player.x-fx.x,dy=player.y+21-fx.y;
            float distance=(float)Math.Sqrt(dx*dx+dy*dy);
            if(distance<.0001f)return;
            float tx=dx/distance,ty=dy/distance;
            float x=fx.dirX*flight.planarSpeed,y=fx.dirY*flight.planarSpeed;

            // SetLockOn steers toward the moving player at CURVE_SPEED 3.
            // The target is on the gameplay plane. Its depth component is
            // zero, so the 3D dot product and interpolation need only X/Y.
            double turn=3*dt,angle=Math.Acos(Clamp(x*tx+y*ty,-1,1));
            if(angle<=turn){
                fx.dirX=tx;fx.dirY=ty;flight.planarSpeed=1;
                return;
            }
            if(Math.PI-angle<.001){
                // Choose a stable side when a dodging player passes directly behind.
                double heading=Math.Atan2(y,x)+(x*ty-y*tx<0?-turn:turn);
                fx.dirX=(float)Math.Cos(heading);fx.dirY=(float)Math.Sin(heading);
                flight.planarSpeed=1;
                return;
            }
            double inv=1/Math.Sin(angle);
            double a=Math.Sin(angle-turn)*inv,b=Math.Sin(turn)*inv;
            float vx=(float)(a*x+b*tx),vy=(float)(a*y+b*ty);
            float length=(float)Math.Sqrt(vx*vx+vy*vy);
            flight.planarSpeed=Math.Min(1,length);
            if(length>.00001f){fx.dirX=vx/length;fx.dirY=vy/length;}
        }
    }
}
