using System;
using UnityEngine;

namespace ElswordPixel {
    internal static class CombatMachineArtV40 {
        const string Root = "Pixel/combat-machines-v40/";

        // Ordinary waterway and lake libraries share their source frame layout with the drawings.
        internal static Texture2D LoadBase(string path) {
            switch(path) {
                case "Pixel/monsters/mousehouse/atlas": return Load("mousehouse");
                case "Pixel/monsters/besma-lake/besma-totem-base/atlas": return Load("besma-totem-base");
                case "Pixel/monsters/down-stone-trap/atlas": return Load("down-stone-trap");
                case "Pixel/monsters/dragon-road/spikeboard-herb/atlas": return Load("spikeboard-herb");
                case "Pixel/monsters/outskirts/wood-post-trap/atlas": return Load("wood-post-trap");
                default: return null;
            }
        }

        // The owning dungeon loaders verify the original page before requesting its display art.
        internal static Texture2D ProductPage(string npc, Texture2D source) {
            string kind;
            switch(npc) {
                case "NUI_SHOCK_STICK": kind="shock-stick"; break;
                case "NUI_BARRIERMACHINE_FIRE": kind="barriermachine-fire"; break;
                case "NUI_BARRIERMACHINE_ICE": kind="barriermachine-ice"; break;
                case "NUI_NASOD_MOUSE_HOUSE": kind="nasod-mouse-house"; break;
                case "NUI_NASOD_RAIL_HOUSE": kind="nasod-rail-house"; break;
                case "NUI_DOWN_STONE_TRAP_BESMA": kind="down-stone-trap-besma"; break;
                case "NUI_ALTERA_MINE": kind="altera-mine"; break;
                default: return source;
            }
            var painted=Load(kind);
            if(painted.width!=source.width || painted.height!=source.height)
                throw new InvalidOperationException("Combat mechanism source page dimensions changed: "+npc);
            return painted;
        }

        static Texture2D Load(string kind) {
            var page=Resources.Load<Texture2D>(Root+kind);
            if(!page || page.filterMode!=FilterMode.Point)
                throw new InvalidOperationException("Missing point-sampled combat mechanism drawing: "+kind);
            return page;
        }
    }

    public sealed partial class DemoScene {
        const int SpikeCellWidth=99, SpikeCellHeight=60, SpikeTravel=GameModel.SpikeTravel, SpikeStep=3;
        Texture2D groundedSpikePage;
        Sprite[] groundedSpikeFrames;
        Texture2D groundedWoodPage;
        Sprite[] groundedWoodFrames;

        Sprite GroundedSpikeboard(Enemy trap,Texture2D source){
            if(groundedSpikeFrames==null)BuildGroundedSpikeboard(source);
            return groundedSpikeFrames[Mathf.RoundToInt(game.BoardRise(trap)*(groundedSpikeFrames.Length-1))];
        }

        Sprite GroundedWoodPost(Enemy trap,Sprite source){
            if(groundedWoodFrames==null)BuildGroundedWoodPost(source.texture);
            float rise=game.BoardRise(trap);
            // Preserve the small metal caps that announce a strike. The old
            // sheet held this warning throughout the actual damage window.
            if(rise==0&&trap.npcState=="WOOD_POST_TRAP_ATTACK"&&trap.npcTime<1.3f&&source.rect.height==14)
                return source;
            return groundedWoodFrames[Mathf.RoundToInt(rise*(groundedWoodFrames.Length-1))];
        }

        void BuildGroundedWoodPost(Texture2D source){
            const int cell=86,height=59,step=2,frames=GameModel.WoodPostTravel/step+1,width=cell*frames;
            var atlas=source.GetPixels32();
            var pixels=new Color32[width*height];
            for(int frame=0;frame<frames;frame++){
                int rise=frame*step;
                // The first cell is the plank. The fourth has the post heads
                // and shafts. Only expose the part above the fixed plank.
                for(int row=0;row<9;row++)
                    Array.Copy(atlas,(source.height-1-row)*source.width,pixels,(8-row)*width+frame*cell,cell);
                for(int row=0;rise>0&&row<rise+2;row++)
                    Array.Copy(atlas,(source.height-1-row)*source.width+264,pixels,(8+rise-row)*width+frame*cell,cell);
            }
            groundedWoodPage=new Texture2D(width,height,TextureFormat.RGBA32,false){
                name="wood-post-trap-grounded",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp
            };
            groundedWoodPage.SetPixels32(pixels);groundedWoodPage.Apply(false,true);
            groundedWoodFrames=new Sprite[frames];
            for(int i=0;i<frames;i++){
                var rect=new Rect(i*cell,0,cell,height);
                var sprite=Sprite.Create(groundedWoodPage,rect,new Vector2(.5f,2f/height),1,0,SpriteMeshType.FullRect);
                sprite.name="wood-post-trap/rise-"+(i*step);
                groundedWoodFrames[i]=sprite;
            }
        }

        void BuildGroundedSpikeboard(Texture2D source){
            // The imported sheet has both above- and below-ground geometry. Its first
            // cell contains the turf, and its fourth cell contains the extended stakes.
            // Slide the stakes behind a fixed turf line, with their buried pixels clipped.
            var sourcePixels=source.GetPixels32();
            const int frames=SpikeTravel/SpikeStep+1;
            int width=SpikeCellWidth*frames;
            var pixels=new Color32[width*SpikeCellHeight];
            for(int frame=0;frame<frames;frame++){
                int rise=frame*SpikeStep;
                int origin=frame*SpikeCellWidth;
                for(int row=0;row<rise;row++)
                    System.Array.Copy(sourcePixels,(source.height-1-row)*source.width+303,
                        pixels,(7+rise-row)*width+origin,SpikeCellWidth);
                for(int row=0;row<16;row++){
                    int from=(source.height-1-row)*source.width;
                    int to=(16-row)*width+origin;
                    for(int x=0;x<SpikeCellWidth;x++)
                        if(sourcePixels[from+x].a!=0)pixels[to+x]=sourcePixels[from+x];
                }
            }
            groundedSpikePage=new Texture2D(width,SpikeCellHeight,TextureFormat.RGBA32,false){
                name="spikeboard-herb-grounded",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp
            };
            groundedSpikePage.SetPixels32(pixels);groundedSpikePage.Apply(false,true);
            groundedSpikeFrames=new Sprite[frames];
            for(int frame=0;frame<frames;frame++){
                var rect=new Rect(frame*SpikeCellWidth,0,SpikeCellWidth,SpikeCellHeight);
                var sprite=Sprite.Create(groundedSpikePage,rect,new Vector2(47f/SpikeCellWidth,1f/SpikeCellHeight),1,0,SpriteMeshType.FullRect);
                sprite.name="spikeboard-herb/rise-"+(frame*SpikeStep);
                groundedSpikeFrames[frame]=sprite;
            }
        }

        void DisposeTrapArt(){
            DisposePressSlices();
            DisposeCactusRoots();
            if(groundedWoodFrames!=null)foreach(var sprite in groundedWoodFrames)if(sprite)Destroy(sprite);
            if(groundedWoodPage)Destroy(groundedWoodPage);
            groundedWoodFrames=null;groundedWoodPage=null;
            if(groundedSpikeFrames!=null)foreach(var sprite in groundedSpikeFrames)if(sprite)Destroy(sprite);
            if(groundedSpikePage)Destroy(groundedSpikePage);
            groundedSpikeFrames=null;groundedSpikePage=null;
        }
    }
}
