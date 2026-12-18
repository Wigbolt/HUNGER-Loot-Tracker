// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Wigbolt
using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;

partial class Loot
{
    const int PackageLimit=128*1024*1024;
    static bool ValidDigest(string value)
    {
        return Regex.IsMatch(value??"", @"\Asha256:[0-9a-f]{64}\z");
    }
    static bool AssetHost(Uri uri)
    {
        return uri.Scheme=="https" && uri.IsDefaultPort && uri.UserInfo=="" &&
            (uri.Host=="github.com" || uri.Host=="release-assets.githubusercontent.com" ||
             uri.Host=="objects.githubusercontent.com");
    }
    static void CopyBounded(Stream source,Stream target,long expected,Action<string> progress)
    {
        if(expected>PackageLimit || expected==0) throw new InvalidDataException();
        int total=0,last=0,n;
        var buffer=new byte[65536];
        var timer=Stopwatch.StartNew();
        while((n=source.Read(buffer,0,buffer.Length))>0) {
            total+=n;
            if(total>PackageLimit || timer.Elapsed.TotalSeconds>300) throw new InvalidDataException();
            target.Write(buffer,0,n);
            if(progress!=null && total-last>=262144) {
                last=total;
                progress(expected>0?"Downloading   /   "+(100L*total/expected)+"%":
                    "Downloading   /   "+(total/1024)+" KB");
            }
        }
        if(total==0 || (expected>0 && expected!=total)) throw new InvalidDataException();
    }
    static void DownloadPackage(Uri uri,Stream output,Action<string> progress)
    {
        for(int i=0;i<5 && AssetHost(uri);i++) {
            var request=(HttpWebRequest)WebRequest.Create(uri);
            request.UserAgent="HUNGER-Loot-Tracker";
            request.AllowAutoRedirect=false;
            request.Timeout=request.ReadWriteTimeout=15000;
            using(var response=(HttpWebResponse)request.GetResponse()) {
                int status=(int)response.StatusCode;
                if(status==301 || status==302 || status==303 || status==307 || status==308) {
                    uri=new Uri(uri,response.Headers["Location"]);
                    continue;
                }
                if(status!=200) throw new InvalidDataException();
                using(var stream=response.GetResponseStream())
                    CopyBounded(stream,output,response.ContentLength,progress);
                return;
            }
        }
        throw new InvalidDataException();
    }
    static void VerifyPackage(Stream zip,string digest,string version,Stream output)
    {
        zip.Position=0;
        using(var sha=SHA256.Create()) {
            string hash=BitConverter.ToString(sha.ComputeHash(zip)).Replace("-","").ToLowerInvariant();
            if(!ValidDigest(digest) || digest!="sha256:"+hash) throw new InvalidDataException();
        }
        zip.Position=0;
        using(var archive=new ZipArchive(zip,ZipArchiveMode.Read,true)) {
            ZipArchiveEntry executable=null;
            foreach(var entry in archive.Entries) {
                if(!Array.Exists(PackagePrefixes,p=>entry.FullName==p+version+".exe"))continue;
                if(executable!=null) throw new InvalidDataException();
                executable=entry;
            }
            if(executable==null || executable.Length>PackageLimit) throw new InvalidDataException();
            using(var input=executable.Open()) CopyBounded(input,output,executable.Length,null);
        }
    }
    static void InstallUpdate(string tag,string digest,Uri uri,string exe,Action<string> progress)
    {
        var version=ReleaseVersion(tag);
        if(version==null || version<=ReleaseVersion(System.Windows.Forms.Application.ProductVersion) ||
           !ValidDigest(digest)) throw new InvalidDataException();
        string number=tag.TrimStart('v');
        if(uri==null || !AssetHost(uri))throw new InvalidDataException();
        string staged=Path.Combine(Path.GetDirectoryName(exe),"LootTracker-"+Guid.NewGuid().ToString("N")+".exe");
        using(var zip=new FileStream(Path.Combine(Path.GetTempPath(),Path.GetRandomFileName()),
            FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None,65536,FileOptions.DeleteOnClose)) {
            DownloadPackage(uri,zip,progress);
            progress("Checking SHA-256 and executable version…");
            using(var file=new FileStream(staged,FileMode.CreateNew,FileAccess.Write,FileShare.None)) {
                try { VerifyPackage(zip,digest,number,file); }
                catch { file.Close(); File.Delete(staged); throw; }
            }
        }
        try {
            var info=FileVersionInfo.GetVersionInfo(staged);
            if(info.ProductVersion!=number || info.CompanyName!="Wigbolt" || info.ProductName is not ("HUNGER Loot Tracker" or "HUNGER Buddy"))
                throw new InvalidDataException();
            progress("Checking desktop runtime…");
            CheckRuntime(staged);
            progress("Starting "+tag+"…");
            ReplaceAndStart(exe,staged,StartUpdated);
        } finally { if(File.Exists(staged)) File.Delete(staged); }
    }
    // Invoke only on a verified, staged candidate before swapping either file.
    static void CheckRuntime(string path)
    {
        var info=new ProcessStartInfo(path,"--runtime-probe") {
            UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Path.GetDirectoryName(path)
        };
        info.EnvironmentVariables["DOTNET_DISABLE_GUI_ERRORS"]="1";
        using(var probe=Process.Start(info)) {
            if(probe==null) throw new NotSupportedException();
            if(!probe.WaitForExit(15000)) {
                if(!probe.HasExited)probe.Kill();
                probe.WaitForExit(2000);
                throw new TimeoutException();
            }
            if(probe.ExitCode!=62)throw new NotSupportedException("Startup check failed");
        }
    }
    static void ReplaceAndStart(string exe,string staged,Action<string> launch)
    {
        string backup=exe+".previous-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,8)+".bak";
        File.Replace(staged,exe,backup);
        try { launch(exe); }
        catch {
            // The backup can still be mapped by this process. Restore from a copy.
            string restore=exe+"."+Guid.NewGuid().ToString("N")+".restore";
            File.Copy(backup,restore,false);
            try { File.Replace(restore,exe,null); }
            finally { if(File.Exists(restore)) File.Delete(restore); }
            throw;
        }
    }
    const string ReadyPrefix=@"Local\HungerLootTracker.Ready.";
    static void StartUpdated(string exe)
    {
        string token=Guid.NewGuid().ToString("N");
        using(var ready=new EventWaitHandle(false,EventResetMode.ManualReset,ReadyPrefix+token))
        using(var child=Process.Start(new ProcessStartInfo(exe,"--updated "+token) {
            UseShellExecute=true, WorkingDirectory=Path.GetDirectoryName(exe)
        })) {
            if(child==null) throw new InvalidOperationException();
            for(int i=0;i<150;i++) {
                if(ready.WaitOne(200)) return;
                if(child.HasExited) break;
            }
            throw new InvalidOperationException("Updated launcher did not start.");
        }
    }
    static bool RestartRequested(string[] args)
    {
        return args.Length==2 && args[0]=="--updated" && Regex.IsMatch(args[1],@"\A[0-9a-f]{32}\z");
    }
}
