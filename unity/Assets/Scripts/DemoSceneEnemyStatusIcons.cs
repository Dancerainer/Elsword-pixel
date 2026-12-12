using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ElswordPixel {
    public sealed partial class DemoScene {
        enum EnemyStatusKind { ArmorBreak, Bleed, Burn, Injury, Stun, Accuracy }
        sealed class EnemyStatusRow {
            internal readonly SpriteRenderer[] icons=new SpriteRenderer[6];
            internal TextMesh bleedCount;
        }
        readonly List<EnemyStatusRow> enemyStatusRows=new List<EnemyStatusRow>();
        readonly Dictionary<string,Sprite> enemyStatusSprites=new Dictionary<string,Sprite>();
        static readonly string[] enemyStatusNames={"armor-break","bleed","burn","injury","stun","accuracy"};

        Sprite EnemyStatusSprite(int kind) {
            string id=enemyStatusNames[kind];
            if(enemyStatusSprites.TryGetValue(id,out var found))return found;
            if(kind==0)found=Picture("Pixel/ui/armor-break-debuff");
            else {
                var texture=Resources.Load<Texture2D>("Pixel/ui/status-icons/"+id);
                if(!texture&&!Application.isMobilePlatform) {
                    string file=Path.Combine(Application.streamingAssetsPath,"status-icons",id+".png");
                    if(File.Exists(file)) {
                        texture=new Texture2D(2,2,TextureFormat.RGBA32,false);
                        if(!ImageConversion.LoadImage(texture,File.ReadAllBytes(file),true)){Destroy(texture);texture=null;}
                    }
                }
                if(texture) {
                    texture.filterMode=FilterMode.Point;texture.wrapMode=TextureWrapMode.Clamp;
                    found=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),1,0,SpriteMeshType.FullRect);
                }
            }
            if(found){found.name="Enemy status "+id;enemyStatusSprites.Add(id,found);}
            return found;
        }
        static bool EnemyHasStatus(SkillDebuff d,int kind) {
            if(d==null)return false;
            switch((EnemyStatusKind)kind) {
                case EnemyStatusKind.ArmorBreak:return d.armorBreak>0;
                case EnemyStatusKind.Bleed:return d.bleed>0;
                case EnemyStatusKind.Burn:return d.burn>0;
                case EnemyStatusKind.Injury:return d.injury>0;
                case EnemyStatusKind.Stun:return d.stun>0;
                default:return d.accuracy>0;
            }
        }
        EnemyStatusRow EnsureEnemyStatusRow(int index) {
            while(enemyStatusRows.Count<=index)enemyStatusRows.Add(null);
            var row=enemyStatusRows[index];if(row!=null&&row.icons[0])return row;
            row=new EnemyStatusRow();enemyStatusRows[index]=row;
            var parent=enemyDebuffViews[index].transform;
            for(int i=0;i<row.icons.Length;i++) {
                var icon=WorldSprite("Enemy status "+enemyStatusNames[i],parent,EnemyStatusSprite(i),51,Vector3.zero);
                icon.transform.localScale=Vector3.one*(i==0?.72f:.56f);icon.gameObject.SetActive(false);row.icons[i]=icon;
            }
            armorBreakIcons[index]=row.icons[0];
            var badge=new GameObject("Bleeding stacks");badge.transform.SetParent(parent,false);
            row.bleedCount=badge.AddComponent<TextMesh>();row.bleedCount.font=font;row.bleedCount.fontSize=48;
            row.bleedCount.characterSize=.5f;row.bleedCount.anchor=TextAnchor.MiddleCenter;
            row.bleedCount.color=C(0xffece0);var renderer=badge.GetComponent<MeshRenderer>();renderer.sharedMaterial=font.material;renderer.sortingOrder=52;badge.SetActive(false);
            return row;
        }
        void RenderEnemyStatusIcons(int index,Enemy actor,SkillDebuff debuff) {
            var label=enemyDebuffViews[index];
            bool visible=actor.active&&!actor.dormant&&actor.hp>0&&debuff!=null&&!string.IsNullOrEmpty(label.text);
            int count=0;if(visible)for(int i=0;i<6;i++)if(EnemyHasStatus(debuff,i))count++;
            if(count==0&&index>=enemyStatusRows.Count)return;
            var row=count>0?EnsureEnemyStatusRow(index):enemyStatusRows[index];if(row==null)return;
            int slot=0;bool complete=true;
            for(int i=0;i<6;i++) {
                bool on=visible&&EnemyHasStatus(debuff,i);var icon=row.icons[i];
                if(on) {
                    icon.transform.localPosition=new Vector3((slot++-(count-1)*.5f)*20,0,0);
                    complete&=icon.sprite!=null;
                }
                if(icon.gameObject.activeSelf!=on)icon.gameObject.SetActive(on);
            }
            bool stacks=visible&&debuff.bleed>0&&debuff.bleedStacks>1;
            row.bleedCount.gameObject.SetActive(stacks);
            if(stacks){row.bleedCount.text=debuff.bleedStacks.ToString();row.bleedCount.transform.localPosition=row.icons[(int)EnemyStatusKind.Bleed].transform.localPosition+new Vector3(7,-6,0);}
            // Missing assets retain the model's text as a readable fallback.
            // One active icon must never hide a second, independent status.
            if(count>0&&complete)label.text="";
        }
        void RegisterEnemyStatusDepth(int index,float depth) {
            if(index>=enemyStatusRows.Count)return;var row=enemyStatusRows[index];if(row==null)return;
            foreach(var icon in row.icons)if(icon&&icon.gameObject.activeInHierarchy)projectionActorDepth[icon.transform]=depth;
            if(row.bleedCount&&row.bleedCount.gameObject.activeInHierarchy)projectionActorDepth[row.bleedCount.transform]=depth;
        }
    }
}
