// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Buffers.Binary;
using System.ComponentModel;
using System.IO;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Collections.Generic;
using Microsoft.Win32.SafeHandles;

partial class Loot
{
    // Upright small-cap digits from inventory counts. Stack quantities use
    // different (italic) glyphs. Each row is packed left-to-right, LSB first.
    static readonly int[][] minuteDigits={
        new[]{248,974,774,1539,1539,1537,1539,1539,774,924,504},
        new[]{255,255,60,56,56,56,56,56,56,56,254,255},
        new[]{252,510,487,450,224,224,112,48,1564,1854,1023,16},
        new[]{120,252,510,480,480,224,112,56,126,254,240,480,448,224,224,127,127,31},
        new[]{448,448,480,496,496,504,460,460,454,7671,8191,8191,480,224,224,480,480,480},
        new[]{252,254,126,7,7,15,31,62,60,56,56,56,56,28,28,14,7,3},
        null,
        new[]{6,2046,2046,1539,1539,1536,1536,512,512,768,768,256,384,384,384,192,192,192},
        new[]{62,103,231,231,199,103,111,62,60,124,246,230,199,231,199,239,62},
        new[]{1008,1848,1820,3612,3612,3612,1820,1848,1008,448,224,248,62,30,7}
    };
    static int MinuteDigit(List<Point> ink,int x,int y,int w,int h)
    {
        if(w<4 || w>15 || h<9 || h>22) return -1;
        // The short footer 2 has a diagonal and a full baseline, unlike inventory 1.
        if(w==8 && h==9){
            ReadOnlySpan<byte> two=[60,126,98,96,48,48,8,140,255];
            int hits=0;
            foreach(var p in ink)if((two[p.Y-y] & (1<<(p.X-x)))!=0)hits++;
            if(2*hits>=.87*(ink.Count+31))return 2;
        }
        double best=0,next=0;
        int digit=-1;
        for(int d=0;d<10;d++) {
            var rows=minuteDigits[d==6?9:d];
            int width=0;
            foreach(int row in rows) while(row>=(1<<width)) width++;
            if(Math.Abs(width*.82-w)>3 || Math.Abs(rows.Length*.82-h)>3) continue;
            int both=0,expected=0;
            for(int j=0;j<h;j++) for(int i=0;i<w;i++) {
                int u=(2*i+1)*width/(2*w),v=(2*j+1)*rows.Length/(2*h);
                if(d==6) { u=width-1-u; v=rows.Length-1-v; }
                if((rows[v] & (1<<u))==0) continue;
                expected++;
                if(ink.Contains(new Point(x+i,y+j))) both++;
            }
            double score=2.0*both/(expected+ink.Count);
            if(score>best) { next=best; best=score; digit=d; }
            else next=Math.Max(next,score);
        }
        return best>=.62 && best-next>=.055?digit:-1;
    }

    static readonly Rectangle TimeArea=new Rectangle(1904,1368,104,40);
    static int ReadMinutes(Bitmap tile,bool death)
    {
        if(tile.Size!=TimeArea.Size) return -1;
        // Expect an hourglass, one or two digits and an M, in this order.
        int glass=0,index=0,minutes=0,first=0,top=40,bottom=0;
        var ink=new List<Point>();
        for(int x=0;x<=69;x++) {
            int before=ink.Count;
            if(x<69) for(int y=4;y<36;y++) {
                int g=tile.GetPixel(x,y).G;
                if(death?g<116:g>155) continue;
                if(ink.Count==0) first=x;
                top=Math.Min(top,y);
                bottom=Math.Max(bottom,y);
                ink.Add(new Point(x,y));
            }
            if(ink.Count==0 || ink.Count>before) continue;
            int width=x-first,height=bottom-top+1;

            if(index==0) {
                glass=first;
                if(first<7 || first>40 || width<14 || width>21 || height<20 || height>27) return -1;
            } else {
                if((index==1 && Math.Abs(first-glass-31)>4) || index>2 || (index==2 && minutes==0)) return -1;
                int digit=MinuteDigit(ink,first,top,width,height);
                // A faint ninth column can turn the short 2 into a 1. Check
                // the original stroke contrast, including the surrounding paper.
                if(digit is -1 or 1 && width is >=6 and <=9 && height is 9 or 10){
                    ReadOnlySpan<byte> two=[60,126,98,96,48,48,8,140,255];
                    double score=0;
                    for(int dx=-1;dx<=0;dx++)
                        score=Math.Max(score,(death?1:-1)*TextCorrelation(tile,two,first+dx,top,8,9,pad:1));
                    if(score>=.69)digit=2;
                    else if(score>=.50)return -1;
                }
                if(digit<0) return -1;
                minutes=minutes*10+digit;
            }
            index++;
            ink.Clear(); top=40; bottom=0;
        }
        int left=0,right=0;
        for(int x=71;x<=94;x++) for(int y=12;y<=24;y++) {
            int g=tile.GetPixel(x,y).G;
            if(death?g<116:g>155) continue;
            if(x<82) left++; else right++;
        }
        return ((index==2 && glass>=24) || (index==3 && glass<24)) && left>=12 && right>=12 ? minutes : -1;
    }

