using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ElswordPixel
{
    public partial class DemoScene
    {
        const string BladeMasterResourceRoot = "Pixel/characters/blade-master/";
        SpriteLibraryData bladeMasterArt;
        Sprite bladeMasterPortrait;
        readonly Dictionary<string, Sprite> bladeMasterIcons = new Dictionary<string, Sprite>();

        SpriteLibraryData ActiveHeroArt
        {
            get
            {
                if (game != null && game.IsBladeMaster)
                {
                    EnsureBladeMasterArt();
                    return bladeMasterArt;
                }
                return catalog.hero;
            }
        }

        void EnsureBladeMasterArt()
        {
            if (bladeMasterArt != null && libraries.ContainsKey(bladeMasterArt.id)) return;
            var asset = Resources.Load<TextAsset>(BladeMasterResourceRoot + "library");
            string json = asset ? asset.text : null;
            if (json == null && !Application.isMobilePlatform)
            {
                string file = Path.Combine(Application.streamingAssetsPath, "blade-master", "library.json");
                if (File.Exists(file)) json = File.ReadAllText(file);
            }
            if (string.IsNullOrEmpty(json)) throw new InvalidOperationException("Missing Blade Master pixel library.");
            bladeMasterArt = JsonUtility.FromJson<SpriteLibraryData>(json);
            if (bladeMasterArt == null || bladeMasterArt.id != "blade-master" || bladeMasterArt.clips == null)
                throw new InvalidOperationException("Invalid Blade Master pixel library.");
            string[] required = { "idle", "walk", "run", "jump", "fall", "land", "hurt", "knockdown", "getup", "death", "awakening", "bm-z1", "bm-air-x" };
            foreach (string id in required)
                if (!Array.Exists(bladeMasterArt.clips, c => c.id == id && c.frames != null && c.frames.Length > 0))
                    throw new InvalidOperationException("Missing Blade Master animation: " + id);
            // The original catalog remains immutable. This class owns its own frames.
            MakeLibrary(bladeMasterArt, StreamMobileArt);
        }

        Texture2D LoadBladeMasterAtlas(string resource)
        {
            if (string.IsNullOrEmpty(resource) || !resource.StartsWith(BladeMasterResourceRoot, StringComparison.Ordinal)) return null;
            var texture = Resources.Load<Texture2D>(resource);
            if (texture || Application.isMobilePlatform) return texture;
            string relative = resource.Substring(BladeMasterResourceRoot.Length);
            if (relative.Contains("..") || Path.IsPathRooted(relative)) return null;
            string file = Path.Combine(Application.streamingAssetsPath, "blade-master", relative + ".png");
            if (!File.Exists(file)) return null;
            texture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = resource, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            if (!ImageConversion.LoadImage(texture, File.ReadAllBytes(file), true))
            {
                Destroy(texture);
                throw new InvalidOperationException("Invalid Blade Master atlas: " + resource);
            }
            return texture;
        }

        Sprite BladeMasterPortrait()
        {
            if (bladeMasterPortrait) return bladeMasterPortrait;
            var texture = AtlasTexture(BladeMasterResourceRoot + "portrait");
            if (!texture) return null;
            bladeMasterPortrait = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f), 1, 0, SpriteMeshType.FullRect);
            return bladeMasterPortrait;
        }

        Sprite BladeMasterSkillIcon(string id)
        {
            if (string.IsNullOrEmpty(id) || !id.StartsWith("bm-", StringComparison.Ordinal)) return null;
            if (bladeMasterIcons.TryGetValue(id, out var found)) return found;
            var texture = AtlasTexture(BladeMasterResourceRoot + "icons/" + id);
            if (!texture) throw new InvalidOperationException("Missing Blade Master skill icon: " + id);
            texture.filterMode = FilterMode.Point;
            found = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f), 1, 0, SpriteMeshType.FullRect);
            found.name = id + " icon";
            bladeMasterIcons.Add(id, found);
            return found;
        }
    }
}
