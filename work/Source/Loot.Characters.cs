// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Windows.Forms;

partial class Loot {
    static CharacterProfiles characters;
    static string CharacterRoot=>characters?.DataRoot??Path.GetDirectoryName(positionFile);
    internal string ActiveCharacterName=>characters?.Active.Name??CharacterProfiles.DefaultName;

    static bool CharacterFileError(Exception e)=>e is IOException or UnauthorizedAccessException or
        InvalidDataException or JsonException or System.Security.SecurityException;

    static bool LoadCharacters(string expectedId,bool interactive){
        try {
            var next=CharacterProfiles.Load(Path.GetDirectoryName(positionFile));
            if(expectedId!=null && next.Active.Id!=expectedId)
                throw new InvalidDataException("Character selection changed during restart.");
            next.PrepareActiveDirectory();
            characters=next;
            return true;
        } catch(Exception e) when(CharacterFileError(e)){
            WarnOnce("Character profiles",e);
            if(interactive)MessageBox.Show(
                "Buddy could not open the saved character selection. Close any program using the character files and try again. "+
                "If the list is missing or damaged, restore characters.json from your backup.",
                Brand,MessageBoxButtons.OK,MessageBoxIcon.Warning);
            return false;
        }
    }

    bool CharacterSwitchBlocked=>UpdateInRaid || ending || savingRun ||
        arrival!=null || cycle.Phase is EntryPhase.Found or EntryPhase.Loading || (!reported && readyForBag);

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
        if(retryDetails is { } details)WriteDetails(details);
        if(retryClock is { } clock)WriteGameTime(clock,retryMinutes);
        FlushPng();
        hubPerf.Drain();
        long now=Environment.TickCount64;
        generalSave?.Retry(hubPerf,now,immediate:true);
        weaponSave?.Retry(hubPerf,now,immediate:true);
        hubPerf.Drain();
        RecoverStorage();
        if(generalSave?.Status==StorageSave.State.Failed || weaponSave?.Status==StorageSave.State.Failed ||
           retryDetails!=null || retryClock!=null)
            throw new IOException("Character data could not finish saving.");
    }

    internal void ManageCharacters(){
        if(!LoadCurrentCharacterList())return;
        string activeId=characters.Active.Id;
        using var dialog=ReportWindow(Brand+"  /  Characters",516,418);
        dialog.StartPosition=FormStartPosition.CenterParent;
        dialog.TopMost=false;
        var list=new ListBox { Bounds=new(25,142,466,124),BackColor=AtlasRail,ForeColor=AtlasPaper,
            AccessibleName="Saved characters",IntegralHeight=false,BorderStyle=BorderStyle.None,
            DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=31 };
        var active=CharacterLabel("",24,85,468,49);
        var selection=CharacterLabel("",24,274,468,41);
        var notice=CharacterLabel("",24,321,468,33);
        dialog.Controls.AddRange([active,list,selection,notice]);
        var add=ReportButton(dialog,"Add character",24,364,123);
        var rename=ReportButton(dialog,"Rename",155,364,83);
        var close=ReportButton(dialog,"Close",246,364,70);
        var activate=ReportButton(dialog,"Switch & restart",324,364,168,true);
        activate.UseMnemonic=false;
        close.DialogResult=DialogResult.Cancel;
        dialog.CancelButton=close;
        dialog.ActiveControl=list;
        dialog.Paint+=(_,e)=>{
            AtlasTitle(e.Graphics,"Characters",new(24,12,468,40),29);
            DashText(e.Graphics,"Choose your character before opening your stash or starting a raid.",
                new(24,55,468,26),14,AtlasSoft);
            DashBox(e.Graphics,new(24,141,468,126),AtlasRail,AtlasRule,2);
        };
        list.DrawItem+=(_,e)=>{
            if(e.Index<0)return;
            var item=(CharacterListItem)list.Items[e.Index];
            bool selected=(e.State&DrawItemState.Selected)!=0;
            using var background=new SolidBrush(selected?Color.FromArgb(69,55,40):AtlasRail);
            e.Graphics.FillRectangle(background,e.Bounds);
            var name=new Rectangle(e.Bounds.X+10,e.Bounds.Y,e.Bounds.Width-84,e.Bounds.Height);
            DashText(e.Graphics,item.Profile.Name,name,15,selected?AtlasGold:AtlasPaper);
            if(item.Active)DashText(e.Graphics,"Active",new(e.Bounds.Right-64,e.Bounds.Y,54,e.Bounds.Height),
                13,AtlasGold,right:true);
            if((e.State&DrawItemState.Focus)!=0)ControlPaint.DrawFocusRectangle(e.Graphics,
                Rectangle.Inflate(e.Bounds,-2,-2),AtlasGold,background.Color);
        };
        string error=null;
        CharacterProfile Selected()=> (list.SelectedItem as CharacterListItem)?.Profile;
        void RefreshActions(){
            var selected=Selected();
            rename.Enabled=selected!=null;
            bool blocked=CharacterSwitchBlocked;
            activate.Enabled=selected!=null && selected.Id!=activeId && !blocked;
            active.Text="Active character  ·  "+ActiveCharacterName;
            selection.Text=selected is { } && selected.Id!=activeId?"Selected  ·  "+selected.Name:"";
            notice.Text=error??(blocked?"Finish the current raid before switching characters.":
                "Buddy remembers your selection. Switching restarts Buddy.");
        }
        void FillList(string selectId){
            list.BeginUpdate();
            try {
                list.Items.Clear();
                foreach(var profile in characters.Profiles)
                    list.Items.Add(new CharacterListItem(profile,profile.Id==activeId));
                for(int i=0;i<list.Items.Count;i++)
                    if(((CharacterListItem)list.Items[i]).Profile.Id==selectId){list.SelectedIndex=i;break;}
            } finally { list.EndUpdate(); }
            RefreshActions();
        }
        void Edit(CharacterProfile profile){
            if(EditCharacterName(dialog,profile) is not string name)return;
            try {
                characters=profile==null?characters.Add(name,out profile):characters.Rename(profile.Id,name);
                error=null;
                FillList(profile.Id);
            } catch(Exception e) when(CharacterFileError(e)){
                WarnOnce("Save character profiles",e);
                error="Could not save your character list. Try again.";
                RefreshActions();
            }
        }
        list.SelectedIndexChanged+=(_,_)=>{error=null;RefreshActions();};
        add.Click+=(_,_)=>Edit(null);
        rename.Click+=(_,_)=>{if(Selected() is CharacterProfile profile)Edit(profile);};
        activate.Click+=(_,_)=>{
            if(CharacterSwitchBlocked || Selected() is not CharacterProfile profile || profile.Id==activeId)return;
            try {
                FlushCharacterWrites();
            } catch(IOException e){
                WarnOnce("Finish character writes",e);
                error="Could not finish saving this character. Resolve the file access issue and try again.";
                RefreshActions();
                return;
            }
            try {
                StartCharacterRestart(Application.ExecutablePath,profile.Id,()=>characters.Select(profile.Id));
                dialog.DialogResult=DialogResult.OK;
            } catch(Exception e) when(CharacterFileError(e) || e is InvalidOperationException or
                System.ComponentModel.Win32Exception or TimeoutException){
                WarnOnce("Switch character",e);
                error="Could not switch characters. Try again.";
                RefreshActions();
            }
        };
        using var watch=new System.Windows.Forms.Timer {Interval=250};
        watch.Tick+=(_,_)=>RefreshActions();
        FillList(activeId);
        watch.Start();
        if(dialog.ShowDialog(this)==DialogResult.OK)Close();
        else LayoutHome();
    }

    bool LoadCurrentCharacterList(){
        try {
            var next=CharacterProfiles.Load(Path.GetDirectoryName(positionFile));
            if(next.Active.Id!=(characters?.Active.Id??CharacterProfiles.LegacyId))
                throw new InvalidDataException("Character selection changed while Buddy was running.");
            characters=next;
            return true;
        } catch(Exception e) when(CharacterFileError(e)){
            WarnOnce("Open character manager",e);
            MessageBox.Show(this,"Buddy could not read the character list. Close any program using it and try again.",
                Brand,MessageBoxButtons.OK,MessageBoxIcon.Warning);
            return false;
        }
    }

    sealed record CharacterListItem(CharacterProfile Profile,bool Active){
        public override string ToString()=>Profile.Name+(Active?"  ·  Active":"");
    }

    static Label CharacterLabel(string text,int x,int y,int width,int height)=>new(){
        Text=text,UseMnemonic=false,Bounds=new(x,y,width,height),ForeColor=AtlasSoft,
        TextAlign=ContentAlignment.MiddleLeft
    };

    string EditCharacterName(Form owner,CharacterProfile profile){
        string title=profile==null?"Add character":"Rename character";
        using var dialog=ReportWindow(title,426,191);
        dialog.StartPosition=FormStartPosition.CenterParent;
        dialog.TopMost=false;
        var name=new TextBox { Bounds=new(24,49,378,31),BackColor=AtlasRail,ForeColor=AtlasPaper,
            MaxLength=CharacterProfiles.NameLimit,Text=profile?.Name??"",AccessibleName="Character name" };
        var error=CharacterLabel("",24,85,378,39);
        dialog.Controls.AddRange([CharacterLabel("Character name",24,16,378,27),name,error]);
        var cancel=ReportButton(dialog,"Cancel",207,132,88);
        var save=ReportButton(dialog,"Save",307,132,95,true);
        cancel.DialogResult=DialogResult.Cancel;
        dialog.CancelButton=cancel;
        dialog.AcceptButton=save;
        dialog.ActiveControl=name;
        save.Click+=(_,_)=>{
            string message=characters.NameError(name.Text.Trim(),profile?.Id);
            if(message==null)dialog.DialogResult=DialogResult.OK;
            else error.Text=message;
        };
        return dialog.ShowDialog(owner)==DialogResult.OK?name.Text.Trim():null;
    }
}
