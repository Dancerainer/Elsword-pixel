using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ElswordPixel {
    // Each port has a closed cannon cover and an eye that is hidden at rest.
    // The opaque shell has no cutouts, so the cover must sit in front of it.
    // Exposed eyes take priority until their cannon starts opening.
    internal static class FortPixelLayerV54 {
        internal static bool TryOrder(string npc,string kind,string motion,out int order){
            order=-1;
            string expected;
            bool cannonOpen=motion=="Open"||motion=="Attack"||motion=="Close";
            switch(kind){
                case "cannon-fort-parasite-bottom-eye":expected="NUI_CANNON_FORT_PARASITE_BOTTOM_EYE";order=4;break;
                case "cannon-fort-parasite-bottom-cannon":expected="NUI_CANNON_FORT_PARASITE_BOTTOM_CANNON";order=cannonOpen?6:2;break;
                case "cannon-fort-parasite-top-eye":expected="NUI_CANNON_FORT_PARASITE_TOP_EYE";order=5;break;
                case "cannon-fort-parasite-top-cannon":expected="NUI_CANNON_FORT_PARASITE_TOP_CANNON";order=cannonOpen?7:3;break;
                case "cannon-fort-parasite-body":expected="NUI_CANNON_FORT_PARASITE_BODY";order=1;break;
                case "cannon-fort-parasite-body-shell":expected="NUI_CANNON_FORT_PARASITE_BODY_SHELL";order=-3;break;
                case "cannon-fort-parasite-body-armor":expected="NUI_CANNON_FORT_PARASITE_BODY_ARMOR";order=8;break;
                default:return false;
            }
            if(!String.Equals(npc,expected,StringComparison.Ordinal)){order=-1;return false;}
            return true;
        }
    }
    public sealed partial class DemoScene {
        sealed class FortPort {
            public SpriteRenderer socket,upper,lower,device;
            public MonsterSelectionV53 pose;
            public void BeginFrame(){device=null;pose=null;}
            public void Select(MonsterSelectionV53 candidate,SpriteRenderer view){
                // The two clips have the same doors. Only the exposed mechanism
                // may drive them when a waiting cannon and an eye overlap.
                view.forceRenderingOff=true;
                if(view.enabled&&candidate.actor.hp>0&&(!device||view.sortingOrder>device.sortingOrder)){
                    pose=candidate;device=view;
                }
            }
        }
        readonly FortPort fortTop=new FortPort(),fortBottom=new FortPort();
        readonly Dictionary<Sprite,Sprite> fortApertures=new Dictionary<Sprite,Sprite>();
        Sprite fortSocket,fortVent,fortLidTop,fortLidBottom;
        SpriteRenderer fortArmorVent;
        // The two socket recesses belong to the shell. They remain empty when
        // a cannon breaks, even if its eye has not opened for a laser yet.
        static Sprite FortTrimSprite(string name,int width,int height,Func<int,int,uint> paint){
            var texture=new Texture2D(width,height,TextureFormat.RGBA32,false){name=name,filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            var ink=new Color32[width*height];
            for(int y=0;y<height;y++)for(int x=0;x<width;x++){
                uint col=paint(x-width/2,y-height/2);
                if(col!=0)ink[y*width+x]=C(col);
            }
            texture.SetPixels32(ink);texture.Apply(false,true);
            return Sprite.Create(texture,new Rect(0,0,width,height),new Vector2(.5f,.5f),.5f,0,SpriteMeshType.FullRect);
        }
        static uint FortSocketPixel(int x,int y){
            int ax=Math.Abs(x)*3/2,ay=Math.Abs(y);
            int r=Math.Max(Math.Max(ax,ay),(ax+ay)*7/10);
            if(r>25)return 0;
            if(r==25||r==20)return 0x1b0c1a;
            if(r==24)return y>0?0xd1a960u:0x58372au;
            if(r>20){
                if(ax<=1||ay<=1)return 0x372023;
                if(ax>=15&&ax<=17&&ay>=15&&ay<=17)return y==17||y==-15?0xffdb8du:0x351927u;
                return y>0?0x91623eu:0x704633u;
            }
            if(r>16)return y<0?0x684234u:0x321c24u;
            return r<13?0x0e0b17u:0x22121du;
        }
        // Two beveled shutters. +X points out of the tower, toward the player.
        static uint FortLidPixel(int x,int h,bool top){
            int width=h<12?11-h/5:9-(h-11)*7/8;
            int edge=width-Math.Abs(x);
            if(edge<0)return 0;
            if(edge==0||h==19||h==0)return 0x1b101b;
            if(x<=-width+3)return edge==1?0x624331u:0x342129u;
            if(h==1)return top?0x42262au:0xd4a962u;
            if(edge==1||h==18)return top?0xf4d593u:0x94673eu;
            if(h>=3&&h<=8&&Math.Abs(x-1)<=h-3){
                if(h==8||Math.Abs(x-1)==h-3)return 0x452326;
                return h==7||x>1?0xffe07du:0xee9723u;
            }
            if(h==2)return top?0x976442u:0x68402du;
            if(edge==2||h>=16)return top?0xb48a57u:0x634232u;
            if(h==10&&Math.Abs(x-1)==5)return top?0xffdf99u:0xd6ac6cu;
            if(h==9&&Math.Abs(x-1)==5)return 0x372124;
            if(x< -3)return top?0x5a4232u:0x493029u;
            if(h>=12||x>5)return top?0x987951u:0x58412fu;
            return top?0x796040u:0x664c34u;
        }
        static uint FortVentPixel(int x,int y){
            int ax=Math.Abs(x),ay=Math.Abs(y);
            if(ax+ay>44)return 0;
            if(ax+ay>=43||ax>=22||ay>=25)return 0x1b0c1a;
            if(ax+ay>=41||ax>=20||ay>=23)return y>x?0xd4bb83u:0x5b3b29u;
            if(ax>=15&&ay>=17)return ay==19&&ax==17?0xffdc81u:0x533924u;
            if(ax>14||ay>17)return y>0?0x92785bu:0x70553du;
            if(ax>12||ay>15)return 0x1b0c1a;
            int row=(y+15)%6;
            return row==4?0xb09363u:row==3?0x704633u:row==2?0x3c2724u:0x19121cu;
        }
        void PlaceFortTrim(ref SpriteRenderer trim,SpriteRenderer owner,Sprite sprite,int order,float x,float y){
            if(!trim || trim.transform.parent!=owner.transform){
                var node=new GameObject(sprite.texture.name){layer=owner.gameObject.layer};
                node.transform.SetParent(owner.transform,false);
                trim=node.AddComponent<SpriteRenderer>();trim.sprite=sprite;
                trim.sortingOrder=order;
            }
            // Projection restores child transforms before the next draw.
            trim.transform.localPosition=new Vector3(x,y,0);
            trim.enabled=owner.enabled;trim.color=owner.color;trim.sortingLayerID=owner.sortingLayerID;
            // Match the carrier's depth and hit flash without tinting the recess as armor.
            trim.sharedMaterial=owner.sharedMaterial;
            if(armorProperties==null)return;
            owner.GetPropertyBlock(armorProperties);
            armorProperties.SetTexture("_MainTex",sprite.texture);
            armorProperties.SetVector("_MainTex_TexelSize",new Vector4(1f/sprite.texture.width,1f/sprite.texture.height,sprite.texture.width,sprite.texture.height));
            armorProperties.SetFloat("_Outline",0);trim.SetPropertyBlock(armorProperties);
        }
        // Source clips include the entire rear assembly. Keep their moving
        // barrel / eye inside the opening, without modifying the shared atlas.
        Sprite FortAperture(MonsterSelectionV53 pose,bool bottom,float gap,Vector2 hinge){
            var source=pose.sprite;
            if(fortApertures.TryGetValue(source,out var window))return window;
            var rect=source.rect;var pivot=source.pivot;
            window=Sprite.Create(source.texture,rect,new Vector2(pivot.x/rect.width,pivot.y/rect.height),source.pixelsPerUnit,0,SpriteMeshType.FullRect);
            window.name=source.name+" aperture";
            float left=pivot.x+(hinge.x-15)*source.pixelsPerUnit;
            float half=Mathf.Max(1,gap-5)*source.pixelsPerUnit;
            Vector2 Corner(float x,float y){
                float center=pivot.y+hinge.y*source.pixelsPerUnit;
                if(bottom)center+=(x-pivot.x-hinge.x*source.pixelsPerUnit)*.29f;
                return new Vector2(x,Mathf.Clamp(center+y,0,rect.height));
            }
            // Beyond the lip, preserve the rounded outer contour of the eye.
            float lip=pivot.x+(hinge.x+22)*source.pixelsPerUnit;
            float tip=Mathf.Min(rect.width,lip+8*source.pixelsPerUnit);
            float outer=gap>=25?36*source.pixelsPerUnit:half;
            window.OverrideGeometry(new[]{
                Corner(left,-half),Corner(left,half),Corner(lip,half),Corner(lip,-half),
                Corner(tip,outer),Corner(tip,-outer),Corner(rect.width,outer),Corner(rect.width,-outer)
            },new ushort[]{0,1,2,0,2,3,3,2,4,3,4,5,5,4,6,5,6,7});
            fortApertures.Add(source,window);
            return window;
        }
        static float FortLidTravel(MonsterSelectionV53 pose){
            // First the covers part, then the mechanism advances. On the way
            // back the assembly retracts before the two covers meet.
            int f=pose.frame;
            switch(pose.motion){
                // The baked 60 Hz clips hold the closed pose for ten frames.
                case "Open":return Mathf.Lerp(0,30,(f-10)/4f);
                case "Attack":return 30;
                case "Close":return f<=20?Mathf.Lerp(30,25,f/20f):Mathf.Lerp(25,0,(f-20)/5f);
                default:return 0;
            }
        }
        void DrawFortPort(FortPort port,bool bottom){
            var socket=port.socket;
            if(!socket)return;
            if(!socket.enabled||!port.device){
                if(port.upper)port.upper.enabled=false;
                if(port.lower)port.lower.enabled=false;
                return;
            }
            if(!fortLidTop){
                fortLidTop=FortTrimSprite("Fort top shutter",25,20,(x,y)=>FortLidPixel(x,y+10,true));
                fortLidBottom=FortTrimSprite("Fort bottom shutter",25,20,(x,y)=>FortLidPixel(x,9-y,false));
            }
            var pose=port.pose;var device=port.device;
            float travel=Mathf.Round(FortLidTravel(pose));
            PlaceFortTrim(ref port.upper,socket,fortLidTop,10,2,20+travel);
            PlaceFortTrim(ref port.lower,socket,fortLidBottom,10,2,-20-travel);
            port.upper.color=port.lower.color=device.color;
            if(NativeWorldActive){
                var actor=pose.actor;var root=actorsRoot.TransformPoint(new Vector3(actor.x,actor.y,0));
                BindProjectedSceneOcclusion(port.upper,root,actor.nativeDepth,null);
                BindProjectedSceneOcclusion(port.lower,root,actor.nativeDepth,null);
            }
            if(travel==0)return;
            var hinge=bottom?new Vector2(56.5f,66):new Vector2(41.6f,44);
            device.sprite=FortAperture(pose,bottom,travel,hinge);
            // The laser eyes lower toward the playable ledges as they extend.
            // Rotate about the socket, never about the shared ground pivot.
            if(pose.actor.sourceKeyCode==1||pose.actor.sourceKeyCode==3){
                float reach=pose.motion=="Open"?Mathf.InverseLerp(14,31,pose.frame):
                            pose.motion=="Close"?Mathf.InverseLerp(17,0,pose.frame):1;
                device.transform.localRotation=Quaternion.Euler(0,0,(bottom?51:46)*reach);
                if(!bottom){
                    var scale=device.transform.localScale;
                    scale.x*=1+.34f*reach;
                    device.transform.localScale=scale;
                }
            }
            device.transform.position=socket.transform.position-device.transform.TransformVector(hinge);
            device.forceRenderingOff=false;
            if(armorProperties==null)return;
            device.GetPropertyBlock(armorProperties);
            armorProperties.SetFloat("_Outline",0);
            device.SetPropertyBlock(armorProperties);
        }
        void UpdateFortTrim(MonsterSelectionV53 selected,SpriteRenderer renderer,Vector3 root){
            var actor=selected.actor;
            switch(actor.kind){
                case "cannon-fort-parasite-body":
                    if(actor.hp<=0||armorProperties==null)break;
                    renderer.GetPropertyBlock(armorProperties);
                    bool defended=game.FortGuardActive();
                    armorProperties.SetFloat("_Outline",defended?1:0);
                    armorProperties.SetColor("_OutlineColor",C(0xff2138));
                    if(defended)armorProperties.SetFloat("_BurnTint",.38f+.15f*Mathf.Sin(wallClock*6));
                    renderer.SetPropertyBlock(armorProperties);
                    break;
                case "cannon-fort-parasite-body-shell":
                    if(armorProperties!=null){
                        renderer.GetPropertyBlock(armorProperties);
                        armorProperties.SetFloat("_Outline",0);
                        renderer.SetPropertyBlock(armorProperties);
                    }
                    if(!fortSocket)fortSocket=FortTrimSprite("Fort socket",37,53,FortSocketPixel);
                    PlaceFortTrim(ref fortTop.socket,renderer,fortSocket,-2,GameModel.FortUpperX,GameModel.FortUpperY+5);
                    PlaceFortTrim(ref fortBottom.socket,renderer,fortSocket,-1,GameModel.FortLowerX,GameModel.FortLowerY+5);
                    fortBottom.socket.transform.localRotation=Quaternion.Euler(0,0,16);
                    if(NativeWorldActive){
                        BindProjectedSceneOcclusion(fortTop.socket,root,actor.nativeDepth,null);
                        BindProjectedSceneOcclusion(fortBottom.socket,root,actor.nativeDepth,null);
                    }
                    break;
                case "cannon-fort-parasite-body-armor":
                    if(actor.hp<=0){
                        renderer.enabled=false;
                        if(fortArmorVent)fortArmorVent.enabled=false;
                        break;
                    }
                    // The side-facing gate has an unpainted back panel.
                    if(!fortVent)fortVent=FortTrimSprite("Fort armored vent",47,53,FortVentPixel);
                    PlaceFortTrim(ref fortArmorVent,renderer,fortVent,9,-63,57);
                    if(NativeWorldActive)BindProjectedSceneOcclusion(fortArmorVent,root,actor.nativeDepth,null);
                    break;
                case "cannon-fort-parasite-bottom-cannon":
                case "cannon-fort-parasite-bottom-eye":
                    fortBottom.Select(selected,renderer);
                    break;
                case "cannon-fort-parasite-top-cannon":
                case "cannon-fort-parasite-top-eye":
                    fortTop.Select(selected,renderer);
                    break;
            }
        }
        static void DisposeFortTrim(ref Sprite sprite){
            if(!sprite)return;
            var texture=sprite.texture;
            if(Application.isPlaying){UnityEngine.Object.Destroy(sprite);UnityEngine.Object.Destroy(texture);}
            else{UnityEngine.Object.DestroyImmediate(sprite);UnityEngine.Object.DestroyImmediate(texture);}
            sprite=null;
        }
        readonly Dictionary<int,SortingGroup> fortPixelGroupsV54=new Dictionary<int,SortingGroup>();
        readonly HashSet<int> fortPixelGroupsUsedV54=new HashSet<int>();
        void BeginFortPixelSortingV54(){fortPixelGroupsUsedV54.Clear();fortTop.BeginFrame();fortBottom.BeginFrame();}
        void ApplyFortPixelSortingV54(MonsterSelectionV53 selected,SpriteRenderer renderer){
            if(Dungeon.id!="altera-below-tunnel"||!FortPixelLayerV54.TryOrder(selected.actor.sourceNPC,selected.actor.kind,selected.motion,out int order))return;
            int key=selected.actor.encounterIndex;
            if(!fortPixelGroupsV54.TryGetValue(key,out var group)||!group){var node=new GameObject("Fort source assembly / "+key){layer=renderer.gameObject.layer};node.transform.SetParent(actorsRoot,false);group=node.AddComponent<SortingGroup>();fortPixelGroupsV54[key]=group;}
            fortPixelGroupsUsedV54.Add(key);group.sortingLayerID=selected.carrier.sortingLayerID;group.sortingOrder=selected.carrier.sortingOrder;
            var actor=selected.actor;var root=actorsRoot.TransformPoint(new Vector3(actor.x,actor.y,0));group.transform.position=NativeWorldActive?ProjectNativePointWithEye(root,actor.nativeDepth,out _):root;
            renderer.transform.SetParent(group.transform,true);renderer.sortingLayerID=selected.carrier.sortingLayerID;renderer.sortingOrder=order;renderer.spriteSortPoint=SpriteSortPoint.Pivot;
            UpdateFortTrim(selected,renderer,root);
        }
        void EndFortPixelSortingV54(){
            if(fortPixelGroupsUsedV54.Count>0){DrawFortPort(fortTop,false);DrawFortPort(fortBottom,true);}
            if(fortPixelGroupsV54.Count==fortPixelGroupsUsedV54.Count)return;
            var remove=new List<int>();foreach(var pair in fortPixelGroupsV54)if(!fortPixelGroupsUsedV54.Contains(pair.Key)){if(pair.Value)DestroyFortPixelGroupV54(pair.Value.gameObject);remove.Add(pair.Key);}foreach(int key in remove)fortPixelGroupsV54.Remove(key);
        }
        static void DestroyFortPixelGroupV54(GameObject node){if(Application.isPlaying)UnityEngine.Object.Destroy(node);else UnityEngine.Object.DestroyImmediate(node);}
        void DisposeFortPixelSortingV54(){
            foreach(var group in fortPixelGroupsV54.Values)if(group)DestroyFortPixelGroupV54(group.gameObject);
            fortPixelGroupsV54.Clear();fortPixelGroupsUsedV54.Clear();
            foreach(var window in fortApertures.Values)DestroyNativeWorldObject(window);
            fortApertures.Clear();fortTop.BeginFrame();fortBottom.BeginFrame();
            DisposeFortTrim(ref fortSocket);DisposeFortTrim(ref fortVent);
            DisposeFortTrim(ref fortLidTop);DisposeFortTrim(ref fortLidBottom);
        }
    }
}
