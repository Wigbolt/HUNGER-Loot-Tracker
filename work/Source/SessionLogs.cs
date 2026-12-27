// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.IO;
using System.Linq;

partial class Loot {
    // Writers only. Keep the existing latest files for support scripts.
    static readonly SessionDirectory sessionDir=new();
    sealed class SessionDirectory {
        string path;
        public string Value {
            get {
                // One attempt per request. A failed initialization leaves no cached error.
                lock(this)return path??=CreateSession();
            }
        }
    }
    static string CreateSession(){
        var root=Directory.CreateDirectory(Path.Combine(Path.GetDirectoryName(positionFile),"Logs","Sessions"));
        string name=DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff")+"-"+Environment.ProcessId;
        var current=root.CreateSubdirectory(name);
        foreach(var old in root.GetDirectories().Where(d=>d.Name!=name &&
            (d.Attributes&FileAttributes.ReparsePoint)==0 &&
            System.Text.RegularExpressions.Regex.IsMatch(d.Name,@"^\d{8}-\d{9}-\d+$"))
            .OrderByDescending(d=>d.Name).Skip(7)){
            try{
                foreach(var f in old.GetFiles("Overlay-*.txt"))f.Delete();
                old.Delete(false);
            }catch(Exception e) when(e is IOException or UnauthorizedAccessException){}
        }
        return current.FullName;
    }
    static void ArchiveLog(string path){
        File.Copy(path,Path.Combine(sessionDir.Value,Path.GetFileName(path)),true);
    }
}