    static readonly byte[] failedLetters=Convert.FromBase64String(
        "HDZ+HAAYfhwOM8CD4Dg4nIACgQSDRAIhwgAQEAgCAXEgIHBACEAgRDgACgFB4CAKDAQIHBEIhAgNQKEgCBREQoHAQkICgSAhAQgSBIGEAAA=");
    static bool FailedBanner(Bitmap tile)
    {
        int hits=0;
        for(int x=20;x<500;x+=40) {
            var c=tile.GetPixel(x,18);
            // Allow dark red (74-76 in 32:9 footage). Still require red dominance and the failed glyphs.
            if(c.R>=68 && c.R>c.G+35 && c.R>c.B+35) hits++;
        }
        return hits>=10 && (MatchesEndText(tile,failedLetters,21,37,125,5,3,false) ||
            MatchesEndText(tile,tallFailed,21,37,132,5,3,false) ||
            (Native1050(tile) && MatchesEndText(tile,xp1050,21,37,132,5,3,false)));
    }

    // Preserve the original tracker record for older versions and log recovery.
    // Only the run confirmed in this process can receive a new time.
    Expedition timedRun;
    DateTime timeDeadline,nextTimeCheck;
    int pendingMinutes=-1;
    DialogResult pendingOutcome;

    static string TimeFile(string folder,string id) { return Path.Combine(folder,id+".minutes"); }
    static void LoadGameTime(string folder,Expedition run)
    {
        if(SavedGameTime(TimeFile(folder,run.id)) is int minutes)run.minutes=minutes;
    }

    static int? SavedGameTime(string file){
        try {
            if(File.Exists(file))return ParseGameTime(File.ReadAllText(file));
        } catch(IOException) { }
          catch(UnauthorizedAccessException) { }
        return null;
    }

    static int? ParseGameTime(string text)=>int.TryParse(text,out int minutes) && minutes is >=0 and <=99?minutes:null;

    [DllImport("kernel32.dll",EntryPoint="CreateFileW",ExactSpelling=true,CharSet=CharSet.Unicode,SetLastError=true)]
    static extern SafeFileHandle OpenNativeHandle(string path,uint access,uint share,IntPtr security,
        uint disposition,uint flags,IntPtr template);

    [DllImport("kernel32.dll",ExactSpelling=true,SetLastError=true)]
    [return:MarshalAs(UnmanagedType.Bool)]
    static extern bool SetFileInformationByHandle(SafeFileHandle file,int infoClass,[In] byte[] info,int size);

    static bool ArchiveMalformedGameTime(string file){
        const uint read=0x80000000,delete=0x00010000,openExisting=3,openReparsePoint=0x00200000;
        const int fileNotFound=2,fileRenameInfo=3;
        // Deny competing writes and renames while checking the same handle
        // that will be renamed. A missing file needs no backup.
        using var handle=OpenNativeHandle(file,read|delete,0,IntPtr.Zero,openExisting,openReparsePoint,IntPtr.Zero);
        if(handle.IsInvalid){
            int error=Marshal.GetLastPInvokeError();
            if(error==fileNotFound)return true;
            throw new IOException("Could not open game time for recovery.",new Win32Exception(error));
        }
        if((File.GetAttributes(handle)&(FileAttributes.ReparsePoint|FileAttributes.Directory))!=0)
            throw new IOException("Game time recovery requires a regular file.");
        using var stream=new FileStream(handle,FileAccess.Read);
        if(stream.Length>4096)throw new IOException("Game time file is too large to inspect for recovery.");
        using var reader=new StreamReader(stream);
        if(ParseGameTime(reader.ReadToEnd()).HasValue)return false;

        string backup=file+"."+Guid.NewGuid().ToString("N")+".corrupt.bak";
        var name=MemoryMarshal.AsBytes(backup.AsSpan());
        // FILE_RENAME_INFO starts with zeroed flags and a null RootDirectory.
        int lengthOffset=IntPtr.Size*2;
        int nameOffset=lengthOffset+sizeof(uint);
        var info=new byte[nameOffset+name.Length+sizeof(char)];
        BinaryPrimitives.WriteInt32LittleEndian(info.AsSpan(lengthOffset),name.Length);
        name.CopyTo(info.AsSpan(nameOffset));
        if(!SetFileInformationByHandle(handle,fileRenameInfo,info,info.Length))
            throw new IOException("Could not archive malformed game time.",new Win32Exception(Marshal.GetLastPInvokeError()));
        return true;
    }

