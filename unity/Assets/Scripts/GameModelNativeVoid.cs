using System;
using System.Collections.Generic;

namespace ElswordPixel {
    public sealed partial class GameModel {
        struct VoidEdge {
            internal float x, passHeight;
            internal int direction;
        }

        readonly List<VoidEdge> nativeVoidEdges=new List<VoidEdge>();
        GroundSurface[] voidSurfaces;
        GroundSurface lastFooting;
        int lastFootingChart;
        float lastFootingX;

        // Include the longest ordinary dash-jump (the mine uses normal gravity)
        // and the extra time gained when the next deck is lower. Deliberate
        // jumpable gaps and drops keep their original traversal rules.
        static float PossibleJumpSpan(float drop) {
            const float horizontal=332, vertical=644, gravity=1120;
            return horizontal*(vertical+(float)Math.Sqrt(vertical*vertical+2*gravity*drop))/gravity;
        }

        void FindVoidEdge(GroundSurface floor,int direction) {
            float edge=direction>0?floor.x2:floor.x1, height=direction>0?floor.y2:floor.y1;
            float outside=edge+direction*.06f;
            if(SurfaceBelow(outside,height+7)!=null)return;

            float passHeight=float.PositiveInfinity;
            foreach(var other in voidSurfaces){
                if(other.npcOnly)continue;
                float far=direction>0?other.x2:other.x1;
                if(direction*(far-outside)<0)continue;
                float near=direction>0?Math.Max(outside,other.x1):Math.Min(outside,other.x2);
                float nearHeight=other.Y(near),farHeight=other.Y(far);
                float lowest=Math.Min(nearHeight,farHeight);
                if(lowest>height+7){
                    // A lower deck can end underneath another floor. A jump
                    // high enough for that floor may still cross this edge.
                    if(direction*(near-edge)<=PossibleJumpSpan(0))passHeight=Math.Min(passHeight,lowest);
                    continue;
                }
                if(nearHeight>height+7)near+=(far-near)*(height+7-nearHeight)/(farHeight-nearHeight);
                if(direction*(near-edge)<=PossibleJumpSpan(Math.Max(0,height-lowest)))return;
            }
            nativeVoidEdges.Add(new VoidEdge{x=edge,direction=direction,passHeight=passHeight});
        }

        // Protect walking actors on the same exposed decks as the player.
        // The mine owns pit kills, and airborne actors and NPC-only roads
        // must still follow their authored routes.
        static bool GuardMonsterFooting(string room) {
            switch(room){
                case "dragon-road-2":
                case "Dungeon_Besma_Air_Ship_Normal-0":
                case "Dungeon_Altera_Battle_Air_Ship_Normal-0":
                case "Dungeon_Altera_Below_Tunnel_Normal-1":
                case "Dungeon_Altera_Plain_Normal-0":
                case "Dungeon_Altera_Plain_Normal-1":return true;
                default:return false;
            }
        }

        // Only the overhanging ends of the two Plain bridges and the Battle
        // Airship deck have no landing below a one-way platform. The same
        // platform can still be descended above its lower deck.
        bool CanDropThroughNativePlatform(Fighter actor) {
            if(CurrentRoom.id!="Dungeon_Altera_Plain_Normal-1"&&CurrentRoom.id!="Dungeon_Altera_Battle_Air_Ship_Normal-0")return true;
            return SurfaceBelow(actor.x,actor.y-NativeWalkStepHeight,false,UsesNpcRoad(actor))!=null;
        }

        // A hit can push a fighter under the lip of a raised bridge. In the
        // Plain, steering while dropping can do the same after the one-way
        // ignore timer clears. A higher jump still finds support on the bridge.
        float ConstrainFallOverVoid(Fighter actor,float target) {
            if(actor.x==target||UsesNpcRoad(actor)||!GuardMonsterFooting(CurrentRoom.id))return target;
            if(SurfaceBelow(target,actor.y+.05f,actor.dropThrough>0)!=null)return target;
            var lower=SurfaceBelow(actor.x,actor.y+.05f,actor.dropThrough>0);
            if(lower==null)return target;
            if(target>actor.x&&target>lower.x2)return Math.Max(actor.x,lower.x2-.025f);
            if(target<actor.x&&target<lower.x1)return Math.Min(actor.x,lower.x1+.025f);
            return target;
        }

