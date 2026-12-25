// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
// Compiled beside isolated copies of the release selector and installer.
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Forms;

partial class Loot {
    static readonly string positionFile=Path.Combine(Environment.CurrentDirectory,"position.txt");
    static string target;
    static byte[] payload;
    static bool failStart,started;
    static string Digest(byte[] bytes)=>"sha256:"+Convert.ToHexStringLower(SHA256.HashData(bytes));
    static void Check(bool ok,string message){
        if(!ok)throw new Exception(message);
    }
    static void Reject(Action action){
        try{action();}catch(InvalidDataException){return;}
        throw new Exception("Invalid update accepted");
    }
    static void LocalDownload(Uri uri,Stream output,Action<string> progress){
        Check(uri.Host=="github.com" && uri.AbsolutePath.EndsWith("/LootTracker-"+target+"-win-x64.zip"),"Asset path");
        CopyBounded(new MemoryStream(payload),output,payload.Length,progress);
    }
    static void LocalStart(string path){
        if(failStart)throw new TimeoutException("Simulated launch failure");
        started=true;
    }
    static MemoryStream FixtureFeed(string digest){
        object ReleaseRow(string tag,bool draft=false){
            var name="LootTracker-"+tag.Substring(1)+"-win-x64.zip";
            var url="https://github.com/Wigbolt/HUNGER-Loot-Tracker/releases/download/"+tag+"/"+name;
            return new {tag_name=tag,draft,prerelease=tag.Contains("-rc."),assets=new[]{new{name,state="uploaded",digest,browser_download_url=url}}};
        }
        return new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(new[]{
            ReleaseRow("v1.0.1",true),ReleaseRow("v"+target),ReleaseRow("v1.0.0-rc.163"),ReleaseRow("v1.0.0-rc.140")}));
    }
    static void Bounds(){
        const int mib=1024*1024;
        foreach(int size in new[]{32*mib-1,32*mib,32*mib+1,PackageLimit,PackageLimit+1}.Distinct()){
            using var input=new MemoryStream(new byte[size]);
            void Copy(){input.Position=0;CopyBounded(input,Stream.Null,size,null);}
            using var zip=new MemoryStream();
            using(var archive=new ZipArchive(zip,ZipArchiveMode.Create,true)){
                using var output=archive.CreateEntry("LootTracker-1.0.0.exe",CompressionLevel.Fastest).Open();
                input.Position=0;
                input.CopyTo(output);
            }
            void Verify()=>VerifyPackage(zip,Digest(zip.ToArray()),"1.0.0",Stream.Null);
            if(size>PackageLimit){Reject(Copy);Reject(Verify);}
            else{Copy();Verify();}
            Console.WriteLine($"bytes={size} ZIP-stream/EXE-entry={(size>PackageLimit?"rejected":"accepted")}");
        }
    }
    static void Main(string[] args){
        Check(Path.GetFileName(Environment.CurrentDirectory)=="isolated-profile" &&
            !Directory.EnumerateFileSystemEntries(Environment.CurrentDirectory).Any(),"Expected empty scratch profile");
        target=args[2];
        var current=Application.ProductVersion;
        Check(current==args[1],"Installed metadata "+current);
        var original=File.ReadAllBytes(args[0]);
        var hash=Digest(original);
        using var feed=FixtureFeed(hash);
#if MODERN
        var tag=SelectUpdate(feed,current,out var digest,out var uri,out _);
        void Install(string version,string sha)=>InstallUpdate(version,sha,uri,path,_=>{});
#else
        var tag=SelectUpdate(feed,current,out var digest);
        void Install(string version,string sha)=>InstallUpdate(version,sha,path,_=>{});
#endif
        Check(tag=="v"+target && digest==hash,"Feed selection");
        Check(FindUpdate(FixtureFeed(hash),target)==null && FindUpdate(FixtureFeed(hash),"1.0.1")==null,"Downgrade feed");
        File.WriteAllText(path,"previous");
        Directory.CreateDirectory("Reports");
        File.WriteAllText("Reports/history.txt","Run-20261219-171647-509-7374|Died|3044|29|317|True");
        File.WriteAllText("quick-setup.json","{\"Market\":false,\"Hidden\":[\"Cook\"]}");
        File.WriteAllText("wishlist.json","{\"Sharp Screws\":{\"Crafts\":2}}");
        File.WriteAllText(positionFile,"48\r\n60\r\n");
        var data=new[]{"Reports/history.txt","quick-setup.json","wishlist.json",positionFile};
        var expected=data.Select(File.ReadAllBytes).ToArray();
        void Unchanged(){
            for(int i=0;i<data.Length;i++)Check(File.ReadAllBytes(data[i]).SequenceEqual(expected[i]),data[i]);
        }
        payload=original;
        Reject(()=>Install("v"+current,digest));
        Reject(()=>Install("v1.0.0-rc.1",digest));
        Reject(()=>Install(tag,"sha256:"+new string('0',64)));
        payload=(byte[])original.Clone();
        payload[100]^=1;
        Reject(()=>Install(tag,digest));
        Check(!started && File.ReadAllText(path)=="previous","Rejected package replaced the launcher");
        payload=original;
        failStart=true;
        try{Install(tag,digest);throw new Exception("Missing rollback");}catch(TimeoutException){}
        Check(File.ReadAllText(path)=="previous","Rollback");
        Unchanged();
        failStart=false;
        Install(tag,digest);
        using var archive=ZipFile.OpenRead(args[0]);
        using var exe=archive.GetEntry("LootTracker-"+target+".exe").Open();
        Check(started && SHA256.HashData(exe).SequenceEqual(SHA256.HashData(File.ReadAllBytes(path))),"Swap");
        Unchanged();
        Console.WriteLine($"PASS {current} to {tag} limit={PackageLimit} equal/older, corrupt, digest, rollback, swap, four file hashes");
        Bounds();
    }
    static readonly string path=Path.Combine(Environment.CurrentDirectory,"test-launcher.exe");
}
