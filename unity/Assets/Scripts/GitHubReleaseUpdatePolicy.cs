using System;
using System.Globalization;

namespace ElswordPixel {
    [Serializable]
    public sealed class GitHubReleaseData {
        public string tag_name,html_url;
        public bool draft,prerelease;
        public GitHubReleaseAssetData[] assets;
    }

    [Serializable]
    public sealed class GitHubReleaseAssetData {
        public string name,state;
        public long size;
    }

    public sealed class ReleaseUpdateOffer {
        public readonly string version,releaseUrl;
        internal ReleaseUpdateOffer(string version,string releaseUrl) {
            this.version=version;this.releaseUrl=releaseUrl;
        }
    }

    /// <summary>Validates a release offer. Networking, scheduling and Android package identity belong to the caller.</summary>
    public sealed class GitHubReleaseUpdatePolicy {
        readonly string owner,repository;

        public GitHubReleaseUpdatePolicy(string repository) {
            string[] parts=repository==null?null:repository.Split('/');
            if(parts==null||parts.Length!=2||!ValidOwner(parts[0])||!ValidRepository(parts[1]))
                throw new ArgumentException("Expected a GitHub owner/repository identifier.",nameof(repository));
            owner=parts[0];this.repository=parts[1];
        }

        public bool TryCreateOffer(string currentVersion,GitHubReleaseData release,out ReleaseUpdateOffer offer) {
            offer=null;
            if(release==null||release.draft||release.prerelease)return false;
            NumericVersion current,latest;
            if(!NumericVersion.TryParse(currentVersion,out current)||!NumericVersion.TryParse(release.tag_name,out latest)||
                latest.CompareTo(current)<=0||!HasUploadedApk(release.assets))return false;
            string url;
            if(!TryReleaseUrl(release.html_url,release.tag_name.Trim(),out url))return false;
            offer=new ReleaseUpdateOffer(latest.Canonical,url);
            return true;
        }

        /// <summary>Compares three- or four-part numeric versions; a missing fourth part is zero.</summary>
        public static bool TryCompareVersions(string left,string right,out int comparison) {
            comparison=0;NumericVersion a,b;
            if(!NumericVersion.TryParse(left,out a)||!NumericVersion.TryParse(right,out b))return false;
            comparison=a.CompareTo(b);return true;
        }

        bool TryReleaseUrl(string value,string tag,out string result) {
            result=null;
            if(string.IsNullOrEmpty(value)||value.Length>2048||value!=value.Trim()||value.IndexOf('\\')>=0)return false;
            foreach(char c in value)if(char.IsControl(c))return false;
            Uri uri;
            if(!Uri.TryCreate(value,UriKind.Absolute,out uri)||
                !string.Equals(uri.Scheme,Uri.UriSchemeHttps,StringComparison.OrdinalIgnoreCase)||
                !string.Equals(uri.Host,"github.com",StringComparison.OrdinalIgnoreCase)||uri.Port!=443||
                !string.IsNullOrEmpty(uri.UserInfo)||!string.IsNullOrEmpty(uri.Query)||!string.IsNullOrEmpty(uri.Fragment))return false;
            string[] segments=uri.AbsolutePath.Split('/');
            if(segments.Length!=6||segments[0]!=""||
                !string.Equals(segments[1],owner,StringComparison.OrdinalIgnoreCase)||
                !string.Equals(segments[2],repository,StringComparison.OrdinalIgnoreCase)||
                segments[3]!="releases"||segments[4]!="tag"||
                !string.Equals(Uri.UnescapeDataString(segments[5]),tag,StringComparison.Ordinal))return false;
            // Return a canonical link constructed from the configured repository,
            // never credentials, query parameters or alternative hosts from the response.
            result="https://github.com/"+owner+"/"+repository+"/releases/tag/"+Uri.EscapeDataString(tag);
            return true;
        }

        static bool HasUploadedApk(GitHubReleaseAssetData[] assets) {
            if(assets==null)return false;
            foreach(var asset in assets) {
                if(asset==null||asset.state!="uploaded"||asset.size<=0||string.IsNullOrEmpty(asset.name)||
                    asset.name.Length<=4||!asset.name.EndsWith(".apk",StringComparison.OrdinalIgnoreCase)||
                    asset.name.IndexOf('/')>=0||asset.name.IndexOf('\\')>=0||
                    string.IsNullOrWhiteSpace(asset.name.Substring(0,asset.name.Length-4)))continue;
                bool invalid=false;foreach(char c in asset.name)if(char.IsControl(c)){invalid=true;break;}
                if(!invalid)return true;
            }
            return false;
        }

        static bool AsciiLetterOrDigit(char c) { return c>='a'&&c<='z'||c>='A'&&c<='Z'||c>='0'&&c<='9'; }
        static bool ValidOwner(string value) {
            if(string.IsNullOrEmpty(value)||value.Length>39||value[0]=='-'||value[value.Length-1]=='-')return false;
            foreach(char c in value)if(!AsciiLetterOrDigit(c)&&c!='-')return false;
            return true;
        }
        static bool ValidRepository(string value) {
            if(string.IsNullOrEmpty(value)||value.Length>100||value=="."||value=="..")return false;
            foreach(char c in value)if(!AsciiLetterOrDigit(c)&&c!='-'&&c!='_'&&c!='.')return false;
            return true;
        }

        struct NumericVersion {
            int major,minor,patch,revision;
            internal string Canonical { get {
                string value=major.ToString(CultureInfo.InvariantCulture)+"."+minor.ToString(CultureInfo.InvariantCulture)+"."+patch.ToString(CultureInfo.InvariantCulture);
                return revision==0?value:value+"."+revision.ToString(CultureInfo.InvariantCulture);
            } }
            internal int CompareTo(NumericVersion other) {
                int order=major.CompareTo(other.major);if(order!=0)return order;
                order=minor.CompareTo(other.minor);if(order!=0)return order;
                order=patch.CompareTo(other.patch);return order!=0?order:revision.CompareTo(other.revision);
            }
            internal static bool TryParse(string text,out NumericVersion version) {
                version=default(NumericVersion);
                if(string.IsNullOrEmpty(text)||text.Length>64)return false;
                text=text.Trim();
                if(text.Length>0&&(text[0]=='v'||text[0]=='V'))text=text.Substring(1);
                string[] parts=text.Split('.');if(parts.Length!=3&&parts.Length!=4)return false;
                var numbers=new int[4];
                for(int i=0;i<parts.Length;i++) {
                    if(parts[i].Length==0||parts[i].Length>10)return false;
                    foreach(char c in parts[i])if(c<'0'||c>'9')return false;
                    if(!int.TryParse(parts[i],NumberStyles.None,CultureInfo.InvariantCulture,out numbers[i]))return false;
                }
                version=new NumericVersion{major=numbers[0],minor=numbers[1],patch=numbers[2],revision=numbers[3]};return true;
            }
        }
    }
}