    void ReadClock(bool death)
    {
        // Keep the local clock on smaller layouts without a tested XP footer.
        int aspect=preparedDisplay.Width*9;
        if(aspect!=preparedDisplay.Height*16 && aspect!=preparedDisplay.Height*32 &&
           DisplayScale(preparedDisplay)<.9f)return;
        var a=TimeArea;
        using(var tile=new Bitmap(a.Width,a.Height)) {
            int minutes=ReadRaidTile(a,tile,b=>ReadMinutes(b,death),-1);
            if(GetForegroundWindow()!=gameWindow) minutes=-1;
            var outcome=death?DialogResult.No:DialogResult.Yes;
            if(minutes>=0 && pendingMinutes==minutes && pendingOutcome==outcome) {
                if(timedRun!=null) ApplyGameTime(minutes);
                else confirmedMinutes=minutes;
            } else confirmedMinutes=-1;
            pendingMinutes=minutes;
            pendingOutcome=outcome;
        }
    }

    int confirmedMinutes=-1;
    void BeginClock(Expedition run,DialogResult result)
    {
        timedRun=run;
        timeDeadline=DateTime.UtcNow.AddMinutes(2);
        if(pendingOutcome==result && confirmedMinutes>=0) ApplyGameTime(confirmedMinutes);
        else pendingMinutes=-1;
    }

    void CheckLateClock()
    {
        var now=DateTime.UtcNow;
        if(timedRun==null || now<nextTimeCheck || !automatic.Checked || !hud.locked || !Enabled) return;
        nextTimeCheck=now.AddMilliseconds(350);
        if(now>timeDeadline) { timedRun=null; return; }
        if(!PrepareDisplay() || !RaidDisplay(preparedDisplay)) return;
        var a=ExtractionArea;
        if(extractionTile==null) extractionTile=new Bitmap(a.Width,a.Height);
        bool death=timedRun.result=="Died";
        if(ReadRaidTile(a,extractionTile,b=>death?FailedBanner(b):IsExtractionScreen(b))) {
            if(GetForegroundWindow()!=gameWindow)return;
            if(death && pendingPreview==timedRun)deathXp=true;
            ReadClock(death);
        }
        else pendingMinutes=-1;
    }

    void ApplyGameTime(int minutes)
    {
        var run=timedRun;
        timedRun=null;
        clockAttempts=3;
        WriteGameTime(run,minutes,ReportRetry.Automatic);
    }

    void WriteGameTime(Expedition run,int minutes,ReportRetry mode)
    {
        if(run==null)return;
        if(mode==ReportRetry.Automatic && (!reported || run.id!=Path.GetFileNameWithoutExtension(lastReport)))return;
        var record=run.Record();
        var row=journal.Find(r=>r.Record()==record);
        if(row==null && mode==ReportRetry.Automatic)return;
        retryClock.Remove(run);
        string sidecar=TimeFile(reportFolder,run.id);
        string temp=sidecar+"."+Guid.NewGuid().ToString("N")+".tmp";
        try {
            File.WriteAllText(temp,minutes.ToString(System.Globalization.CultureInfo.InvariantCulture));
            try { File.Move(temp,sidecar); }
            catch(IOException ex) when(mode==ReportRetry.Switching && (ex.HResult&0xffff) is 80 or 183){
                if(!ArchiveMalformedGameTime(sidecar))return;
                File.Move(temp,sidecar); // A result published in the meantime still wins.
            }
        } catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){
            if(SavedGameTime(sidecar)==null){
                retryClock[run]=minutes;
            }
            WriteLog("GAME TIME ERROR  "+ex.Message);
            return;
        } finally {
            try{File.Delete(temp);}catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){}
        }
        try {
            // Only the minutes file changed. Reloading a locked history would empty Atlas.
            run.minutes=minutes;
            if(row==null)return;
            row.minutes=minutes;
            lifetime=new ExtractionStats(System.Linq.Enumerable.Reverse(journal));
            RefreshStats();
            // The initial save queues its PNG after applying an already confirmed clock.
            if(!savingRun)QueuePng(Path.Combine(reportFolder,run.id+".png"),run,EarlierRaids(run));
            WriteLog("GAME TIME  "+run.id+" "+minutes+"m");
            if(run==detailRun && raidReport is {IsDisposed:false,HasCard:true}) raidReport.ReplaceCard(LastOverlayCard());
        } catch(Exception ex) { WriteLog("GAME TIME ERROR  "+ex.Message); }
    }
}
