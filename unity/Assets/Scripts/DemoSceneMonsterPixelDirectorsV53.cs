using System;
using System.Collections.Generic;
using UnityEngine;

namespace ElswordPixel {
    public sealed partial class DemoScene {
        readonly Dictionary<string,CoreStopWholeEnvelopeV22> monsterPixelStartEnvelopesV53=new Dictionary<string,CoreStopWholeEnvelopeV22>(StringComparer.Ordinal);

        int MonsterPixelFacingV53(MonsterSelectionV53 selected){
            if(selected.facing!=0)return selected.facing;
            var definition=selected.definition;
            return definition.facingPolicy=="fixed"?1:definition.facingPolicy=="carrier"?(selected.carrier.flipX?-1:1):(selected.actor.facing<0?-1:1)*definition.authoredFacing;
        }
        Vector2 MonsterPixelLogicalRootV53(MonsterSelectionV53 selected){
            var definition=selected.definition;
            float rootY=definition.rootOffsetY;
            selected.groundCrop=0;
            var position=RenderEnemyPosition(selected.actor);
            if(definition.contactRootCurves!=null)foreach(var curve in definition.contactRootCurves){
                if(curve.motion!=selected.motion)continue;
                rootY+=curve.y[selected.frame];break;
            }
            var contact=selected.library.groundContact;
            if(contact!=null&&selected.rotationZ==0&&contact.byMotion.TryGetValue(selected.motion,out var motion)&&
                (IsGroundedReaction(selected.actor)||IsGroundedDeathWithFallPose(selected, motion))&&
                selected.library.TryClip(definition.standingMotion,out var standing)){
                // Each cropped whole frame has a two-texel gutter. Compare the bottom of the
                // body mesh, excluding weapons, to the standing sole on the current support.
                float units=definition.scale/selected.sprite.pixelsPerUnit;
                float gap=motion.bodyGap!=null&&selected.frame<motion.bodyGap.Length?motion.bodyGap[selected.frame]:0;
                int inset=motion.supportInset!=null&&selected.frame<motion.supportInset.Length?motion.supportInset[selected.frame]:0;
                if(inset>0){
                    gap+=inset;
                    // Only the below-ground tip of a prone crest, tail or weapon is
                    // occluded. Full atlas frames remain available to airborne actors.
                    selected.groundCrop=Mathf.Max(0,Mathf.RoundToInt(2+gap)-2);
                }
                float standingContact=definition.rootOffsetY+(2+contact.standingGap-standing.frames[0].py)*units;
                // A hovering standing pose has no ground clearance once knocked down.
                rootY=Mathf.Clamp(standingContact,-3*units,0)+(selected.sprite.pivot.y-2-gap)*units;
                var support=game.Surface(selected.actor.groundLine);
                if(support!=null)position.y=support.Y(Mathf.Clamp(position.x,support.x1,support.x2));
                else position.y=selected.actor.y;
            }
            if(selected.actor.sourceNPC=="NUI_MONKEY_BOMB" && game.Grounded(selected.actor) &&
                (selected.motion=="Wait" || selected.motion=="Walk" || selected.motion=="AttackA_Ready" || selected.motion=="AttackA_Fire")){
                // In all four source motions the lowest mesh is the foot. Each
                // frame has two pixels of packing margin. Keep the same two-pixel
                // boot outline below the support as the standing frame.
                rootY+=Mathf.Max(0,selected.sprite.pivot.y-4)*definition.scale/selected.sprite.pixelsPerUnit;
            }
            return position+new Vector2(definition.rootOffsetX*MonsterPixelFacingV53(selected),rootY)*selected.actor.visualScale + Vector2.up * MonsterBurialOffsetV57(selected);
        }

