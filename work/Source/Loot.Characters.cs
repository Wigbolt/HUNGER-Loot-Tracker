// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32.SafeHandles;

partial class Loot {
    static CharacterProfiles characters;
    static SafeFileHandle activeFolder;
    internal static readonly string[] CharacterRoster=CharacterProfiles.Roster.ToArray();
    static string CharacterRoot=>characters?.DataRoot??Path.GetDirectoryName(positionFile);
    internal bool NeedsCharacter=>characters is {Active:null};
    internal string[] CharacterNames=>characters?.Profiles.Select(profile=>profile.Name).ToArray()??[];
    internal string ActiveCharacterName=>characters?.Active?.Name??"";

    static bool CharacterFileError(Exception e)=>e is IOException or UnauthorizedAccessException or
        InvalidDataException or JsonException or System.Security.SecurityException;

    static bool LoadCharacters(string expectedId,bool interactive){
        try {
            var next=CharacterProfiles.Load(Path.GetDirectoryName(positionFile));
            if(expectedId!=null && next.ActiveId!=expectedId)
                throw new InvalidDataException("Character selection changed during restart.");
            // Hold the profile directory open across background writes. Without
            // this guard a moved folder can be recreated by the next log write.
            SafeFileHandle folder=null;
            if(next.ActiveId!=CharacterProfiles.LegacyId){
                const uint listDirectory=1,openExisting=3,backupSemantics=0x02000000,openReparsePoint=0x00200000;
                folder=OpenNativeHandle(next.DataRoot,listDirectory,(uint)FileShare.ReadWrite,IntPtr.Zero,
                    openExisting,backupSemantics|openReparsePoint,IntPtr.Zero);
                if(folder.IsInvalid || (File.GetAttributes(folder)&(FileAttributes.Directory|FileAttributes.ReparsePoint))!=FileAttributes.Directory){
                    folder.Dispose();
                    throw new IOException("Could not hold the active character directory open.");
                }
            }
            activeFolder?.Dispose();
            activeFolder=folder;
            characters=next;
            return true;
        } catch(Exception e) when(CharacterFileError(e)){
            WarnOnce("Character profiles",e);
            if(interactive)MessageBox.Show(e is CharacterProfiles.MissingFolder?e.Message:
                "Buddy could not open the saved character selection. Close any program using the character files and try again. "+
                "If the list is missing, damaged, or from an earlier preview, restore a compatible characters.json from your backup.",
                Brand,MessageBoxButtons.OK,MessageBoxIcon.Warning);
            return false;
        }
    }

    internal bool CharacterSwitchBlocked=>UpdateInRaid || ending || savingRun || arrival!=null ||
        cycle.Phase is EntryPhase.Searching or EntryPhase.Found or EntryPhase.Loading || (!reported && readyForBag);

