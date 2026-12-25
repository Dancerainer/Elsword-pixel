using UnityEngine;

namespace ElswordPixel {
    public sealed partial class DemoScene {
        // The two gauntlets are separate islands of the supplied Attack2 atlas
        // during contact. Split along the transparent gaps only in those poses.
        // All seven quads use the same live 60 Hz sprite, texture and draw call.
        MeshRenderer kingSlamRenderer;
        Mesh kingSlamMesh;
        bool kingSlamDrawn;
        readonly Vector3[] kingSlamPoints = new Vector3[28];
        readonly Vector2[] kingSlamUV = new Vector2[28];

        float KingImpactOffset() {
            foreach(var e in game.enemies){
                if(e.sourceNPC!="NUI_NASOD_KING"||e.npcState!="NASOD_KING_ATTACK2") continue;
                float t=e.npcTime-3;
                if(t>=0 && t<.21f)
                    return 3.5f*Mathf.Cos(t*79)*Mathf.Pow(1-t/.21f,2);
                break;
            }
            return 0;
        }

        void ReleaseKingSlam(){
            if(kingSlamRenderer)RemoveSceneObject(kingSlamRenderer.gameObject);
            if(kingSlamMesh)Destroy(kingSlamMesh);
            kingSlamMesh=null;
            kingSlamRenderer=null;
            kingSlamDrawn=false;
        }

        MaterialPropertyBlock kingSlamBlock;
        void CreateKingSlam(SpriteRenderer body){
            kingSlamBlock=new MaterialPropertyBlock();
            var go=new GameObject("King gauntlets"){layer=body.gameObject.layer};
            go.transform.SetParent(transform,false);
            kingSlamRenderer=go.AddComponent<MeshRenderer>();
            kingSlamMesh=new Mesh{name="King impact pose"};
            kingSlamMesh.MarkDynamic();
            var indices=new int[42];
            var colors=new Color32[28];
            for(int i=0;i<28;++i)colors[i]=Color.white;
            for(int i=0;i<7;i++){
                int v=i*4,k=i*6;
                indices[k]=v;indices[k+1]=v+2;indices[k+2]=v+1;
                indices[k+3]=v;indices[k+4]=v+3;indices[k+5]=v+2;
            }
            kingSlamMesh.vertices=kingSlamPoints;
            kingSlamMesh.colors32=colors;
            kingSlamMesh.triangles=indices;
            go.AddComponent<MeshFilter>().sharedMesh=kingSlamMesh;
        }

        void RenderKingSlam(Enemy king,SpriteRenderer body,Vector3 root){
            float time=king.npcTime;
            RenderKingTremor(time);
            if(!monsterPixelSelectionsV53.TryGetValue(king,out var sample)||
                sample.motion!="Attack2"||sample.frame<166||sample.frame>246)return;
            // The baked view briefly overlaps the raised forearms and the
            // shoulders. Use the first separated fist pose for the last
            // four ticks of the descent, then resume the impact animation.
            var sprite=sample.frame<170
                ?sample.library.At(sample.motion,170.1f/60f,out _,out _):body.sprite;
            var r=sprite.rect;
            var pivot=sprite.pivot;
            if(pivot.x<146||r.width-pivot.x<146||r.height-pivot.y<90)return;

            if(!kingSlamRenderer)CreateKingSlam(body);
            float advance=Mathf.SmoothStep(0,1,Mathf.InverseLerp(165,170,sample.frame))*
                          Mathf.SmoothStep(0,1,Mathf.InverseLerp(247,222,sample.frame));
            float unit=1/sprite.pixelsPerUnit;
            float size=unit*KingDepthScale;
            var tex=sprite.texture;
            var texel=new Vector2(1f/tex.width,1f/tex.height);
            var origin=r.min+pivot;
            int vertex=0;
            void Point(float x,float y,Vector3 anchor,float scale){
                kingSlamUV[vertex]=Vector2.Scale(origin+new Vector2(x,y),texel);
                kingSlamPoints[vertex++]=anchor+new Vector3(x*scale,y*scale,0);
            }
            void Band(float x1,float x2,float x3,float x4,float y1,float y2,Vector3 anchor,float scale){
                Point(x1,y1,anchor,scale);Point(x2,y1,anchor,scale);
                Point(x3,y2,anchor,scale);Point(x4,y2,anchor,scale);
            }
            float left=-pivot.x,right=r.width-pivot.x,bottom=-pivot.y;
            Band(left,right,right,left,89,r.height-pivot.y,root,size);
            Band(-61,61,61,-61,bottom,66,root,size);
            Band(-61,61,83,-83,66,89,root,size);
            for(int sign=-1;sign<=1;sign+=2){
                // Palm centers are 131 texels either side of the pivot and
                // 55 above it. Project to the same lane as the hit spheres.
                float cx=131*sign,cy=55;
                float nearSize=unit*.78f;
                // The fingertips hit different terraces, not the decorative
                // base of the throne. The wrist hangs below the knuckle row.
                float x=king.x+125*sign*unit;
                var ledge=game.SurfaceBelow(x,king.y+390);
                float support=ledge!=null?ledge.Y(x):king.y+202;
                Vector3 fist=KingLane(x,support+20*nearSize);
                fist.z=root.z;
                var offset=Vector3.Lerp(root,fist-new Vector3(cx*nearSize,cy*nearSize,0),advance);
                float scale=Mathf.Lerp(size,nearSize,advance);
                if(sample.frame<171){
                    float fall=Mathf.InverseLerp(165,170,time*60);
                    var raised=root+new Vector3(89*sign,195,0)*size;
                    var palm=Vector3.Lerp(raised,fist,fall*fall);
                    offset=palm-new Vector3(cx*scale,cy*scale,0);
                }
                float shock=(time-2.82f)*4;
                if(shock>=0 && shock<=1 && Mathf.Abs(fist.x-worldCamera.transform.position.x)<worldCamera.orthographicSize*worldCamera.aspect+100){
                    // Short fans of sparks stay on the platform the palm struck.
                    var at=KingLane(x,support);
                    for(int sideDir=-1;sideDir<=1;sideDir+=2){
                        for(int i=0;i<4;i++){
                            float speed=90+24*i;
                            var spark=at+new Vector2(sideDir*(28+speed*shock),(speed*.6f-90*shock)*shock);
                            KingMark(spark,(1-shock)*24,3,C(0xffbb48,1-shock),42,sideDir*(33-40*shock));
                        }
                    }
                }
                float side=sign<0?left:right;
                Band(side,61*sign,61*sign,side,bottom,66,offset,scale);
                Band(side,61*sign,83*sign,side,66,89,offset,scale);
            }
            kingSlamMesh.vertices=kingSlamPoints;
            kingSlamMesh.uv=kingSlamUV;
            kingSlamMesh.RecalculateBounds();
            kingSlamRenderer.sortingLayerID=body.sortingLayerID;
            kingSlamRenderer.sortingOrder=body.sortingOrder;
            kingSlamRenderer.sharedMaterial=body.sharedMaterial;
            body.GetPropertyBlock(kingSlamBlock);
            kingSlamBlock.SetTexture("_MainTex",tex);

            kingSlamRenderer.SetPropertyBlock(kingSlamBlock);
            var anchor=actorsRoot.TransformPoint(new Vector3(king.x,king.y,0));
            BindProjectedSceneOcclusion(kingSlamRenderer,anchor,king.nativeDepth,null);
            kingSlamDrawn=true;
            body.enabled=false;
        }

