using System;
using ElswordPixel;

static class GitHubReleaseUpdatePolicyTests {
    static int checks;
    static readonly GitHubReleaseUpdatePolicy Policy=new GitHubReleaseUpdatePolicy("Example-Team/Elsword-pixel");
    static void Check(bool condition,string message) {
        if(!condition)throw new Exception(message);checks++;Console.WriteLine("PASS "+message);
    }
    static GitHubReleaseData Release(string tag="v1.0.10") {
        return new GitHubReleaseData{tag_name=tag,html_url="https://github.com/Example-Team/Elsword-pixel/releases/tag/"+tag,
            assets=new[]{new GitHubReleaseAssetData{name="Elsword-pixel.apk",state="uploaded",size=123456}}};
    }
    static bool Offer(GitHubReleaseData release,string current="1.0.9") {
        ReleaseUpdateOffer offer;return Policy.TryCreateOffer(current,release,out offer);
    }
    static void Compare(string left,string right,int expected) {
        int comparison;Check(GitHubReleaseUpdatePolicy.TryCompareVersions(left,right,out comparison)&&Math.Sign(comparison)==expected,
            "version "+left+" vs "+right);
    }
    public static int Main() {
        try {
            Compare("1.0.10","1.0.9",1);Compare("1.10.0","1.9.99",1);Compare("2.0.0","1.999.999",1);
            Compare("v1.0.2","1.0.2",0);Compare("V1.0.2.0","1.0.2",0);Compare("1.0.2.1","1.0.2",1);
            Compare("1.0.2.9","1.0.3",-1);Compare("01.02.003","1.2.3",0);Compare(" 1.2.3 ","v1.2.3",0);
            Compare("2147483647.0.0","2147483646.99.99",1);Compare("0.0.0","0.0.0.1",-1);
            foreach(string invalid in new[]{null,"","v","1","1.0","1.0.0.0.0","1..0",".1.0","1.0.","1.0.-1","+1.0.0",
                "1. 0.0","1.0.0-beta","1.0.0+build","vv1.0.0","1.0.2147483648","1.0.00000000000","１.0.0","1.0.0\0"}) {
                int comparison;Check(!GitHubReleaseUpdatePolicy.TryCompareVersions(invalid,"1.0.0",out comparison)&&comparison==0,"reject invalid version "+(invalid??"null"));
                Check(!Offer(Release(),invalid),"reject invalid installed version "+(invalid??"null"));
            }
            ReleaseUpdateOffer offered;
            Check(Policy.TryCreateOffer("1.0.9",Release(),out offered)&&offered.version=="1.0.10"&&
                offered.releaseUrl=="https://github.com/Example-Team/Elsword-pixel/releases/tag/v1.0.10","valid higher APK release");
            Check(!Policy.TryCreateOffer("1.0.10",Release(),out offered)&&offered==null,"same version returns no offer");
            Check(!Offer(Release(),"2.0.0"),"downgrade returns no offer");
            Check(!Offer(Release("v1.0.9.0")),"equivalent fourth zero returns no offer");
            Check(Offer(Release("1.0.9.1")),"positive fourth part is newer");
            Check(!Offer(null),"null release");
            foreach(string badTag in new[]{null,"","1.0","v1.1.0-rc1","1.0.2147483648"}) {
                var release=Release();release.tag_name=badTag;Check(!Offer(release),"bad release tag "+(badTag??"null"));
            }
            var draft=Release();draft.draft=true;Check(!Offer(draft),"ignore draft");
            var prerelease=Release();prerelease.prerelease=true;Check(!Offer(prerelease),"ignore prerelease even with numeric tag");
            foreach(string url in new[]{null,"","http://github.com/Example-Team/Elsword-pixel/releases/tag/v1.0.10",
                "https://github.com.evil.test/Example-Team/Elsword-pixel/releases/tag/v1.0.10",
                "https://evil.test/Example-Team/Elsword-pixel/releases/tag/v1.0.10",
                "https://github.com/Other/Elsword-pixel/releases/tag/v1.0.10",
                "https://github.com/Example-Team/Other/releases/tag/v1.0.10",
                "https://github.com/Example-Team/Elsword-pixel/releases/latest",
                "https://github.com/Example-Team/Elsword-pixel/releases/tag/v1.0.11",
                "https://github.com/Example-Team/Elsword-pixel/releases/tag/v1.0.10/extra",
                "https://github.com/Example-Team/Elsword-pixel/releases/tag/v1.0.10?redirect=https://evil.test",
                "https://github.com/Example-Team/Elsword-pixel/releases/tag/v1.0.10#download",
                "https://github.com:444/Example-Team/Elsword-pixel/releases/tag/v1.0.10",
                "https://user@github.com/Example-Team/Elsword-pixel/releases/tag/v1.0.10",
                "https://github.com@evil.test/Example-Team/Elsword-pixel/releases/tag/v1.0.10",
                "https://github.com/Example-Team/Elsword-pixel/releases/tag/v1.0.10%2f..%2fother",
                "https://github.com/Example-Team/Elsword-pixel/releases/tag/v1.0.10\n",
                "https://github.com\\Example-Team/Elsword-pixel/releases/tag/v1.0.10"}) {
                var release=Release();release.html_url=url;Check(!Offer(release),"reject release URL "+(url??"null"));
            }
            var caseUrl=Release();caseUrl.html_url="HTTPS://GITHUB.COM:443/example-team/elsword-PIXEL/releases/tag/v1.0.10";
            Check(Policy.TryCreateOffer("1.0.9",caseUrl,out offered)&&offered.releaseUrl==Release().html_url,"canonical same-repository HTTPS URL");
            var noAssets=Release();noAssets.assets=null;Check(!Offer(noAssets),"no assets");
            noAssets.assets=new GitHubReleaseAssetData[0];Check(!Offer(noAssets),"empty assets");
            foreach(string name in new[]{"Windows.zip","app.aab","app.apk.zip",".apk"," .apk","../app.apk","dir/app.apk","dir\\app.apk","app\0.apk",null,""}) {
                var release=Release();release.assets[0].name=name;Check(!Offer(release),"reject non-installable APK name "+(name??"null"));
            }
            foreach(string state in new[]{null,"","starter","new","Uploaded"}) {
                var release=Release();release.assets[0].state=state;Check(!Offer(release),"reject incomplete upload "+(state??"null"));
            }
            foreach(long size in new[]{0L,-1L}) {var release=Release();release.assets[0].size=size;Check(!Offer(release),"reject APK size "+size);}
            var mixed=Release();mixed.assets=new[]{null,new GitHubReleaseAssetData{name="Windows.zip",state="uploaded",size=5},new GitHubReleaseAssetData{name="app.APK",state="uploaded",size=3}};
            Check(Offer(mixed),"ignore irrelevant assets and accept uploaded uppercase APK");
            foreach(string repository in new[]{null,"","owner","/repo","owner/","owner/repo/extra","https://github.com/owner/repo","owner name/repo","../repo","owner/..","owner/repo?x","owner/repo#x","owner/repo\\x","-owner/repo"}) {
                bool rejected=false;try{new GitHubReleaseUpdatePolicy(repository);}catch(ArgumentException){rejected=true;}
                Check(rejected,"reject repository identifier "+(repository??"null"));
            }
            Console.WriteLine("GITHUB_RELEASE_POLICY_PASS "+checks);return 0;
        }catch(Exception error){Console.Error.WriteLine(error);return 1;}
    }
}
