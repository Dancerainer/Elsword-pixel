using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace ElswordPixel {
    // Cached desktop previews retain an older Unity resource archive. Only
    // explicitly pinned pages may replace it; normal/mobile builds use Resources.
    internal static class MonsterPixelPageOverrides {
        [Serializable] sealed class Manifest { public string schema; public Page[] pages; }
        [Serializable] sealed class Page {
            public string resource, file, sha256, librarySha256;
            public int width, height;
        }
        static readonly Dictionary<string,Page> pages = new Dictionary<string,Page>(StringComparer.Ordinal);
        static readonly HashSet<string> checkedLibraries = new HashSet<string>(StringComparer.Ordinal);
        static bool read;
        static string directory;
        const string Prefix = "Pixel/monster-v53/";

        static string Hash(byte[] bytes) {
            using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }
        static void ReadManifest() {
            if (read) return;
            read = true;
            if (Application.isMobilePlatform || Application.isEditor) return;
            directory = Path.Combine(Application.streamingAssetsPath, "monster-pixel-overrides");
            string file = Path.Combine(directory, "manifest.json");
            if (!File.Exists(file)) return;
            var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(file));
            if (manifest == null || manifest.schema != "monster-pixel-preview-overrides-v1" || manifest.pages == null)
                throw new InvalidDataException("Invalid desktop monster page manifest");
            foreach (var page in manifest.pages) {
                string relative = page?.resource != null && page.resource.StartsWith(Prefix, StringComparison.Ordinal) ? page.resource.Substring(Prefix.Length) : "";
                if (!Regex.IsMatch(relative, "^[a-z0-9-]+/page-[0-9]+$") || page.file != relative + ".png" ||
                    page.width <= 0 || page.height <= 0 || !Regex.IsMatch(page.sha256 ?? "", "^[0-9a-f]{64}$") ||
                    !Regex.IsMatch(page.librarySha256 ?? "", "^[0-9a-f]{64}$"))
                    throw new InvalidDataException("Invalid desktop monster page identity");
                pages.Add(page.resource, page);
            }
        }
        internal static bool TryLoad(string resource, out Texture2D texture) {
            texture = null;
            ReadManifest();
            if (!pages.TryGetValue(resource, out var page)) return false;
            string libraryPath = resource.Substring(0, resource.LastIndexOf('/')) + "/library";
            if (!checkedLibraries.Contains(libraryPath)) {
                var library = Resources.Load<TextAsset>(libraryPath);
                string json = library ? library.text.TrimStart('\uFEFF').Replace("\r\n", "\n") : "";
                if (!library || Hash(Encoding.UTF8.GetBytes(json)) != page.librarySha256)
                    throw new InvalidDataException("Desktop monster page/library mismatch: " + libraryPath);
                checkedLibraries.Add(libraryPath);
            }
            string file = Path.Combine(directory, page.file);
            byte[] bytes = File.ReadAllBytes(file);
            if (Hash(bytes) != page.sha256) throw new InvalidDataException("Desktop monster page hash mismatch: " + resource);
            var loaded = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
            if (!ImageConversion.LoadImage(loaded, bytes, true) || loaded.width != page.width || loaded.height != page.height) {
                UnityEngine.Object.Destroy(loaded);
                throw new InvalidDataException("Invalid desktop monster page image: " + resource);
            }
            loaded.name = "monster-pixel-override/" + resource;
            loaded.filterMode = FilterMode.Point;
            loaded.wrapMode = TextureWrapMode.Clamp;
            texture = loaded;
            return true;
        }
    }
}