        void RenderKingTremor(float time){
            if(time<2.52f||time>3.45f)return;
            var camera=worldCamera.transform.position;
            float radius=worldCamera.orthographicSize*worldCamera.aspect;
            float since=time-3;
            float beat=Mathf.Clamp01(1-Mathf.Abs(since)*2.3f);
            float rise=Mathf.Max(0,since);
            // A single synchronized impact, never a damaging travelling wave.
            // Sample the visible walkway, even if the player dodges in the air.
            var player=game.player;
            var current=game.Surface(player.groundLine)??game.SurfaceBelow(player.x,player.y+1);
            if(current==null)return;
            float tier=current.Y(player.x);
            foreach(var floor in game.CurrentRoom.surfaces){
                if(floor.npcOnly||floor.hamelDisabled||floor.x2<=floor.x1)continue;
                float y=floor.y1;
                if(Mathf.Abs(y-tier)>1||Mathf.Abs(y-camera.y)>worldCamera.orthographicSize+25)continue;
                if(floor.x2<camera.x-radius-60||floor.x1>camera.x+radius+60)continue;
                var a=KingLane(floor.x1,y);var b=KingLane(floor.x2,floor.y2);
                if(b.x<a.x||a.x>camera.x+radius||b.x<camera.x-radius)continue;
                var mid=(a+b)*.5f;
                if(since<0){
                    KingMark(mid,b.x-a.x,2,C(0xff923a,.18f+.45f*beat),17);
                    for(int i=0;i<2;i++){
                        var warning=Vector2.Lerp(a,b,.25f+.5f*i);
                        warning.y+=2+4*(1-beat);
                        KingMark(warning,3+4*beat,2+3*beat,C(0xffac55,beat),18,45);
                    }
                    continue;
                }
                if(rise<.15f)
                    KingMark(mid,b.x-a.x,4*(1-rise/.15f),C(0xffda77,.88f),42);
                if(rise<.16f){
                    var shock=mid+Vector2.up*8;
                    KingMark(shock,b.x-a.x,16,C(0xff8c29,.31f*(1-rise/.16f)),17);
                }
                for(int i=0;i<2;i++){
                    float jitter=Mathf.Repeat(floor.id*.73f+i*.45f,1);
                    var pt=Vector2.Lerp(a,b,.18f+i*.58f);
                    var speed=(i==0?-1:1)*(27+54*jitter);
                    float h=rise*(145+110*jitter-550*rise);
                    if(h<0)continue;
                    pt.x+=speed*rise;pt.y+=h;
                    KingMark(pt,7*beat+1,5*beat+1,C(0x452d36,beat),42,45+speed*rise*4);
                    KingMark(pt+Vector2.up*1.5f,5*beat,3*beat,C(0xffb24a,beat),43,45+speed*rise*4);
                }
            }
        }
    }
}