        float AlignProneToSlope(MonsterSelectionV53 pose, ref Vector3 projected){
            var actor=pose.actor;
            var floor=game.Surface(actor.groundLine);
            var catalog=pose.library.groundContact;
            if(floor==null||Mathf.Abs(floor.y2-floor.y1)<.01f||pose.rotationZ!=0||catalog==null||
                !catalog.byMotion.TryGetValue(pose.motion,out var groundMotion)||
                !(IsGroundedReaction(actor)||IsGroundedDeathWithFallPose(pose,groundMotion))||
                !pose.library.TryClip(pose.motion,out var clip)||clip.duration<=0)return 0;
            float phase=Mathf.Clamp01(pose.clock/clip.duration);
            // Both halves of the mouse reaction share a single atlas clip.
            bool falling=groundMotion.down;
            if(groundMotion.riseStart>0){
                falling=phase<groundMotion.riseStart;
                phase=falling?phase/groundMotion.riseStart:(phase-groundMotion.riseStart)/(1-groundMotion.riseStart);
            }
            return AlignBodyToSupport(actor,floor,falling,phase,ref projected);
        }

        float AlignBodyToSupport(Enemy actor,GroundSurface floor,bool falling,float phase,ref Vector3 projected){
            float weight=falling?Mathf.SmoothStep(0,1,phase/.42f):
                1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.14f,.56f,phase));
            if(weight<=0)return 0;

