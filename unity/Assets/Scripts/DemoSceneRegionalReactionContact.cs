using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace ElswordPixel {
    public sealed partial class DemoScene {
        sealed class RegionalReactionPair { public string down, rise; }
        sealed class RegionalReactionFacing { public bool back; public RegionalReactionFacing() {} }
        [Serializable] sealed class RegionalSupportTrack { public string alias; public int[] insets; }
        [Serializable] sealed class RegionalContactData {
            public string downFront,downBack,riseFront,riseBack;
            public AnimationData[] clips;
            public RegionalSupportTrack[] support;
        }
        sealed class RegionalContactLibrary {
            public RegionalReactionPair front,back;
            public int idleInset;
            public readonly Dictionary<string,int> insets=new Dictionary<string,int>();
        }
        readonly ConditionalWeakTable<Library,RegionalContactLibrary> regionalContactLibraries = new ConditionalWeakTable<Library,RegionalContactLibrary>();
        readonly ConditionalWeakTable<Enemy,RegionalReactionFacing> regionalReactionFacings = new ConditionalWeakTable<Enemy,RegionalReactionFacing>();
        static RegionalReactionPair RegionalPair(Library art,bool back) {
            string suffix=back?"back":"front";
            string down="peita-src-damagedown"+suffix, rise="peita-src-damagestandup"+suffix;
            if(!art.clips.ContainsKey(down))down="down";
            if(!art.clips.ContainsKey(rise))rise=art.clips.ContainsKey("peita-src-damagestandup")?"peita-src-damagestandup":"get-up";
            if(rise=="get-up" && art.clips.TryGetValue(rise,out var fallback) && art.clips.TryGetValue("idle",out var idle) &&
               art.clips.ContainsKey(down) && SameRegionalDrawing(fallback,idle))rise=down;
            return new RegionalReactionPair{down=down,rise=rise};
        }
        RegionalContactLibrary LoadRegionalContacts(Library art) {
            string region=activeDungeonRegion, kind=art.data.id;
            var result=new RegionalContactLibrary { front=RegionalPair(art,false),back=RegionalPair(art,true),idleInset=RegionalIdleBodyInset(region,kind) };
            string relative="regional-reactions/"+region+"/"+kind;
            var asset=Resources.Load<TextAsset>("Pixel/"+relative);
            string json=asset?asset.text:null;
            if(json==null&&!Application.isMobilePlatform){
                string path=Path.Combine(Application.streamingAssetsPath,relative+".json");
                if(File.Exists(path))json=File.ReadAllText(path);
            }
            if(json==null)return result;
            var data=JsonUtility.FromJson<RegionalContactData>(json);
            foreach(var clip in data.clips){
                art.clips.Add(clip.id,clip);art.frames[clip.id]=null;
            }
            result.front=new RegionalReactionPair{down=data.downFront,rise=data.riseFront};
            result.back=new RegionalReactionPair{down=data.downBack,rise=data.riseBack};
            foreach(var track in data.support)for(int i=0;i<track.insets.Length;i++){
                if(track.insets[i]==0)continue;
                result.insets.Add(kind+"/"+track.alias+"/"+i,track.insets[i]);
                if(track.alias=="idle"&&i==0)result.idleInset=Math.Max(result.idleInset,track.insets[i]);
            }
            return result;
        }
        void PrepareRegionalReactionPage(AnimationData clip) {
            // Normal builds load the selected page through the shared catalog.
            // The cached Windows preview keeps newly baked pages in StreamingAssets.
            if(Application.isMobilePlatform||!clip.id.StartsWith("regional-",StringComparison.Ordinal))return;
            string key=clip.texture;
            if(atlasTextures.TryGetValue(key,out var existing)&&existing)return;
            var page=Resources.Load<Texture2D>(key);
            if(!page){
                string path=Path.Combine(Application.streamingAssetsPath,key.Substring("Pixel/".Length)+".png");
                if(!File.Exists(path))throw new FileNotFoundException("Missing regional reaction atlas",path);
                page=new Texture2D(2,2,TextureFormat.RGBA32,false);
                if(!page.LoadImage(File.ReadAllBytes(path),true)){Destroy(page);throw new InvalidDataException(path);}
            }
            page.filterMode=FilterMode.Point;page.wrapMode=TextureWrapMode.Clamp;atlasTextures[key]=page;
        }
        string RegionalReactionAlias(Enemy actor, Library art, string alias) {
            if (actor.kind=="amethyst_attacker" && actor.peitaAttack?.owner!=null) actor=actor.peitaAttack.owner;
            bool down=actor.state==CombatState.Knockdown && (alias=="down"||alias.StartsWith("peita-src-damagedown",StringComparison.Ordinal));
            if(!down && (actor.state!=CombatState.GettingUp||alias!="get-up"))return alias;
            var side=regionalReactionFacings.GetOrCreateValue(actor);
            if(!regionalContactLibraries.TryGetValue(art,out var detail)) {
                detail=LoadRegionalContacts(art);
                regionalContactLibraries.Add(art,detail);
            }
            if(down)side.back=detail.back.down!=detail.front.down &&
                (alias.EndsWith("back",StringComparison.Ordinal) || (alias=="down" &&
                  (actor.hasOriginalHitV45?actor.originalHitBackV45:
                   actor.npcState!=null&&actor.npcState.EndsWith("_BACK",StringComparison.Ordinal))));
            var pair=side.back?detail.back:detail.front;
            string selected=down?pair.down:pair.rise;
            PrepareRegionalReactionPage(art.clips[selected]);
            return selected;
        }
        static bool SameRegionalDrawing(AnimationData a, AnimationData b) {
            if (a.texture != b.texture || a.frames.Length != b.frames.Length) return false;
            for (int i=0; i<a.frames.Length; i++) {
                var x=a.frames[i]; var y=b.frames[i];
                if (x.x!=y.x || x.y!=y.y || x.w!=y.w || x.h!=y.h || x.texture!=y.texture ||
                    x.anchorX!=y.anchorX || x.anchorY!=y.anchorY) return false;
            }
            return true;
        }
        float RegionalReactionClock(Enemy actor, AnimationData clip, float clock) {
            if (actor.kind=="amethyst_attacker" && actor.peitaAttack?.owner!=null) actor=actor.peitaAttack.owner;
            bool downClip=clip.id=="down" || clip.id.StartsWith("peita-src-damagedown",StringComparison.Ordinal) ||
                clip.id.StartsWith("regional-damagedown",StringComparison.Ordinal);
            bool physicalDown = actor.state == CombatState.Knockdown && downClip;
            bool physicalRise = actor.state == CombatState.GettingUp &&
                (clip.id == "get-up" || downClip || clip.id.StartsWith("peita-src-damagestandup", StringComparison.Ordinal) ||
                 clip.id == "peita-src-standupfront" || clip.id == "peita-src-standupback" ||
                 clip.id.StartsWith("regional-",StringComparison.Ordinal));
            if ((!physicalDown && !physicalRise) || !game.TryKnockdownDisplayProgress(actor, out float progress))
                return clock;
            // Present every cell, including the standing endpoint, within the physical state.
            float frame = Mathf.Min(progress * clip.frames.Length, clip.frames.Length - 1);
            if (physicalRise && downClip) frame = clip.frames.Length - 1 - Mathf.Floor(frame);
            return (frame + .0001f) / clip.fps;
        }

        readonly List<Transform> tiltedRegionalBodies = new List<Transform>();
        readonly Dictionary<Sprite,Sprite> regionalSupportCrops = new Dictionary<Sprite,Sprite>();
        void ReleaseRegionalSupportCrops(){
            foreach(var sprite in regionalSupportCrops.Values)if(sprite)DestroyNativeWorldObject(sprite);
            regionalSupportCrops.Clear();
        }
        Sprite CropRegionalSupport(Sprite source,int removed){
            if(regionalSupportCrops.TryGetValue(source,out var cropped)&&cropped)return cropped;
            var rect=source.rect;
            rect.yMin+=removed;
            var pivot=new Vector2(source.pivot.x/rect.width,.5f);
            cropped=Sprite.Create(source.texture,rect,pivot,source.pixelsPerUnit,0,SpriteMeshType.FullRect);
            cropped.name=source.name;
            regionalSupportCrops[source]=cropped;
            return cropped;
        }
        void RestoreRegionalBodyAngles(){
            foreach(var body in tiltedRegionalBodies)if(body)body.localRotation=Quaternion.identity;
            tiltedRegionalBodies.Clear();
        }
        void SeatRegionalReactionBodies() {
            int count = Math.Min(game.enemies.Count, enemyViews.Count);
            for (int i = 0; i < count; i++) {
                var actor = game.enemies[i];
                var renderer = enemyViews[i];
                if (actor.kind=="amethyst_attacker" && actor.peitaAttack?.owner!=null) continue;
                if (!actor.active || actor.dormant || actor.isGate || actor.vy > 0 ||
                    !renderer || !renderer.enabled || renderer.forceRenderingOff || !renderer.sprite ||
                    !game.Grounded(actor)) continue;
                float strength=1;
                bool physical=game.TryKnockdownDisplayProgress(actor,out float progress);
                if(actor.hp<=0){
                    // Some ground deaths reuse the fall itself. Apply the same support
                    // to its visible frames without retiming the fade or other deaths.
                    if(actor.state!=CombatState.Dead || (actor.clip!="peita-src-damagedownfront" &&
                       actor.clip!="peita-src-damagedownback" && actor.clip!="peita-src-damegedownback") ||
                       !libraries.TryGetValue(actor.kind,out var library) ||
                       !library.clips.TryGetValue(actor.clip,out var fall) || fall.duration<=0)continue;
                    physical=true;
                    progress=Mathf.Clamp01(actor.clock/fall.duration);
                    if(!regionalContactLibraries.TryGetValue(library,out _))
                        regionalContactLibraries.Add(library,LoadRegionalContacts(library));
                }else if(!physical) {
                    strength=CrossbowDragonGroundContact(actor);
                    if(strength<=0)continue;
                }
                var sprite = renderer.sprite;
                int inset = RegionalBodyInset(activeDungeonRegion, sprite.name);
                if (inset < 0) continue; // An invisible stage controller has no physical drawing.
                if(!libraries.TryGetValue(actor.kind,out var art))continue;
                regionalContactLibraries.TryGetValue(art,out var detail);
                if(detail!=null&&detail.insets.TryGetValue(sprite.name,out int bodyInset))inset=Math.Max(inset,bodyInset);
                float restingOffset = 0;
                if (actor.state == CombatState.GettingUp && progress > .7f &&
                    art.clips.TryGetValue("idle", out var idle) && idle.frames.Length > 0) {
                    var frame = idle.frames[0];
                    // Restore the original standing registration on the last
                    // third of recovery, including the hover of a lantern.
                    float anchor = frame.hasAnchor ? frame.anchorY : art.data.anchorY;
                    restingOffset = (anchor - frame.h + (detail!=null?detail.idleInset:RegionalIdleBodyInset(activeDungeonRegion, actor.kind))) *
                        Mathf.SmoothStep(0, 1, (progress - .7f) / .3f);
                }
                var point = RenderEnemyPosition(actor);
                var floor = game.Surface(actor.groundLine);
                point.y = floor != null ? floor.Y(Mathf.Clamp(point.x, floor.x1, floor.x2)) : actor.y;
                var ground = actorsRoot.TransformPoint(point);
                if (NativeWorldActive) ground = ProjectNativePoint(ground, actor.nativeDepth);
                float scale = Mathf.Abs(renderer.transform.lossyScale.y) / sprite.pixelsPerUnit;
                float contact = renderer.bounds.min.y + inset * scale;
                var origin=renderer.transform.position;
                var aligned=origin + Vector3.up * ((ground.y + restingOffset * scale - contact)*strength);
                // Only hide pixels below the support. Keep the full drawing for airborne
                // movement and restore it on the next pose selection. Each atlas frame
                // has one fixed inset, so repeated knockdowns share the cropped sprite.
                int removed=inset-1;
                if(physical&&removed>0&&removed<sprite.rect.height&&restingOffset<=0&&actor.kind!="amethyst"){
                    var cropped=CropRegionalSupport(sprite,removed);
                    aligned+=Vector3.up*((removed+cropped.pivot.y-sprite.pivot.y)*scale);
                    renderer.sprite=cropped;
                }
                float angle=0;
                if(physical&&floor!=null&&Mathf.Abs(floor.y2-floor.y1)>=.01f)
                    angle=AlignBodyToSupport(actor,floor,actor.state!=CombatState.GettingUp,progress,ref aligned);
                renderer.transform.position=aligned;
                if(angle!=0){
                    renderer.transform.localRotation=Quaternion.AngleAxis(angle,Vector3.forward);
                    tiltedRegionalBodies.Add(renderer.transform);
                }
                // Cropped hands and torso have different centers but share an animation origin.
                // Apply the same floor correction to both without collapsing the hand offset.
                if(actor.kind=="amethyst"&&actor.peitaAttack?.hands!=null){
                    int index=game.enemies.IndexOf(actor.peitaAttack.hands);
                    if(index>=0&&index<count&&enemyViews[index]){
                        var hands=enemyViews[index].transform;
                        hands.position=aligned+renderer.transform.localRotation*(hands.position-origin);
                        if(angle!=0){
                            hands.localRotation=renderer.transform.localRotation;
                            tiltedRegionalBodies.Add(hands);
                        }
                    }
                }
            }
        }
    }
}