        float ConstrainVoidCrossing(Fighter actor,float target) {
            if(target==actor.x)return target;
            if(!ReferenceEquals(voidSurfaces,CurrentRoom.surfaces)){
                voidSurfaces=CurrentRoom.surfaces;nativeVoidEdges.Clear();
                foreach(var s in voidSurfaces){
                    if(s.npcOnly)continue;
                    FindVoidEdge(s,-1);FindVoidEdge(s,1);
                }
            }
            int direction=Math.Sign(target-actor.x);
            for(int i=0;i<nativeVoidEdges.Count;i++){
                var edge=nativeVoidEdges[i];
                if(direction!=edge.direction||direction*(edge.x-actor.x)<0||direction*(target-edge.x)<=0)continue;
                if(actor.y>=edge.passHeight-.02f)continue;
                // A lower parallel deck at the same X, if present, has its own
                // contact and remains usable. The Cargo chart handoff runs
                // before ordinary movement and uses its linked endpoint.
                if(SurfaceBelow(edge.x+direction*.06f,actor.y+.05f,actor.dropThrough>0)!=null)continue;
                target=direction>0?Math.Max(actor.x,edge.x-.025f):Math.Min(actor.x,edge.x+.025f);
            }
            return target;
        }

        void RememberNativeFooting(GroundSurface surface) {
            if(surface.npcOnly||surface.hamelDisabled||IsFallSurface(surface))return;
            lastFooting=surface;lastFootingX=player.x;lastFootingChart=CargoProjectionChartSerialR1479;
        }

        bool SafeXOnSurface(GroundSurface floor,float preferred,out float x) {
            if (floor.npcOnly || floor.hamelDisabled || IsFallSurface(floor)) { x = 0; return false; }
            float low=Math.Max(floor.x1,ConstrainEncounterX(player,NativeClampX(floor.x1)));
            float high=Math.Min(floor.x2,ConstrainEncounterX(player,NativeClampX(floor.x2)));
            if(low>high){x=0;return false;}
            float inset=Math.Min(PlayerHurtboxHalfWidth,(high-low)*.5f);
            x=Clamp(preferred,low+inset,high-inset);return true;
        }

        GroundSurface FindVoidReturn(out float x) {
            x=player.x;
            if(lastFooting!=null&&lastFootingChart==CargoProjectionChartSerialR1479&&SafeXOnSurface(lastFooting,lastFootingX,out x))return lastFooting;
            // A stage transition or an externally applied launch may leave no
            // previous contact. Choose real footing inside the active bounds.
            GroundSurface nearest=null;float distance=float.PositiveInfinity,closestHeight=float.PositiveInfinity;
            foreach(var floor in CurrentRoom.surfaces){
                if(!SafeXOnSurface(floor,player.x,out float candidate))continue;
                float gap=Math.Abs(candidate-player.x),level=Math.Abs(floor.Y(candidate)-CurrentRoom.spawnY);
                if(gap>distance||(gap==distance&&level>=closestHeight))continue;
                nearest=floor;x=candidate;distance=gap;closestHeight=level;
            }
            return nearest;
        }

        void RecoverFromNativeFall(Fighter fighter,bool isPlayer) {
            if(!isPlayer){
                if(fighter.hp<=0)return;
                var encounter=CurrentEncounter;
                ReturnEnemyToFloor((Enemy)fighter,encounter==null?0:encounter.leftX,encounter==null?RoomWidth:encounter.rightX);
                return;
            }
            GroundSurface floor=FindVoidReturn(out float x);
            if(floor==null)return;
            fighter.x=x;
            fighter.y=floor.Y(fighter.x);fighter.groundLine=floor.id;fighter.vy=0;
            fighter.state=CombatState.Normal;
            fighter.vx=0;fighter.dropThrough=0;fighter.knockdownOnLanding=false;
            float before=player.hp;ApplyCombatHealth(player,Math.Max(1,player.hp-40));SpawnResourceDamage(player,before-player.hp);LandPlayer();
        }
    }
}
