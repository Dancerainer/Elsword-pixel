using System;
using System.Collections.Generic;
using UnityEngine;
namespace ElswordPixel {
    public sealed partial class DemoScene {
        const float SwordRibbonLifetime=.155f;
        const float SwordRibbonEdgeFrames=2;
        bool showCollisionReview;
        Material combatLineMaterial;
        GameObject swordRibbonObject;
        Mesh swordRibbonMesh;
        MeshRenderer swordRibbonRenderer;
        readonly List<LineRenderer> collisionLines=new List<LineRenderer>();
        struct SwordRibbonSample {public Vector3 bladeBase,bladeTip;public float born;public int strip;}
        readonly List<SwordRibbonSample> swordRibbonSamples=new List<SwordRibbonSample>(64);
        readonly List<Vector3> swordRibbonVertices=new List<Vector3>(128);
        readonly List<Color> swordRibbonColors=new List<Color>(128);
        readonly List<Vector2> swordRibbonUV=new List<Vector2>(128);
        readonly List<int> swordRibbonTriangles=new List<int>(384);
        readonly List<float> swordRibbonTimes=new List<float>(64);
        string swordRibbonClip="";
        Vector2 swordRibbonActor;
        float swordRibbonClock,swordRibbonAge,swordRibbonModelTime,swordRibbonPreviousAge;
        int swordRibbonFacing,swordRibbonRoom=-1,swordRibbonStrip,swordRibbonWindow=-1;
        bool swordRibbonObserved;
        RoomDefinition swordRibbonRoomData;
        GameModel lastTrailGame;
        float trailPresentationTime,trailFrameDelta;
        void AdvanceTrailClock(){
            // Both blade layers share the interpolated simulation clock. A slow
            // display frame or a second draw of the same pose must not erase a cut.
            float now=game.elapsed+(previousRoom==game.room?(RenderAlpha-1)/60f:0);
            trailFrameDelta=lastTrailGame==game&&!game.paused&&game.hitstop<=0?
                Mathf.Clamp(now-trailPresentationTime,0,.1f):0;
            lastTrailGame=game;trailPresentationTime=now;
        }
        float ActiveSwordRibbonLifetime {get{return game!=null&&game.IsBladeMaster?.18f:SwordRibbonLifetime;}}
        bool BmSkillSwordTrail(string id){
            if(!game.IsBladeMaster)return false;
            switch(id){
                case "bm-flame-sword":case "bm-fatal-wound":case "bm-cut-tendon":case "bm-shadow-step-thrust":
                case "bm-berserker-blade":case "bm-shockwave-divider":case "bm-shockwave-cutter":
                case "bm-finishing-slash":case "bm-hypersonic-stab":case "bm-sonic-slash":
                case "bm-wolf-hit":case "bm-giga-drive":case "bm-bloody-accel":
                case "bm-extreme-attack":case "bm-extreme-finish":return true;
                default:return false;
            }
        }
        int SwordWindowCount(AnimationData clip){if(BmSkillSwordTrail(clip.id))return 1;var t=game.IsBladeMaster?game.GetActionTiming(clip.id):null;return t!=null?t.hitWindows.Count:clip.hits==null?0:clip.hits.Length;}
        void SwordWindowData(AnimationData clip,int index,out float start,out float end,out bool sword){
            // Special actives deal damage through independent source emitters.
            // Their blade history is visual only and never adds a melee hit box.
            if(BmSkillSwordTrail(clip.id)){start=0;end=clip.duration;sword=true;return;}
            var t=game.IsBladeMaster?game.GetActionTiming(clip.id):null;string[] boxes;bool damage;
            if(t!=null){var h=t.hitWindows[index];start=h.start;end=h.end;damage=h.damageDefined;boxes=h.enabledAttackBoxes;}
            else{var h=clip.hits[index];start=h.start;end=h.end;damage=h.damageDefined;boxes=h.enabledAttackBoxes;}
            sword=damage&&(boxes==null||boxes.Length==0);if(damage&&boxes!=null)foreach(var box in boxes)if(string.Equals(box,"Sword",StringComparison.OrdinalIgnoreCase))sword=true;
        }

