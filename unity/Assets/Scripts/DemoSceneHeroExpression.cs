using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ElswordPixel
{
    public sealed partial class DemoScene
    {
        // A mark is a small, already rotated face patch. Its position is relative
        // to the top left of the corresponding trimmed body frame, before flipX.
        struct FaceMark
        {
            public int tile, x, y;
        }

        const string ExpressionRoot = "Pixel/character/expressions/";
        readonly Dictionary<string, FaceMark[]> knightExpressions = new Dictionary<string, FaceMark[]>();
        readonly Dictionary<string, FaceMark[]> bladeExpressions = new Dictionary<string, FaceMark[]>();
        SpriteRenderer heroExpression;
        Texture2D expressionAtlas;
        Sprite[] expressionTiles;
        int expressionSize, expressionColumns;
        bool triedExpressions, ownsExpressionAtlas;

        [Serializable] sealed class HeroTurn { public string id; public int frame; public FrameData rect; }
        [Serializable] sealed class HeroTurns { public HeroTurn[] frames; }
        readonly Dictionary<string, Dictionary<int, FrameData>> alignedTurns =
            new Dictionary<string, Dictionary<int, FrameData>>();
        Texture2D turnAtlas;
        bool triedTurns, ownsTurnAtlas;

        void LoadAlignedTurns()
        {
            triedTurns = true;
            var asset = Resources.Load<TextAsset>(ExpressionRoot + "turn-poses");
            turnAtlas = Resources.Load<Texture2D>(ExpressionRoot + "turns");
            string json = asset ? asset.text : null;
            if (!Application.isMobilePlatform && !turnAtlas && json == null)
            {
                var directory = Path.Combine(Application.streamingAssetsPath, "hero-expressions");
                var sheet = Path.Combine(directory, "turns.png");
                var track = Path.Combine(directory, "turn-poses.bytes");
                if (!File.Exists(sheet) || !File.Exists(track)) return;
                json = File.ReadAllText(track);
                turnAtlas = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                ownsTurnAtlas = true;
                if (!ImageConversion.LoadImage(turnAtlas, File.ReadAllBytes(sheet), true)) return;
            }
            if (!turnAtlas || string.IsNullOrEmpty(json)) return;
            turnAtlas.filterMode = FilterMode.Point;
            turnAtlas.wrapMode = TextureWrapMode.Clamp;
            foreach (var entry in JsonUtility.FromJson<HeroTurns>(json).frames)
            {
                if (!alignedTurns.TryGetValue(entry.id, out var frames))
                    alignedTurns[entry.id] = frames = new Dictionary<int, FrameData>();
                frames.Add(entry.frame, entry.rect);
            }
        }

        void AlignHeroTurn(string id, int frame, ref FrameData rect, ref Texture2D page)
        {
            if (id != "awakening" && id != "unlimited-blade" && id != "unlimited-blade-awakened" && id != "gigantic-slash") return;
            if (!triedTurns) LoadAlignedTurns();
            if (!turnAtlas || !alignedTurns.TryGetValue(id, out var poses) || !poses.TryGetValue(frame, out var aligned)) return;
            rect = aligned;
            page = turnAtlas;
        }

        void LoadHeroExpressions()
        {
            triedExpressions = true;
            var asset = Resources.Load<TextAsset>(ExpressionRoot + "poses");
            expressionAtlas = Resources.Load<Texture2D>(ExpressionRoot + "atlas");
            var bytes = asset ? asset.bytes : null;
            if (!Application.isMobilePlatform && !expressionAtlas && bytes == null)
            {
                var directory = Path.Combine(Application.streamingAssetsPath, "hero-expressions");
                var sheet = Path.Combine(directory, "atlas.png");
                var track = Path.Combine(directory, "poses.bytes");
                if (!File.Exists(sheet) || !File.Exists(track)) return;
                bytes = File.ReadAllBytes(track);
                expressionAtlas = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                ownsExpressionAtlas = true;
                if (!ImageConversion.LoadImage(expressionAtlas, File.ReadAllBytes(sheet), true)) return;
            }
            if (!expressionAtlas || bytes == null) return;
            expressionAtlas.filterMode = FilterMode.Point;
            expressionAtlas.wrapMode = TextureWrapMode.Clamp;
            using (var reader = new BinaryReader(new MemoryStream(bytes)))
            {
                if (reader.ReadByte() != 1) return;
                expressionSize = reader.ReadByte();
                expressionColumns = reader.ReadByte();
                int count = reader.ReadUInt16(), clips = reader.ReadUInt16();
                if (expressionSize * expressionColumns != expressionAtlas.width ||
                    expressionAtlas.height / expressionSize * expressionColumns < count) return;
                expressionTiles = new Sprite[count + 1];
                for (int n = 0; n < clips; n++)
                {
                    var map = reader.ReadByte() == 0 ? knightExpressions : bladeExpressions;
                    var clip = reader.ReadString();
                    var marks = new FaceMark[reader.ReadUInt16() * reader.ReadByte()];
                    for (int i = 0; i < marks.Length; i++)
                    {
                        marks[i].tile = reader.ReadUInt16();
                        marks[i].x = reader.ReadUInt16() - 1;
                        marks[i].y = reader.ReadUInt16() - 1;
                    }
                    map.Add(clip, marks);
                }
            }
            heroExpression = WorldSprite("Hero expression", heroView.transform, null, 21, Vector3.zero);
        }

        void RenderHeroExpression()
        {
            if (!triedExpressions) LoadHeroExpressions();
            if (!heroExpression) return;
            heroExpression.enabled = false;
            var body = heroView.sprite;
            var clip = heroDrawClip;
            var tracks = game.IsBladeMaster ? bladeExpressions : knightExpressions;
            if (!heroView.enabled || !body || clip == null || !tracks.TryGetValue(clip.id, out var marks)) return;
            int index = heroDrawFrame;
            if (clip.id == "idle" && marks.Length == 3 * clip.frames.Length)
            {
                // Use simulation time so hit stop, pause and slow motion hold the eyelid.
                float tick = Mathf.Repeat(game.elapsed, 7.65f);
                float blink = Mathf.Min(Mathf.Abs(tick - 2.18f), Mathf.Abs(tick - 5.56f));
                if (blink < .078f) index += clip.frames.Length * (blink < .042f ? 2 : 1);
            }
            if (index < 0 || index >= marks.Length) return;
            var mark = marks[index];
            if (mark.tile == 0 || mark.tile >= expressionTiles.Length) return;
            var sprite = expressionTiles[mark.tile];
            if (!sprite)
            {
                int t = mark.tile - 1;
                var rect = new Rect(t % expressionColumns * expressionSize,
                    expressionAtlas.height - (t / expressionColumns + 1) * expressionSize, expressionSize, expressionSize);
                sprite = Sprite.Create(expressionAtlas, rect, new Vector2(.5f, .5f), 1, 0, SpriteMeshType.FullRect);
                expressionTiles[mark.tile] = sprite;
            }
            var pivot = body.pivot;
            float x = mark.x + expressionSize * .5f - pivot.x;
            float y = body.rect.height - pivot.y - mark.y - expressionSize * .5f;
            heroExpression.transform.localPosition = new Vector3(heroView.flipX ? -x : x, y, 0);
            heroExpression.sprite = sprite;
            heroExpression.flipX = heroView.flipX;
            heroExpression.sortingOrder = heroView.sortingOrder + 1;
            heroExpression.enabled = true;
            SetArmorOutline(heroExpression, false, game.player);
        }

        void DisposeHeroExpressions()
        {
            if (ownsTurnAtlas && turnAtlas) DestroyNativeWorldObject(turnAtlas);
            if (expressionTiles != null)
                foreach (var sprite in expressionTiles)
                    if (sprite) DestroyNativeWorldObject(sprite);
            if (ownsExpressionAtlas && expressionAtlas) DestroyNativeWorldObject(expressionAtlas);
        }
    }
}