    // The replacement can acknowledge that it holds the correct process handle
    // without loading settings, resolving data paths or starting any tracker UI.
    const string CharacterRestartFlag="--switch-character";
    const string CharacterReadyPrefix=@"Local\HungerLootTracker.CharacterReady.";
    const string CharacterCommitPrefix=@"Local\HungerLootTracker.CharacterCommit.";
    static void StartCharacterRestart(string exe,string id,Action commit){
        string token=Guid.NewGuid().ToString("N");
        using var ready=new EventWaitHandle(false,EventResetMode.ManualReset,CharacterReadyPrefix+token);
        using var committed=new EventWaitHandle(false,EventResetMode.ManualReset,CharacterCommitPrefix+token);
        var info=new ProcessStartInfo(exe) {
            UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Path.GetDirectoryName(exe)
        };
        info.ArgumentList.Add(CharacterRestartFlag);
        info.ArgumentList.Add(Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        info.ArgumentList.Add(token);
        info.ArgumentList.Add(id);
        using var child=Process.Start(info)??throw new InvalidOperationException("Buddy did not restart.");
        AwaitUpdated(child,ready,30);
        try { commit(); }
        catch {
            // Release the waiting child with a cancellation while the old UI stays open.
            ready.Reset();
            throw;
        } finally { committed.Set(); }
    }

    static string WaitForCharacterParent(string[] args){
        if(args.Length!=4 || args[0]!=CharacterRestartFlag ||
           !int.TryParse(args[1],out int pid) || pid<=0 || pid==Environment.ProcessId ||
           args[2]==CharacterProfiles.LegacyId || !CharacterProfiles.ValidId(args[2]) ||
           !CharacterProfiles.ValidId(args[3]))return null;
        try {
            using var ready=EventWaitHandle.OpenExisting(CharacterReadyPrefix+args[2]);
            using var committed=EventWaitHandle.OpenExisting(CharacterCommitPrefix+args[2]);
            using var parent=Process.GetProcessById(pid);
            _=parent.SafeHandle; // Bind the handle before the parent can exit.
            ready.Set();
            if(!committed.WaitOne(30000) || !ready.WaitOne(0))return null;
            parent.WaitForExit();
            return args[3];
        } catch(Exception e) when(e is WaitHandleCannotBeOpenedException or System.ComponentModel.Win32Exception or
            ArgumentException or InvalidOperationException or UnauthorizedAccessException){
            WarnOnce("Character restart",e);
            return null;
        }
    }

    void FlushCharacterWrites(){
        // Retry known pending sidecars and stash saves before discarding their
        // in-memory payloads. Normal FormClosed drains diagnostics again.
        FlushReportWrites(ReportRetry.Switching);
        FlushPng();
        hubPerf.Drain();
        long now=Environment.TickCount64;
        generalSave?.Retry(hubPerf,now,immediate:true);
        weaponSave?.Retry(hubPerf,now,immediate:true);
        hubPerf.Drain();
        RecoverStorage();
        if(generalSave?.Status==StorageSave.State.Failed || weaponSave?.Status==StorageSave.State.Failed ||
           PendingReportWrites)
            throw new IOException("Character data could not finish saving.");
    }

    internal void ChooseCharacter(string hero){
        var before=characters;
        if(before==null || !CharacterProfiles.Roster.Contains(hero) || before.Active?.Name==hero ||
           !CanChangeCharacter())return;
        if(before.Find(hero) is not null){
            ApplyCharacterChange(before,()=>before.Select(hero));
            return;
        }
        bool unassigned=before.Active==null;
        string question=before.FirstAssignment?$"Is {hero} your first character?":
            unassigned?$"Play as {hero}?":$"Add and play as {hero}?";
        string details=before.FirstAssignment?$"{hero} will inherit any stash, raid history, crafting plans and personal trader data already saved by Buddy.":
            unassigned?$"{hero} will start with empty character data.":$"{hero} will start with empty character data. Buddy will restart.";
        if(ConfirmCharacter(hero,question,details) && CanChangeCharacter())
            ApplyCharacterChange(before,()=>before.Add(hero));
    }

    internal void DeleteCharacter(string hero){
        var before=characters;
        if(before?.Find(hero)==null || !CanChangeCharacter())return;
        string details="The slot will be removed. Its saved data will be archived on this PC.";
        if(before.Active?.Name==hero){
            var remaining=before.Profiles.FirstOrDefault(p=>p.Name!=hero);
            details+=remaining==null?" Buddy will restart at character selection.":$" Buddy will restart as {remaining.Name}.";
        }
        if(ConfirmCharacter(hero,$"Remove {hero}?",details,remove:true) && CanChangeCharacter())
            ApplyCharacterChange(before,()=>before.Remove(hero));
    }

    bool CanChangeCharacter(){
        if(!CharacterSwitchBlocked)return true;
        MessageBox.Show(this,"Finish the current raid before changing characters.",
            Brand,MessageBoxButtons.OK,MessageBoxIcon.Information);
        return false;
    }

    bool ConfirmCharacter(string hero,string question,string details,bool remove=false){
        using var dialog=ReportWindow("Characters",542,208);
        dialog.AccessibleName=question;
        dialog.AccessibleDescription=details;
        dialog.StartPosition=FormStartPosition.CenterParent;
        dialog.TopMost=false;
        dialog.Paint+=(_,e)=>{
            var bounds=new System.Drawing.Rectangle(18,18,104,172);
            DrawHeroImage(e.Graphics,bounds,hero);
            using var outline=new System.Drawing.Pen(LandingEdge);
            e.Graphics.DrawRectangle(outline,bounds);
            AtlasTitle(e.Graphics,question,new(144,17,378,36),22);
            TextRenderer.DrawText(e.Graphics,details,LandingCopy,new System.Drawing.Rectangle(144,62,378,80),
                AtlasSoft,TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|TextFormatFlags.WordBreak);
        };
        var no=ReportButton(dialog,"Cancel",260,152,106);
        var yes=ReportButton(dialog,(remove?"Remove ":"Add ")+hero,378,152,144,!remove);
        yes.DialogResult=DialogResult.Yes;
        no.DialogResult=DialogResult.No;
        dialog.AcceptButton=dialog.CancelButton=no;
        dialog.ActiveControl=no;
        return dialog.ShowDialog(this)==DialogResult.Yes;
    }

    void ApplyCharacterChange(CharacterProfiles before,Func<CharacterProfiles> createNext){
        bool restart;
        try {
            var next=createNext();
            restart=next.ActiveId!=before.ActiveId;
            if(restart){
                before.PrepareActiveDirectory();
                FlushCharacterWrites();
                StartCharacterRestart(Application.ExecutablePath,next.ActiveId,()=>SaveCharacterSelection(before,next));
            }else characters=SaveCharacterSelection(before,next);
        } catch(Exception e) when(CharacterFileError(e) || e is InvalidOperationException or
            System.ComponentModel.Win32Exception or TimeoutException){
            WarnOnce("Change character",e);
            string message=e is CharacterProfiles.MissingFolder?e.Message:
                generalSave?.Status==StorageSave.State.Failed || weaponSave?.Status==StorageSave.State.Failed ?
                "Buddy could not save your stash. Close any program using the stash files and try again. "+
                "If the problem persists, complete a fresh stash scan before switching characters.":
                "Buddy could not apply the character change. Close any program using your Buddy files and try again.";
            MessageBox.Show(this,message,
                Brand,MessageBoxButtons.OK,MessageBoxIcon.Warning);
            return;
        }
        if(restart){Close();return;}
        LayoutHome();
        if(before.Active==null)CharacterChosen();
    }

    static CharacterProfiles SaveCharacterSelection(CharacterProfiles before,CharacterProfiles next){
        // Reopening preferences must succeed before publishing the replacement's
        // selection. This check reads the current file without changing preferences.
        if(before.ActiveId!=next.ActiveId || before.Active==null)_=SetupStore.Load(SetupPath);
        return before.Save(next);
    }
}