        Material CombatMaterial(){
            if(!combatLineMaterial){combatLineMaterial=new Material(Shader.Find("Sprites/Default"));combatLineMaterial.name="Combat ribbon / vertex fade";combatLineMaterial.mainTexture=Texture2D.whiteTexture;}
            return combatLineMaterial;
        }
        LineRenderer CombatLine(string name,float width,Color color){
            var obj=new GameObject(name);obj.transform.SetParent(effectsRoot,false);
            var line=obj.AddComponent<LineRenderer>();line.sharedMaterial=CombatMaterial();line.useWorldSpace=true;
            line.startWidth=line.endWidth=width;line.startColor=line.endColor=color;line.sortingOrder=44;
            line.numCapVertices=0;line.numCornerVertices=0;return line;
        }
        void EnsureSwordRibbon(){
            if(swordRibbonObject)return;
            swordRibbonObject=new GameObject("Sword motion ribbon");swordRibbonObject.transform.SetParent(effectsRoot,false);
            swordRibbonMesh=new Mesh{name="World-space source blade history"};swordRibbonMesh.MarkDynamic();
            swordRibbonObject.AddComponent<MeshFilter>().sharedMesh=swordRibbonMesh;
            swordRibbonRenderer=swordRibbonObject.AddComponent<MeshRenderer>();swordRibbonRenderer.sharedMaterial=CombatMaterial();swordRibbonRenderer.sortingOrder=44;swordRibbonRenderer.enabled=false;
        }
        // An empty enabledAttackBoxes list means the original default Sword box,
        // just as it does in the model. Foot-only and effect-only windows are excluded.
        float SwordWindowPadding(AnimationData clip){
            // Command animation follows through outside its damage frames.
            var timing=game.IsBladeMaster?game.GetActionTiming(clip.id):null;
            return (timing!=null?timing.command!=null:clip.command!=null) && clip.fps>0 ? SwordRibbonEdgeFrames/clip.fps : 0;
        }
        int SwordWindow(AnimationData clip,float clock){
            // The aerial XZ release has an active sword box but no source
            // SLASH_TRACE. Its visible stroke is the detached ShockWave.
            if(clip.id=="bm-dash-air-xz")return -1;
            if(BmSkillSwordTrail(clip.id)){
                if(clock<0||clock>clip.duration)return -1;
                float step=clip.fps>0?1/clip.fps:1f/60;
                if(!BladeGeometry(clip,Mathf.Max(0,clock-step),out var a,out var b)||!BladeGeometry(clip,Mathf.Min(clip.duration,clock+step),out var c,out var d))return -1;
                // Suppress idle/charge jitter while retaining a thrust travelling
                // with the actor and real wrist or blade rotation during a cut.
                return (d-b).sqrMagnitude>=4||(c-a).sqrMagnitude>=4||Vector2.Angle(b-a,d-c)>=6||Mathf.Abs(game.player.vx)>120?0:-1;
            }
            float padding=SwordWindowPadding(clip);
            for(int i=0;i<SwordWindowCount(clip);i++){
                SwordWindowData(clip,i,out float start,out float end,out bool sword);
                if(sword&&clock>=start-padding-.000001f&&clock<=end+padding+.000001f)return i;
            }
            return -1;
        }
        bool BladeGeometry(AnimationData clip,float clock,out Vector2 bladeBase,out Vector2 bladeTip){
            bladeBase=bladeTip=Vector2.zero;if(clip.frames==null||clip.frames.Length==0||clip.fps<=0)return false;
            float local=clip.loop&&clip.duration>0?Mathf.Repeat(clock,clip.duration):Mathf.Max(0,clock);
            float frame=local*clip.fps;int a=Mathf.Clamp(Mathf.FloorToInt(frame),0,clip.frames.Length-1),b=Mathf.Min(a+1,clip.frames.Length-1);float blend=b==a?0:Mathf.Clamp01(frame-a);
            if(clip.loop&&a==clip.frames.Length-1&&clip.frames.Length>1){b=0;float span=clip.duration-a/clip.fps;blend=span>.000001f?Mathf.Clamp01((local-a/clip.fps)/span):0;}
            var first=clip.frames[a].attackGeometry;var second=clip.frames[b].attackGeometry;
            if(first==null||second==null||first.weaponBase==null||first.weaponTip==null||second.weaponBase==null||second.weaponTip==null||first.weaponBase.Length<2||first.weaponTip.Length<2||second.weaponBase.Length<2||second.weaponTip.Length<2)return false;
            bladeBase=Vector2.Lerp(new Vector2(first.weaponBase[0],first.weaponBase[1]),new Vector2(second.weaponBase[0],second.weaponBase[1]),blend);
            Vector2 from=new Vector2(first.weaponTip[0]-first.weaponBase[0],first.weaponTip[1]-first.weaponBase[1]);
            Vector2 to=new Vector2(second.weaponTip[0]-second.weaponBase[0],second.weaponTip[1]-second.weaponBase[1]);
            if(blend<=.00001f)bladeTip=bladeBase+from;
            else if(blend>=.99999f)bladeTip=bladeBase+to;
            else{
                float start=Mathf.Atan2(from.y,from.x)*Mathf.Rad2Deg,end=Mathf.Atan2(to.y,to.x)*Mathf.Rad2Deg;
                float angle=(start+Mathf.DeltaAngle(start,end)*blend)*Mathf.Deg2Rad;
                bladeTip=bladeBase+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*Mathf.Lerp(from.magnitude,to.magnitude,blend);
            }
            return (bladeTip-bladeBase).sqrMagnitude>.0001f;
        }
        void AppendSwordSample(AnimationData clip,float clock,Vector2 actor,int facing,float born){
            int window=SwordWindow(clip,clock);Vector2 bladeBase,bladeTip;
            if(window<0||!BladeGeometry(clip,clock,out bladeBase,out bladeTip)){swordRibbonWindow=-1;return;}
            if(window!=swordRibbonWindow){swordRibbonStrip++;swordRibbonWindow=window;}
            // Store world coordinates now: later actor travel never drags an old cut.
            Vector3 a=actorsRoot.TransformPoint(new Vector3(actor.x+facing*bladeBase.x,actor.y+bladeBase.y,0));
            Vector3 b=actorsRoot.TransformPoint(new Vector3(actor.x+facing*bladeTip.x,actor.y+bladeTip.y,0));
            if(swordRibbonSamples.Count>0){var last=swordRibbonSamples[swordRibbonSamples.Count-1];if(last.strip==swordRibbonStrip&&(last.bladeBase-a).sqrMagnitude<.000001f&&(last.bladeTip-b).sqrMagnitude<.000001f)return;}
            swordRibbonSamples.Add(new SwordRibbonSample{bladeBase=a,bladeTip=b,born=born,strip=swordRibbonStrip});
            if(swordRibbonSamples.Count>128)swordRibbonSamples.RemoveAt(0);
        }
        void CollectBladeSubsteps(AnimationData clip,float from,float to){
            float fps=clip.fps;
            if(fps>0){
                int first=Mathf.FloorToInt(from*fps),end=Mathf.CeilToInt(to*fps);
                for(int frame=first;frame<end;frame++){
                    // Slow poses need one edge. A fast cut can rotate over 100 degrees
                    // in one source frame. Tessellate only that part of the arc.
                    float start=frame/fps,finish=(frame+1)/fps;
                    int steps=1;
                    if(BladeGeometry(clip,start,out var baseA,out var tipA)&&BladeGeometry(clip,finish,out var baseB,out var tipB))
                        steps=Mathf.Max(1,Mathf.CeilToInt(Vector2.Angle(tipA-baseA,tipB-baseB)/16));
                    for(int n=1;n<=steps;n++){
                        float t=Mathf.Lerp(start,finish,(float)n/steps);
                        if(t>from&&t<to)swordRibbonTimes.Add(t);
                    }
                }
            }
            swordRibbonTimes.Add(to);
        }
        void UpdateSwordRibbon(){
            EnsureSwordRibbon();swordRibbonAge+=trailFrameDelta;
            float clock=RenderPlayerClock;Vector2 actor=RenderPlayerPosition;int facing=game.player.facing;
            bool reset=swordRibbonRoom!=game.room||game.CurrentRoom!=swordRibbonRoomData||game.elapsed+.0001f<swordRibbonModelTime
                ||(swordRibbonObserved&&(actor-swordRibbonActor).sqrMagnitude>160*160);
            if(reset){swordRibbonSamples.Clear();swordRibbonObserved=false;swordRibbonWindow=-1;swordRibbonStrip++;}
            for(int i=swordRibbonSamples.Count-1;i>=0;i--)if(swordRibbonAge-swordRibbonSamples[i].born>=ActiveSwordRibbonLifetime)swordRibbonSamples.RemoveAt(i);
            Library library;AnimationData clip=null;
            bool hasClip=libraries.TryGetValue(ActiveHeroArt.id,out library)&&library.clips.TryGetValue(game.player.clip,out clip);
            bool discontinuity=!swordRibbonObserved||game.player.clip!=swordRibbonClip||facing!=swordRibbonFacing||clock+.00001f<swordRibbonClock;
            if(discontinuity){swordRibbonWindow=-1;swordRibbonStrip++;}
            if(!game.paused&&hasClip&&SwordWindowCount(clip)>0){
                // Frozen animation clocks generate no samples, even at 120 Hz rendering.
                if(discontinuity)AppendSwordSample(clip,clock,actor,facing,swordRibbonAge);
                else if(clock>swordRibbonClock+.000001f){
                    swordRibbonTimes.Clear();float from=Mathf.Max(swordRibbonClock,clock-ActiveSwordRibbonLifetime);
                    CollectBladeSubsteps(clip,from,clock);
                    // Retain exact contact edges; a short source window must not
                    // vanish merely because its endpoints fall between 60 Hz ticks.
                    float padding=SwordWindowPadding(clip);
                    for(int h=0;h<SwordWindowCount(clip);h++){
                        SwordWindowData(clip,h,out float start,out float end,out bool sword);if(!sword)continue;start-=padding;end+=padding;
                        if(start>from&&start<clock)swordRibbonTimes.Add(start);
                        if(end>from&&end<clock)swordRibbonTimes.Add(end);
                    }
                    swordRibbonTimes.Sort();float previous=-1;
                    foreach(float sample in swordRibbonTimes){if(sample-previous<.000001f)continue;previous=sample;float u=Mathf.Clamp01((sample-swordRibbonClock)/(clock-swordRibbonClock));AppendSwordSample(clip,sample,Vector2.Lerp(swordRibbonActor,actor,u),facing,Mathf.Lerp(swordRibbonPreviousAge,swordRibbonAge,u));}
                }
            }
            swordRibbonPreviousAge=swordRibbonAge;swordRibbonRoomData=game.CurrentRoom;swordRibbonObserved=true;swordRibbonClip=game.player.clip;swordRibbonClock=clock;swordRibbonActor=actor;swordRibbonFacing=facing;swordRibbonRoom=game.room;swordRibbonModelTime=game.elapsed;
            BuildSwordRibbonMesh();
        }
        void BuildSwordRibbonMesh(){
            swordRibbonVertices.Clear();swordRibbonColors.Clear();swordRibbonUV.Clear();swordRibbonTriangles.Clear();
            for(int i=0;i<swordRibbonSamples.Count;i++){
                var sample=swordRibbonSamples[i];float fade=1-Mathf.Clamp01((swordRibbonAge-sample.born)/ActiveSwordRibbonLifetime);fade*=fade;
                // Leave the fingers clear and keep a thin rim of light along the cutting tip.
                Vector3 hilt=swordRibbonObject.transform.InverseTransformPoint(ProjectNativePoint(sample.bladeBase));
                Vector3 tip=swordRibbonObject.transform.InverseTransformPoint(ProjectNativePoint(sample.bladeTip));
                const int stride=4;
                if(game.IsBladeMaster){
                    swordRibbonVertices.Add(Vector3.Lerp(hilt,tip,.18f));swordRibbonVertices.Add(Vector3.Lerp(hilt,tip,.68f));swordRibbonVertices.Add(Vector3.Lerp(hilt,tip,.88f));swordRibbonVertices.Add(tip);
                    swordRibbonColors.Add(C(0x274e78,.06f*fade));swordRibbonColors.Add(C(0x65bce1,.48f*fade));swordRibbonColors.Add(C(0xc2f5ff,.88f*fade));swordRibbonColors.Add(C(0xffffff,fade));
                    swordRibbonUV.Add(Vector2.zero);swordRibbonUV.Add(Vector2.right*.68f);swordRibbonUV.Add(Vector2.right*.88f);swordRibbonUV.Add(Vector2.right);
                }else{
                    swordRibbonVertices.Add(Vector3.Lerp(hilt,tip,.23f));swordRibbonVertices.Add(Vector3.Lerp(hilt,tip,.67f));swordRibbonVertices.Add(Vector3.Lerp(hilt,tip,.89f));swordRibbonVertices.Add(tip);
                    swordRibbonColors.Add(C(0xc4552c,.04f*fade));swordRibbonColors.Add(C(0xffad52,.44f*fade));swordRibbonColors.Add(C(0xffe8a4,.84f*fade));swordRibbonColors.Add(C(0xfffbe5,fade));
                    swordRibbonUV.Add(Vector2.zero);swordRibbonUV.Add(Vector2.right*.67f);swordRibbonUV.Add(Vector2.right*.89f);swordRibbonUV.Add(Vector2.right);
                }
                if(i>0&&sample.strip==swordRibbonSamples[i-1].strip){
                    int p=(i-1)*stride;
                    for(int band=0;band<stride-1;band++,p++){
                        swordRibbonTriangles.Add(p);swordRibbonTriangles.Add(p+1);swordRibbonTriangles.Add(p+stride);
                        swordRibbonTriangles.Add(p+stride);swordRibbonTriangles.Add(p+1);swordRibbonTriangles.Add(p+stride+1);
                    }
                }
            }
            if(swordRibbonMesh.vertexCount!=0)swordRibbonMesh.Clear();swordRibbonRenderer.enabled=swordRibbonTriangles.Count>0;
            if(!swordRibbonRenderer.enabled)return;
            swordRibbonMesh.SetVertices(swordRibbonVertices);swordRibbonMesh.SetColors(swordRibbonColors);swordRibbonMesh.SetUVs(0,swordRibbonUV);swordRibbonMesh.SetTriangles(swordRibbonTriangles,0);swordRibbonMesh.RecalculateBounds();
        }
        void RenderCombatGeometry(){
            UpdateSwordRibbon();int visible=showCollisionReview?game.ActiveHitBoxes.Count:0;
            while(collisionLines.Count<visible)collisionLines.Add(CombatLine("Active collision volume",.7f,C(0x6bffb7,.9f)));
            for(int i=0;i<collisionLines.Count;i++){
                var line=collisionLines[i];line.enabled=i<visible;if(i>=visible)continue;var box=game.ActiveHitBoxes[i];line.positionCount=5;
                line.SetPosition(0,ProjectNativePoint(new Vector3(box.left,box.bottom,0)));line.SetPosition(1,ProjectNativePoint(new Vector3(box.right,box.bottom,0)));line.SetPosition(2,ProjectNativePoint(new Vector3(box.right,box.top,0)));line.SetPosition(3,ProjectNativePoint(new Vector3(box.left,box.top,0)));line.SetPosition(4,ProjectNativePoint(new Vector3(box.left,box.bottom,0)));
            }
        }
        void OnDestroy(){DisposeHeroExpressions();DisposeTrapArt();DisposeContactClips();DisposeGlassCurtain();DisposeMonsterPixelViewsV53();DisposeCombatFeedback();CancelMobileRoomWarmup();DisposeBendersViewsV36();DisposeBattleControls();DisposeBeastsV45();DisposeSourceReactionInkV45();DisposeBatBPaintV41();DisposeRubenForestPaintV40();try{if(plainProductSessionR1320)DisposePlainProductR1320(false);}finally{
            try{if(battleProductSessionR1325)DisposeBattleProductR1325(false);}
            finally{
            try{if(cargoProductSessionR1288)DisposeCargoProductR1288(false);}
            finally{
            try{if(mine2ProductSessionR1233)DisposeMine2ProductR1233(false);}
            finally{
            try{if(factoryProductSessionR1179)DisposeFactoryProductR1179(false);}
            finally{
            try{if(coreProductSessionR1147)DisposeCoreHardProductR1147(false);}
            finally{
            try{DisposeBelowPlayerCandidateV21(false);}
            finally{
#if UNITY_EDITOR
            DisposeCoreHardControlledEntryV21();
#endif
            ClearCoreKingWholeLibraryV21();
#if UNITY_EDITOR
            DisposeForestPreview();
#endif
            DisposeNativeWorld();
            DisposeNpcSteamVisual();
            DisposeOutskirtsNpcVisual();
            DisposePresentation();if(swordRibbonMesh)Destroy(swordRibbonMesh);if(swordRibbonObject)Destroy(swordRibbonObject);
            foreach(var line in collisionLines)if(line)Destroy(line.gameObject);if(combatLineMaterial)Destroy(combatLineMaterial);
        }
        
            }
        
            }
                    }
        
            }
            }
        }
            }
    }
}