            // Rotate the sprite about its physical support, not its exported
            // pivot. On curved native paths project the local tangent at the
            // same depth as the body before measuring its angle.
            float x=Mathf.Clamp(RenderEnemyPosition(actor).x,floor.x1,floor.x2);
            var contact=actorsRoot.TransformPoint(new Vector3(x,floor.Y(x),0));
            float otherX=x+2<=floor.x2?x+2:Mathf.Max(floor.x1,x-2);
            if(Mathf.Abs(otherX-x)<.001f)otherX=floor.x2;
            var other=actorsRoot.TransformPoint(new Vector3(otherX,floor.Y(otherX),0));
            if(NativeWorldActive){contact=ProjectNativePoint(contact,actor.nativeDepth);other=ProjectNativePoint(other,actor.nativeDepth);}
            float dx=other.x-contact.x;
            if(Mathf.Abs(dx)<.01f)return 0;
            float angle=Mathf.Clamp(Mathf.Atan((other.y-contact.y)/dx)*Mathf.Rad2Deg,-45,45)*weight;
            projected=contact+Quaternion.AngleAxis(angle,Vector3.forward)*(projected-contact);
            return angle;
        }

        bool IsGroundedDeathWithFallPose(MonsterSelectionV53 selected, MonsterGroundMotion motion){
            var actor=selected.actor;
            // Some deaths reuse the knockdown or landing motion. Their existing
            // fade and animation clock still apply after the body reaches a floor.
            return actor.state==CombatState.Dead && actor.active && !actor.dormant && !actor.isGate &&
                actor.vy<=0 && game.Grounded(actor) &&
                (motion.down || selected.motion=="DamageAirDownLanding" || selected.motion=="DamageAirFallLanding");
        }

        MonsterPixelViewV53 RequireMonsterPixelViewV53(MonsterSelectionV53 selected){
            if(!monsterPixelViewsV53.TryGetValue(selected.actor,out var view)){
                view=new MonsterPixelViewV53(selected.carrier,DestroyNativeWorldObject);monsterPixelViewsV53.Add(selected.actor,view);monsterPixelRenderersV53.Add(view.renderer);
            }
            return view;
        }
        bool TryMonsterPixelRendererV53(Enemy actor,out SpriteRenderer renderer){
            renderer=null;if(actor==null||!monsterPixelSelectionsV53.ContainsKey(actor)||!monsterPixelViewsV53.TryGetValue(actor,out var view))return false;
            renderer=view.renderer;return renderer&&renderer.enabled&&renderer.gameObject.activeInHierarchy&&renderer.sprite&&renderer.color.a>0;
        }
        CoreStopWholeEnvelopeV22 MonsterPixelStartEnvelopeV53(MonsterSelectionV53 selected){
            float scale=selected.definition.scale*selected.actor.visualScale;int facing=MonsterPixelFacingV53(selected);
            string key=selected.definition.root+"/"+selected.actor.npcState+"/"+selected.motion+"/"+scale.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+"/"+facing+"/"+selected.rotationZ.ToString("R",System.Globalization.CultureInfo.InvariantCulture);
            if(monsterPixelStartEnvelopesV53.TryGetValue(key,out var envelope))return envelope;
            if(!selected.library.TryClip(selected.motion,out var clip))throw new InvalidOperationException("Missing source START motion "+selected.motion);
            envelope=new CoreStopWholeEnvelopeV22{npc=selected.actor.sourceNPC,state=selected.actor.npcState,motion=selected.motion,phaseCount=clip.frames.Length,wholeKeys=new string[clip.frames.Length],minX=double.PositiveInfinity,minY=double.PositiveInfinity,maxX=double.NegativeInfinity,maxY=double.NegativeInfinity};
            float units=scale/selected.library.data.pixelsPerUnit;var rotation=Quaternion.Euler(0,0,selected.rotationZ);
            for(int i=0;i<clip.frames.Length;i++){
                var frame=clip.frames[i];envelope.wholeKeys[i]="monster-v53/"+selected.actor.kind+"/"+selected.motion+"/"+i;
                foreach(float x in new[]{-frame.px,frame.w-frame.px})foreach(float y in new[]{-frame.py,frame.h-frame.py}){
                    var point=rotation*new Vector3(x*units*facing,y*units,0);
                    envelope.minX=Math.Min(envelope.minX,point.x);envelope.maxX=Math.Max(envelope.maxX,point.x);envelope.minY=Math.Min(envelope.minY,point.y);envelope.maxY=Math.Max(envelope.maxY,point.y);
                }
            }
            monsterPixelStartEnvelopesV53.Add(key,envelope);return envelope;
        }

        // The existing STOP bridge attaches its actual Camera draw witness to
        // this renderer. Prepare it before camera planning, then project the same
        // instance in UpdateMonsterPixelViewsV53. Never acknowledge a model ticket
        // here and never replace the already selected original source clock.
        void PrepareMonsterPixelDirectorFramesV53(){
            if((!coreEntrySessionV21&&!factoryProductSessionR1179)||!actorsRoot)return;
            PrepareMonsterPixelOwnersV53();
            foreach(var pair in monsterPixelSelectionsV53){
                var selected=pair.Value;var actor=pair.Key;
                bool factory=factoryRavenTicketV21!=null&&ReferenceEquals(factoryRavenTicketV21.Actor,actor)&&actor.npcState==factoryRavenTicketV21.InitialState;
                coreFourWholeFramesV21.TryGetValue(actor,out var source);
                if(!factory&&(source==null||source.renderedFrame!=Time.frameCount||source.state!=actor.npcState))continue;
                var view=RequireMonsterPixelViewV53(selected);var logical=MonsterPixelLogicalRootV53(selected);
                view.Apply(selected.sprite,actorsRoot.TransformPoint(new Vector3(logical.x,logical.y,0)),selected.definition.scale*actor.visualScale,MonsterPixelFacingV53(selected),actor.active&&!actor.dormant,selected.rotationZ);
                if(factory){
                    factoryRavenEnvelopeV21=MonsterPixelStartEnvelopeV53(selected);
                    RecordFactoryRavenIntroSelectionV21(actor,view.renderer);
                    if(factoryRavenFramingFrameV35!=null)factoryRavenFramingFrameV35.logicalActorRootV22=new Vector3(logical.x,logical.y,0);
                    ObserveMonsterPixelV53(actor,"Factory/STOP-actual-draw",selected.alias,selected.motion,selected.clock,"director-bound","",selected.frame,selected.page);
                    continue;
                }
                var clip=selected.library.data;var rect=selected.sprite.rect;var pivot=selected.sprite.pivot;
                coreFourWholeFramesV21[actor]=new CoreStopSourceActorFrameV21{
                    actor=actor,root=view.renderer.gameObject,renderers=new Renderer[]{view.renderer},state=source.state,pose=selected.sprite.name,renderedFrame=Time.frameCount,
                    wholeStartEnvelopeV22=source.wholeStartEnvelopeV22==null?null:MonsterPixelStartEnvelopeV53(selected),logicalActorRootV22=new Vector3(logical.x,logical.y,0),
                    wholeKeyV22=selected.sprite.name,signedAnchorXV22=pivot.x/clip.pixelsPerUnit,signedAnchorYV22=(rect.height-pivot.y)/clip.pixelsPerUnit
                };
                ObserveMonsterPixelV53(actor,"Core/STOP-actual-draw",selected.alias,selected.motion,selected.clock,"director-bound","",selected.frame,selected.page);
            }
        }
    }
}
