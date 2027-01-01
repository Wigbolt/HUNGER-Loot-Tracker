// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;

partial class Loot
{
    [System.Runtime.InteropServices.DllImport("user32.dll",EntryPoint="SendMessageW")]
    static extern IntPtr AtlasTestMessage(IntPtr target,int message,IntPtr wp,IntPtr lp);
    sealed class PreviewLauncher:Loot {
        public int TrackingStarts{get;private set;}
        protected override bool ShowWithoutActivation=>true;
        protected override void OnShown(EventArgs e){} // Exercise the post-setup lifecycle separately.
        private protected override void StartTrackerSession()=>TrackingStarts++;
    }
    sealed partial class AtlasBook {
        public void CheckSpacing(string path,int width){
            string prior=detail;
            for(int count=1;count<=5;count++){
                var name=Array.Find(recipes,r=>Catalog.Recipes[r].Parts.Count==count);
                SelectItem(name);
                using var frame=new Bitmap(Width,Height);
                DrawToBitmap(frame,ClientRectangle);
                int seen=0,end=0;
                foreach(var hit in hits){
                    if(hit.rect.X!=Split+25 || hit.pin==null)continue;
                    if(hit.rect.Top<end || hit.rect.Bottom>CraftSlider.Bounds.Top-10)
                        throw new Exception("Ingredient collision "+name);
                    end=hit.rect.Bottom;
                    seen++;
                }
                if(seen!=count || CraftSlider.Bounds.Bottom+12>WishY || WishY+39>Height-29-14)
                    throw new Exception("Craft spacing "+name);
                if(width==826 || width==1250)
                    frame.Save(System.IO.Path.Combine(path,$"Launcher-{width}-{count}.png"));
            }
            SelectItem(prior);
            Console.WriteLine($"PASS {width}px launcher spacing for 1–5 ingredients");
        }
        public void CheckPlanner(Loot owner,string path){
            void PaintPage(){
                using var image=new Bitmap(Width,Height);
                DrawToBitmap(image,ClientRectangle);
            }
            void Click(int x,int y,MouseButtons button=MouseButtons.Left){
                PaintPage();
                OnMouseClick(new MouseEventArgs(button,1,x,y,0));
            }
            if(System.IO.File.Exists(WishlistPath))throw new Exception("Use an empty test directory");
            try{
                owner.atlasMenu[2].PerformClick();
                if(!Assist)throw new Exception("Launcher must start in Crafting Assistant");
                Click(AssistToggle.X+8,AssistToggle.Y+6);
                if(Assist)throw new Exception("Recipe book toggle");
                query.Text="Ludwig's Drumcase";
                if(detail!="Ludwig's Drumcase")throw new Exception("Drumcase recipe");
                using(var image=new Bitmap(Width,Height)){
                    DrawToBitmap(image,ClientRectangle);
                    image.Save(System.IO.Path.Combine(path,"Drumcase.png"));
                }
                query.Text="Apple Pie";
                SetCrafts("Apple Pie",15);
                using(var image=new Bitmap(Width,Height)){
                    DrawToBitmap(image,ClientRectangle);
                    image.Save(System.IO.Path.Combine(path,"ApplePie.png"));
                }
                query.Text="Cloth Armour Plate";
                if(detail!="Cloth Armour Plate")throw new Exception("Recipe search");
                Click(Split+45,310);
                if(back.Count!=1 || detail=="Cloth Armour Plate")throw new Exception("Ingredient navigation");
                Click(Width-370,30);
                int y=CraftSlider.Track.Top+10;
                OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,CraftSlider.Center(1),y,0));
                OnMouseMove(new MouseEventArgs(MouseButtons.Left,1,CraftSlider.Center(15),y,0));
                Capture=false;
                if(drafts[detail].Crafts!=15)throw new Exception("Launcher slider");
                Click(CraftSlider.Plus.Left+5,y);
                Click(Split-24,ListY+15);
                LoadWishlist(WishlistPath);
                if(wishes[detail].Crafts!=16)throw new Exception("Saved craft count");
                Click(Width-230,30);
                if(!saved || rows.Length!=1 || !Visible)throw new Exception("Embedded wishlist");
                using(var image=new Bitmap(Width,Height)){
                    DrawToBitmap(image,ClientRectangle);
                    image.Save(System.IO.Path.Combine(path,"Wishlist.png"));
                }
                Click(Width-80,30);
                if(!materials || rows.Length==0)throw new Exception("Missing material targets");
                using(var image=new Bitmap(Width,Height)){
                    DrawToBitmap(image,ClientRectangle);
                    image.Save(System.IO.Path.Combine(path,"Materials.png"));
                }
                Click(Width-80,30);
                Click(Width-80,WishY+19);
                if(wishes.Count!=0 || rows.Length!=0)throw new Exception("Remove from wishlist");
                Click(Split+95,219);
                if(owner.page!=2 || saved || owner.recipeBook!=null)throw new Exception("Browse in client");
                Console.WriteLine("PASS embedded search, ingredient links, quantities, wishlist save/reload/remove and materials");
            }finally{System.IO.File.Delete(WishlistPath);}
        }
    }
    static void SampleStash(Loot v){
        var now=DateTimeOffset.UtcNow;
        v.storage=new Storage{Seen=DateTime.Now,Capacity=255};
        v.marketSnapshot=new();
        void Item(string name,int owned,int vendor,int price,int wanted,int minutes,int orders=1){
            v.storage.Slots[++v.storage.Used]=new(name,owned,vendor);
            if(wanted>0)v.marketSnapshot[name]=new(){new(name,price,wanted,now.AddMinutes(minutes),now.AddMinutes(-4),orders,"sample")};
        }
        Item("Jacques Folly Key",3,8212,42000,3,8);
        Item("The Pit Key",2,8152,42000,2,196);
        Item("Undercroft Key",2,8335,42000,2,102);
        Item("Heavy Ammunition",303,200,400,940,3120,3);
        Item("Zealot's Tower",1,37000,50000,1,52);
        Item("Powder Cake",2,500,4000,9,320);
        Item("Hartwood",1,670,5000,18,1800);
        Item("Tortoise Shell",4,620,1500,10,145);
        Item("Fresh Gunpowder",79,2,45,10999,80);
        Item("Old Gunpowder",96,1,21,9999,47);
        Item("Gold Key",1,2560,0,1,13);
        Item("Damp Rag",3,4,0,0,0);
    }
    static void CheckCounterBackdrop(string path){
        var style=new HudStyle{counter=24,bold=true,frame=true,mode=0};
        var rect=new Rectangle(0,0,style.HudWidth,style.HudHeight);
        using var sample=new Bitmap(rect.Width,rect.Height,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        using var g=Graphics.FromImage(sample);
        int x=rect.Width/2,y=rect.Height/2;
        int Shade(int px,int py)=>sample.GetPixel(px,py).A;
        CounterBackground(g,rect,style);
        if(Shade(0,0)!=0 || Shade(rect.Right-1,rect.Bottom-1)!=0 || Shade(x,y) is <80 or >90 ||
            Shade(x/4,y)<=0 || Shade(x/4,y)>=Shade(x,y) || Shade(x,1)>=Shade(x/4,y))
            throw new Exception("Always counter must fade into transparent edges");
        if(path!=null){
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            DrawMoney(g,34218,false,rect.Width,rect.Height,style);
            using var preview=new Bitmap(512,160);
            using var target=Graphics.FromImage(preview);
            using var stream=Resource("chateau");
            using var scene=Image.FromStream(stream);
            target.DrawImage(scene,0,0,preview.Width,scene.Height*preview.Width/scene.Width);
            target.DrawImageUnscaled(sample,preview.Width/2-x,preview.Height/2-y);
            preview.Save(System.IO.Path.Combine(path,"HUD-Always.png"));
        }
        g.Clear(Color.Transparent);
        CounterBackground(g,rect,style,false);
        if(Shade(x,y)!=0)throw new Exception("Color-key HUD must skip the fill");
        style.frame=false;
        CounterBackground(g,rect,style);
        if(Shade(x,y)!=0)throw new Exception("Background disabled");
        style.frame=true;
        for(style.mode=1;style.mode<HudStyle.Modes.Length;style.mode++){
            g.Clear(Color.Transparent);
            CounterBackground(g,rect,style);
            if(Shade(x,y)!=255 || Shade(0,0)!=255)throw new Exception("Panel frame changed");
        }
        Console.WriteLine("PASS Always fade, background toggle, color key and panel frames");
    }
    static void CheckLandingBounds(Loot view){
        var area=new Rectangle(view.AtlasLeft,0,view.AtlasWidth,view.ClientSize.Height-46);
        var reserve=new Rectangle(area.Right-120,0,120,70);
        foreach(var control in view.landingControls)
            if(control.Visible && (!area.Contains(control.Bounds) || reserve.IntersectsWith(control.Bounds)))
                throw new Exception("Overview control layout "+control.Text+" at "+view.ClientSize);
        Control[] header={view.landingNotesHeading,view.landingVersion,view.landingNotesButton};
        if(view.landingBack.Visible && (view.landingBack.Bounds.IntersectsWith(view.landingRosterHeading.Bounds) ||
            view.landingBack.Bounds.IntersectsWith(view.landingRosterHint.Bounds)))
            throw new Exception("Character picker covers the Back button");
        for(int i=0;i<header.Length;i++)
            for(int j=0;j<i;j++)
                if(header[i].Bounds.IntersectsWith(header[j].Bounds))
                    throw new Exception("Overlapping notes header at "+view.ClientSize);
        if(view.landingVersion.GetPreferredSize(Size.Empty).Width>view.landingVersion.Width)
            throw new Exception("Wrapped patch notes version at "+view.ClientSize);
        foreach(var label in view.landingNoteDetails)
            if(label.Visible){
                var measured=TextRenderer.MeasureText(label.Text,label.Font);
                if(measured.Width>label.Width || measured.Height>label.Height)
                    throw new Exception("Clipped patch note "+label.Text+" at "+view.ClientSize);
            }
        if(!view.landingNotesButton.Visible || !view.landingNotesButton.TabStop ||
           Array.Exists(view.landingNoteDetails,label=>!label.Visible))
            throw new Exception("Invalid release notes layout at "+view.ClientSize);
    }
    static void SaveAtlasFrame(Loot view,string path,string name){
        using var frame=new Bitmap(view.ClientSize.Width,view.ClientSize.Height);
        using(var g=Graphics.FromImage(frame)){
            view.PaintHome(g);
            for(int i=view.Controls.Count-1;i>=0;i--){
                var c=view.Controls[i];
                if(!c.Visible)continue;
                if(!view.ClientRectangle.Contains(c.Bounds))throw new Exception("Outside: "+c.Text);
                using var bmp=new Bitmap(c.Width,c.Height);
                c.DrawToBitmap(bmp,c.ClientRectangle);
                g.DrawImageUnscaled(bmp,c.Location);
            }
        }
        frame.Save(System.IO.Path.Combine(path,name+".png"));
    }
    static void CheckFirstCharacter(string path){
        var previous=characters;
        var folder=System.IO.Directory.CreateTempSubdirectory("buddy-roster-");
        try{
            characters=CharacterProfiles.Load(folder.FullName);
            using(var pending=new PreviewLauncher{Opacity=0,ShowInTaskbar=false}){
                pending.Show();
                pending.Close();
                if(!pending.IsDisposed)throw new Exception("Unassigned launcher must be closable");
            }
            using var view=new PreviewLauncher{Opacity=0,ShowInTaskbar=false};
            view.Show();
            view.startupReady=true;
            view.StartTracking();
            if(!view.NeedsCharacter || view.page!=OverviewPage || view.TrackingStarts!=0 ||
               view.trackingStarted || view.pulse.Enabled || view.logFile!=null || view.shortcuts.Visible ||
               !view.helpButton.Visible || !view.atlasMenu[0].Enabled)
                throw new Exception("First launch must wait for a character");
            bool overlay=view.overlayEnabled;
            AtlasTestMessage(view.Handle,0x312,(IntPtr)2,IntPtr.Zero);
            if(view.overlayEnabled!=overlay)throw new Exception("Hotkeys available before character choice");
            for(int i=1;i<view.atlasMenu.Length;i++)
                if(view.atlasMenu[i].Enabled)throw new Exception("Tool available before character choice");
            view.SelectPage(1);
            view.SetDeveloper(true);
            if(view.page!=OverviewPage || view.developerMode)throw new Exception("First character gate bypass");
            void CheckButtons(Button[] buttons,int count){
                int visible=0;
                for(int i=0;i<buttons.Length;i++){
                    if(!buttons[i].Visible)continue;
                    visible++;
                    for(int j=0;j<i;j++)
                        if(buttons[j].Visible && buttons[i].Bounds.IntersectsWith(buttons[j].Bounds))
                            throw new Exception("Overlapping character controls");
                }
                if(visible!=count)throw new Exception("Expected "+count+" visible character controls");
            }
            void EscapeNotes(LandingNotesWindow window){
                var escape=Message.Create(window.Handle,0x100,(IntPtr)Keys.Escape,IntPtr.Zero);
                if(!window.PreProcessMessage(ref escape) || !window.IsDisposed || view.landingNotesWindow!=null)
                    throw new Exception("Escape did not close the patch notes window");
            }
            foreach(var size in new[]{new Size(1250,856),new Size(826,572)}){
                view.ClientSize=size;
                CheckLandingBounds(view);
                var normalVersionFont=view.landingVersion.Font;
                using(var largerVersion=UiFont.Pixels(normalVersionFont.Size*1.5f)){
                    view.landingVersion.Font=largerVersion;
                    view.LayoutLanding(true);
                    CheckLandingBounds(view);
                    view.landingVersion.Font=normalVersionFont;
                    view.LayoutLanding(true);
                }
                CheckButtons(view.landingSlots,6);
                CheckButtons(view.landingRemoveSlots,0);
                SaveAtlasFrame(view,path,"Overview-first-run-"+size.Width);
                if(view.landingSlots.Any(b=>b.Hero.Length!=0 || b.AccessibleName!="Add character"))
                    throw new Exception("Unassigned slots must be empty add buttons");
                view.landingSlots[3].PerformClick();
                CheckLandingBounds(view);
                SaveAtlasFrame(view,path,"Overview-character-picker-"+size.Width);
                if(!view.landingSlots.Select(b=>b.Text).SequenceEqual(CharacterRoster) ||
                    view.landingSlots.Any(b=>b.AccessibleName!="Add "+b.Text))
                    throw new Exception("Every available hero needs a direct, labeled action");
                view.landingNotesButton.PerformClick();
                CheckButtons(view.landingSlots,6);
                CheckLandingBounds(view);
                if(view.landingNotesWindow?.Visible!=true)throw new Exception("Patch notes unavailable during character selection");
                EscapeNotes(view.landingNotesWindow);
                view.landingBack.PerformClick();
                if(!view.landingSlots[3].Focused || view.landingBack.Visible)
                    throw new Exception("Back must focus the original empty slot");
            }
            view.landingSlots[0].PerformClick();
            var hugo=Array.Find(view.landingSlots,b=>b.Visible && b.Text=="Hugo");
            if(hugo==null)throw new Exception("Hugo missing from first choice");
            void Confirm(string answer){
                bool clicked=false;
                view.BeginInvoke(new Action(()=>{
                    foreach(Form dialog in Application.OpenForms){
                        if(dialog.Owner!=view)continue;
                        using var preview=new Bitmap(dialog.Width,dialog.Height);
                        dialog.DrawToBitmap(preview,new Rectangle(Point.Empty,preview.Size));
                        preview.Save(System.IO.Path.Combine(path,"Overview-confirm.png"));
                        foreach(Control control in dialog.Controls)
                            if(control is Button button && button.Text==answer){
                                clicked=true;
                                button.PerformClick();
                                return;
                            }
                        dialog.Close();
                        return;
                    }
                }));
                hugo.PerformClick();
                if(!clicked)throw new Exception("Missing first character confirmation");
            }
            Confirm("Cancel");
            if(!view.NeedsCharacter || view.TrackingStarts!=0)
                throw new Exception("Declining confirmation started tracking");
            Confirm("Add Hugo");
            if(view.NeedsCharacter || view.ActiveCharacterName!="Hugo" || view.CharacterNames is not ["Hugo"] ||
               view.landingSlots[0].Hero!="Hugo" || !view.landingSlots[0].Focused ||
               view.TrackingStarts!=1 || !view.trackingStarted || !view.shortcuts.Visible ||
               !view.atlasMenu[1].Enabled || !view.landingRemoveSlots[0].Visible)
                throw new Exception("Hugo did not unlock the launcher");
            if(view.railHeroes[0].AccessibleName!="Hugo, active character" || view.railHeroes[1].AccessibleName!="Add character")
                throw new Exception("Single character sidebar");
            view.CharacterChosen();
            view.StartTracking();
            if(view.TrackingStarts!=1)throw new Exception("Tracking began more than once");
            foreach(var size in new[]{new Size(826,572),new Size(1250,856)}){
                view.ClientSize=size;
                CheckButtons(view.landingSlots,6);
                CheckLandingBounds(view);
                SaveAtlasFrame(view,path,"Overview-Hugo-"+size.Width);
                if(view.landingNotesButton.Text!="View all ↗" || view.landingNoteNames[2].Text!="Scan Review")
                    throw new Exception("Missing patch notes link or hotfix highlight");
                view.landingNotesButton.PerformClick();
                CheckLandingBounds(view);
                var popout=view.landingNotesWindow;
                if(popout==null || !popout.Visible || popout.Owner!=view || popout.Modal || !view.Enabled ||
                   popout.FormBorderStyle!=FormBorderStyle.Sizable || !Screen.FromControl(view).WorkingArea.Contains(popout.Bounds))
                    throw new Exception("Patch notes should open as an owned, resizable window in the work area");
                view.landingNotesButton.PerformClick();
                if(view.landingNotesWindow!=popout)throw new Exception("Patch notes opened a duplicate window");

                var notes=popout.Content;
                if(!notes.TabStop || !notes.ReadOnly || notes.ScrollBars!=RichTextBoxScrollBars.ForcedVertical ||
                   !notes.Text.StartsWith("RC198\n",StringComparison.Ordinal) || !notes.Text.Contains("\nRC197\n",StringComparison.Ordinal))
                    throw new Exception("Patch notes lack version headings or keyboard scroll");
                foreach(var (_,entries) in LandingReleaseNotes)
                    foreach(var (heading,entry) in entries)
                        if(!notes.Text.Contains(entry,StringComparison.Ordinal) || !notes.Text.Contains(heading,StringComparison.Ordinal))
                            throw new Exception("Missing patch note: "+entry);
                if(LandingReleaseNotes[0].Entries.Length!=6 || LandingReleaseNotes[1].Entries.Length!=11)
                    throw new Exception("Missing versioned patch note entries");

                IntPtr MousePoint(Point point)=>(IntPtr)unchecked((point.Y<<16)|(ushort)point.X);
                IntPtr Hit(Point point)=>AtlasTestMessage(popout.Handle,0x84,IntPtr.Zero,MousePoint(popout.PointToScreen(point)));
                if(Hit(new Point(34,18)).ToInt32()!=2 || Hit(new Point(popout.Width-2,popout.Height-2)).ToInt32()!=17)
                    throw new Exception("Custom caption and resizing corner did not pass hit testing");
                void SaveNotesChrome(string suffix){
                    using var frame=new Bitmap(popout.Width,popout.Height);
                    popout.DrawToBitmap(frame,new Rectangle(Point.Empty,frame.Size));
                    if(frame.GetPixel(20,6).GetBrightness()>.35f)
                        throw new Exception("Patch notes capture has a light caption");
                    for(int x=popout.Viewport.Right;x<popout.DocumentBounds.Right-2;x++)
                        if(frame.GetPixel(x,popout.Viewport.Top+30).GetBrightness()>.35f)
                            throw new Exception("Patch notes capture has a light scrollbar");
                    frame.Save(System.IO.Path.Combine(path,"Overview-notes-"+suffix+size.Width+".png"));
                }

                var original=popout.Bounds;
                popout.MaximizeControl.PerformClick();
                var maximizedClient=new Rectangle(popout.PointToScreen(Point.Empty),popout.ClientSize);
                if(popout.WindowState!=FormWindowState.Maximized ||
                   !Screen.FromControl(popout).WorkingArea.Contains(maximizedClient) ||
                   !popout.MaximizeControl.AccessibleName.StartsWith("Restore",StringComparison.Ordinal))
                    throw new Exception("Patch notes did not maximize into the work area");
                notes.ScrollTo(0);
                int lastLine=notes.GetPositionFromCharIndex(notes.TextLength-2).Y;
                if(lastLine>=0 && lastLine+notes.Font.Height<=notes.Height && popout.Track.Visible)
                    throw new Exception("A fully visible document still shows a scrollbar");
                popout.MaximizeControl.PerformClick();
                if(popout.WindowState!=FormWindowState.Normal || popout.Bounds!=original)
                    throw new Exception("Restore did not recover the original notes bounds");

                var textBounds=notes.Bounds;
                popout.Size=popout.MinimumSize;
                var track=popout.Track;
                if(notes.Width>=textBounds.Width || notes.Height>=textBounds.Height ||
                   !popout.DocumentBounds.Contains(popout.Viewport.Bounds) || !track.Visible ||
                   popout.DocumentBounds.IntersectsWith(track.Bounds) || notes.Width<=popout.Viewport.Width ||
                   notes.ClientSize.Width!=popout.Viewport.Width)
                    throw new Exception("Patch notes did not reflow with a separate scrollbar");

                notes.Select(0,0);
                notes.ScrollToCaret();
                SaveNotesChrome("small-");
                AtlasTestMessage(notes.Handle,0x100,(IntPtr)Keys.PageDown,IntPtr.Zero);
                if(track.first<=0)throw new Exception("Page Down did not move the thumb");
                notes.ScrollTo(0);
                AtlasTestMessage(track.Handle,0x20A,(IntPtr)(-120<<16),MousePoint(track.PointToScreen(new Point(8,20))));
                if(SystemInformation.MouseWheelScrollLines!=0 && track.first<=0)
                    throw new Exception("Mouse wheel did not move the thumb");
                notes.ScrollTo(0);
                var trackBottom=MousePoint(new Point(track.Width/2,track.Height-1));
                AtlasTestMessage(track.Handle,0x201,(IntPtr)1,trackBottom);
                AtlasTestMessage(track.Handle,0x202,IntPtr.Zero,trackBottom);
                if(track.first<=0)throw new Exception("Track click did not scroll the notes");
                notes.ScrollTo(0);
                var thumbTop=MousePoint(new Point(track.Width/2,10));
                AtlasTestMessage(track.Handle,0x201,(IntPtr)1,thumbTop);
                AtlasTestMessage(track.Handle,0x200,(IntPtr)1,trackBottom);
                AtlasTestMessage(track.Handle,0x202,IntPtr.Zero,trackBottom);
                if(track.first<track.total-track.capacity-25)throw new Exception("Dragging the thumb did not reach the bottom");

                notes.Select(notes.TextLength-2,0);
                notes.ScrollToCaret();
                int endY=notes.GetPositionFromCharIndex(notes.SelectionStart).Y;
                if(endY<0 || endY>=notes.Height)throw new Exception("Last patch note cannot scroll into view");

                popout.Bounds=original;
                notes.Select(0,0);
                notes.ScrollToCaret();
                SaveNotesChrome("");

                view.SelectPage(0);
                if(!popout.Visible || !view.Enabled || view.landingNotesButton.Visible)
                    throw new Exception("Patch notes window interfered with launcher navigation");
                view.SelectPage(OverviewPage);
                EscapeNotes(popout);
                view.landingNotesButton.PerformClick();
                var reopened=view.landingNotesWindow;
                if(reopened==null || !reopened.Visible || reopened==popout)
                    throw new Exception("Patch notes window did not reopen after closing");
                reopened.CaptionCloseControl.PerformClick();
                if(!reopened.IsDisposed)throw new Exception("Caption close did not close the notes");
            }
            view.ClientSize=new Size(826,572);
            if(view.landingSlots.Count(b=>b.Hero=="Hugo")!=1 || view.landingSlots.Count(b=>b.Hero=="")!=5)
                throw new Exception("Expected one portrait and five empty slots");
            view.landingSlots[5].PerformClick();
            CheckButtons(view.landingSlots,5);
            CheckButtons(view.landingRemoveSlots,0);
            if(view.landingSlots.Any(b=>b.Visible && b.Hero=="Hugo"))
                throw new Exception("Assigned character offered twice");
            var escapePicker=Message.Create(view.Handle,0x100,(IntPtr)Keys.Escape,IntPtr.Zero);
            if(!view.PreProcessMessage(ref escapePicker) || !view.landingSlots[5].Focused || view.landingBack.Visible)
                throw new Exception("Escape must return to the original slot");
            characters=characters.Save(characters.Add("Serine"));
            characters=characters.Save(characters.Select("Hugo"));
            view.LayoutHome();
            CheckButtons(view.landingRemoveSlots,2);
            if(view.landingSlots[1].AccessibleName!="Switch to Serine" ||
                view.landingSlots[0].AccessibleName!="Hugo, active character")
                throw new Exception("Roster must distinguish active, saved and new heroes");
            foreach(var size in new[]{new Size(826,572),new Size(850,1080),new Size(1246,852)}){
                view.ClientSize=size;
                CheckLandingBounds(view);
                CheckButtons(view.landingSlots,6);
                if(size.Height>size.Width && view.landingSlots[3].Top<view.landingSlots[0].Bottom)
                    throw new Exception("Tall windows need two rows of portraits");
                SaveAtlasFrame(view,path,"Overview-roster-"+size.Width);
                if(view.railHeroes[1].AccessibleName!="Switch to Serine" || view.railHeroes[2].AccessibleName!="Add character")
                    throw new Exception("Two character sidebar");
                view.railHeroes[2].PerformClick();
                CheckButtons(view.landingSlots,4);
                CheckLandingBounds(view);
                SaveAtlasFrame(view,path,"Overview-add-"+size.Width);
                view.landingBack.PerformClick();
            }
            view.atlasMenu[1].PerformClick();
            if(view.page!=0)throw new Exception("Expeditions unavailable after character confirmation");
            view.railHeroes[2].PerformClick();
            if(view.page!=OverviewPage || view.landingPickerSlot!=2 || !view.landingSlots[0].Focused)
                throw new Exception("Sidebar add should open the picker from another page");
            view.landingBack.PerformClick();
            foreach(string extra in new[]{"Gabriel","Marie","Otto","Eva"}){
                characters=characters.Save(characters.Add(extra));
                view.ClientSize=new Size(826,572);
                view.LayoutHome();
                if(!view.railHeroes.Any(b=>b.Visible && b.AccessibleName==extra+", active character") ||
                    view.railHeroes[3].AccessibleName!=(extra=="Gabriel"?"Add character":"Show all characters"))
                    throw new Exception("Sidebar must retain the active profile and roster access");
                SaveAtlasFrame(view,path,"Sidebar-"+view.CharacterNames.Length);
            }
            view.SelectPage(0);
            view.railHeroes[3].PerformClick();
            if(view.page!=OverviewPage || view.landingPickerSlot!=-1 || view.landingSlots.Any(b=>!b.Visible))
                throw new Exception("Sidebar overflow must open all six profiles");
            view.SelectPage(OverviewPage);
            view.landingNotesButton.PerformClick();
            var ownedNotes=view.landingNotesWindow;
            if(ownedNotes?.Visible!=true)throw new Exception("Patch notes not available before launcher close");
            view.Close();
            if(!ownedNotes.IsDisposed || view.landingNotesWindow!=null)
                throw new Exception("Closing Buddy left its patch notes window alive");
        }finally{
            characters=previous;
            folder.Delete(true);
        }
        Console.WriteLine("PASS first character gates tools and tracking until confirmed, then starts once");
        Console.WriteLine("PASS dark owned patch notes hit-test, maximize, resize, scroll, close, and clean up with the owner");
    }
    public static int AtlasPreview(string path,bool panelsOnly=false){
        Init();
        CheckDashboardStats(path);
        if(!panelsOnly)CheckFirstCharacter(path);
        using Loot v=new PreviewLauncher();
        SampleStash(v);
        var orders=v.marketSnapshot["Jacques Folly Key"];
        var key=orders[0];
        orders.Add(key with{Price=39500,Quantity=6,Count=2,Expires=key.Expires.AddDays(1)});
        orders.Add(key with{Price=35000,Quantity=4,Negotiable=true,Expires=key.Expires.AddHours(4)});
        foreach(int ask in new[]{45000,46752,48000,50000,54000,56000,0})
            orders.Add(key with{Side="sell",Price=ask,Quantity=2,Expires=key.Expires.AddMinutes(ask/12)});
        v.journal.Clear();
        for(int i=0;i<8;i++)v.journal.Add(new Expedition{
            id="Run-"+(i==7?"20261215":"20261216")+"-"+(19-i)+"0000-000-a123",result=i%3==1?"Died":"Extracted",
            value=i%3==1?0:17516-i*1841,seconds=720,party=i%3+1,map=Regions[(i+2)%3]});
        v.RefreshStats();
        v.Opacity=0;
        v.ShowInTaskbar=false;
        v.Show();
        if(v.page!=OverviewPage || !v.AtlasLinkSelected(0) || v.AtlasLinkSelected(1) ||
           v.atlasMenu[0].Text!="Overview" || v.atlasMenu[1].Text!="Expeditions")
            throw new Exception("Launcher must start on Overview");
        foreach(int width in new[]{826,1060,1200,1460,1250}){
            v.ClientSize=new System.Drawing.Size(width,width==1460?900:width==826?572:width==1250?856:760);
            v.journal[0].partial=width==1250;
            v.RefreshStats();
            v.atlasMenu[0].PerformClick();
            if(v.page!=OverviewPage || !v.koFi.Visible || !v.discord.Visible || v.raidScroll.Visible ||
               v.reports[0].Visible || v.filterButton.Visible || v.regions[0].Visible || v.sessionNav.Visible ||
               v.bestLink.Visible || v.shareRecap.Visible || v.endRaid.Visible || v.newRun.Visible ||
               !v.shortcuts.Visible || !v.helpButton.Visible)
                throw new Exception("Overview visibility "+width);
            var reserve=new Rectangle(v.AtlasLeft+v.AtlasWidth-120,0,120,70);
            CheckLandingBounds(v);
            if(width==826 && !panelsOnly){
                v.SetDeveloper(true);
                if(v.shortcuts.Visible || v.helpButton.Visible || v.atlasMenu[0].Visible ||
                   !v.endRaid.Visible || !v.newRun.Visible || v.landingSlots[0].Visible ||
                   v.landingDiscord.Visible || v.landingCoffee.Visible)
                    throw new Exception("Developer controls");
                v.SetDeveloper(false);
                if(v.page!=OverviewPage || !v.shortcuts.Visible || !v.helpButton.Visible ||
                   !v.atlasMenu[0].Visible || v.endRaid.Visible || v.newRun.Visible ||
                   !v.landingSlots[0].Visible || !v.landingDiscord.Visible || !v.landingCoffee.Visible)
                    throw new Exception("Return from developer controls");
            }
            v.start=new();
            v.UpdateOverview();
            if(!v.endRaid.Visible || v.endRaid.Text!="End raid" || !reserve.Contains(v.endRaid.Bounds))
                throw new Exception("Overview end raid slot "+width);
            v.atlasMenu[1].PerformClick();
            if(v.page!=0 || !v.AtlasLinkSelected(1) || v.AtlasLinkSelected(0) ||
               !v.sessionNav.Visible || !v.endRaid.Visible || v.endRaid.Text!="End raid" || !v.discord.Visible)
                throw new Exception("Expedition entry "+width);
            if(!panelsOnly){
                v.atlasMenu[0].PerformClick();
                int height=v.ClientSize.Height;
                v.FreezeRun(System.IO.Path.Combine(v.reportFolder,v.journal[0].id+".png"),"Extracted");
                if(v.start==null || !v.reported || v.endRaid.Visible)
                    throw new Exception("Overview report action after save "+width);
                v.ClientSize=new Size(width+1,height);
                if(v.endRaid.Visible)throw new Exception("Overview report action after resize "+width);
                v.ClientSize=new Size(width,height);
                if(width==1250){
                    var previous=characters;
                    try{
                        var fixture=System.IO.Path.Combine(path,"report-preview-"+Guid.NewGuid().ToString("N"));
                        characters=CharacterProfiles.Load(fixture).Add("Hugo");
                        v.LayoutHome();
                        SaveAtlasFrame(v,path,"Overview-reported-1250");
                    }finally{characters=previous;}
                }
                v.atlasMenu[1].PerformClick();
                if(!v.endRaid.Visible || v.endRaid.Text!="View report" || !v.discord.Visible)
                    throw new Exception("Expeditions report action after save "+width);
                v.atlasMenu[0].PerformClick();
                if(v.endRaid.Visible)throw new Exception("Overview report action after return "+width);
                if(width==826){
                    v.SetDeveloper(true);
                    if(!v.endRaid.Visible || v.endRaid.Text!="View report")
                        throw new Exception("Developer report action after save");
                    v.SetDeveloper(false);
                    if(v.endRaid.Visible)throw new Exception("Overview report action after leaving developer mode");
                }
                v.atlasMenu[1].PerformClick();
            }
            v.start=null;
            v.reported=false;
            v.lastReport=null;
            v.endRaid.Text="End raid";
            v.runState.Text="Waiting for inventory";
            v.UpdateOverview();
            if(!v.discord.Visible || v.newRun.Visible || v.atlasRows==0)throw new Exception("Atlas visibility");
            if(v.Text!="HUNGER Buddy by Wigbolt" || !v.raidScroll.Visible)throw new Exception("Title or scrollbar");
            if(panelsOnly){
                v.SelectPage(2);
                v.atlasBook.CheckSpacing(path,width);
                continue;
            }
            AtlasTestMessage(v.reports[0].Handle,0x20A,(IntPtr)(-120<<16),IntPtr.Zero);
            if(v.raidOffset!=1)throw new Exception("Wheel on raid row");
            AtlasTestMessage(v.Handle,0x20A,(IntPtr)(120<<16),IntPtr.Zero);
            if(v.raidOffset!=0)throw new Exception("Wheel on form");
            AtlasTestMessage(v.raidScroll.Handle,0x201,(IntPtr)1,(IntPtr)(((v.raidScroll.Height-2)<<16)+7));
            AtlasTestMessage(v.raidScroll.Handle,0x202,IntPtr.Zero,IntPtr.Zero);
            if(v.raidOffset==0)throw new Exception("Scrollbar page click");
            v.ScrollRaids(int.MaxValue);
            if(((RunButton)v.reports[v.atlasRows-1]).run!=v.journal[^1])throw new Exception("Last expedition unreachable");
            int offset=v.raidOffset,forms=Application.OpenForms.Count;
            var selected=((RunButton)v.reports[0]).run;
            v.reports[0].PerformClick();
            if(v.atlasDetail?.Run!=selected || Application.OpenForms.Count!=forms ||
               v.raidScroll.Visible || v.reports[0].Visible || !v.ClientRectangle.Contains(v.atlasDetail.Bounds))
                throw new Exception("Expedition detail must replace only the list area");
            AtlasTestMessage(v.Handle,0x20A,(IntPtr)(120<<16),IntPtr.Zero);
            v.BackToRuns();
            if(v.atlasDetail!=null || v.raidOffset!=offset || ((RunButton)v.reports[0]).run!=selected)
                throw new Exception("Expedition detail lost list position");
            v.regions[0].PerformClick();
            if(v.raidOffset!=0 || v.region!=0 || v.atlasRows==0 || ((RunButton)v.reports[0]).run.map!=Farm)throw new Exception("Map filter");
            v.regions[0].PerformClick();
            if(v.region!=-1)throw new Exception("Clear map");
            v.sessionNav.PerformClick();
            if(v.page!=1 || !v.AtlasLinkSelected(1) || v.AtlasLinkSelected(0) ||
               v.regions[0].Visible || !v.sessionNav.Visible || !v.shareRecap.Visible ||
               !v.older.Visible || !v.older.Enabled || !v.newer.Visible || v.newer.Enabled)
                throw new Exception("Session entry "+width);
            v.older.PerformClick();
            if(v.Runs.Count!=1 || v.Runs[0]!=v.journal[^1] || !v.newer.Enabled)
                throw new Exception("Older session "+width);
            v.newer.PerformClick();
            v.filter=2;
            v.LayoutHome();
            if(v.Runs.Count!=7 || v.matchingRuns.Count!=2 || ((RunButton)v.reports[0]).run.result!="Died")
                throw new Exception("Session results filter "+width);
            v.reports[0].PerformClick();
            if(v.atlasDetail?.SourcePage!=1 || v.sessionNav.Visible || v.shareRecap.Visible)
                throw new Exception("Report from Session "+width);
            v.BackToRuns();
            if(v.page!=1 || v.filter!=2 || !v.sessionNav.Visible || !v.shareRecap.Visible)
                throw new Exception("Return to Session results "+width);
            v.sessionNav.PerformClick();
            if(v.page!=0 || !v.regions[0].Visible || !v.AtlasLinkSelected(1))
                throw new Exception("Return to Expeditions "+width);
            for(int page=0;page<=QuestPage;page++){
                v.SelectPage(page);
                if(!v.koFi.Visible || !v.discord.Visible || v.atlasMenu.Length!=10 ||
                    v.atlasMenu[7].Bottom>v.atlasMenu[1].Top || v.atlasMenu[1].Bottom>v.atlasMenu[9].Top || v.atlasMenu[9].Bottom>v.atlasMenu[2].Top ||
                    v.atlasMenu[2].Bottom>v.atlasMenu[8].Top || v.atlasMenu[8].Bottom>v.atlasMenu[6].Top ||
                    v.atlasMenu[6].Bottom>v.atlasMenu[3].Top || !v.atlasMenu[7].Visible || !v.atlasMenu[8].Visible ||
                    v.shortcuts.Right>=v.helpButton.Left)
                    throw new Exception("Sidebar layout "+width+" page "+page);
                foreach(var control in v.landingControls)
                    if(control.Visible && page!=OverviewPage)throw new Exception("Overview control visibility "+control.Text);
                if(v.discord.Right>v.koFi.Left || v.koFi.Right>v.RailWidth || v.discord.Width<77 ||
                    v.discord.Top!=v.koFi.Top || v.atlasMenu[5].Bottom>v.discord.Top ||
                    v.railHeroes[0].Bottom>v.atlasMenu[0].Top || v.atlasMenu[0].Bottom>v.atlasMenu[7].Top)
                    throw new Exception("Sidebar links "+width+" page "+page);
                if(page==3 && (v.atlasTrade.Left!=v.RailWidth || v.atlasTrade.Right!=v.ClientSize.Width))
                    throw new Exception("Trading Post has an outer gutter");
                if(page==2)v.atlasBook.CheckSpacing(path,width);
                if((v.atlasStorage?.Visible==true)!=(page==4) || !v.atlasMenu[0].Visible ||
                    (v.atlasQuests?.Visible==true)!=(page==QuestPage) || v.AtlasLinkSelected(9)!=(page==QuestPage) ||
                    (v.atlasShopOffers?.Visible==true)!=(page==ShopOffersPage) || v.AtlasLinkSelected(8)!=(page==ShopOffersPage) ||
                    (v.atlasTrade?.Visible==true)!=(page==3) || (v.atlasBook?.Visible==true)!=(page==2) || v.recipeBook!=null)
                    throw new Exception("Atlas navigation "+page);
                SaveAtlasFrame(v,path,"Atlas-"+width+"-"+page);
                if(page==QuestPage)v.atlasQuests.CheckTab(path,width);
            }
        }
        var originalWeapons=v.weaponStorage;
        v.weaponStorage=new Storage{Seen=DateTime.Now,Capacity=30,Used=1};
        v.weaponStorage.Slots[1]=new Stock("Sabre",1,89237);
        foreach(var size in new[]{new Size(826,572),new Size(1290,888)}){
            v.ClientSize=size;
            v.SelectPage(4);
            v.SetRailClock("23h 59m");
            SaveAtlasFrame(v,path,"Stash-both-"+size.Width);
        }
        v.weaponStorage=originalWeapons;
        v.SetRailClock("");
        const string recipe="Physician Recipe - Pressurised Bloodbag";
        v.marketSnapshot[recipe]=new(){key with{Name=recipe,Side="sell",Price=30000,Quantity=18}};
        foreach(int width in new[]{800,960,1201,1600,2560}){
            foreach(string item in new string[]{null,"Jacques Folly Key",recipe}){
                using var trade=new TradePanel(v,item,true){Size=new(width,width==2560?720:width*9/16)};
                using var frame=new Bitmap(trade.Width,trade.Height);
                trade.DrawToBitmap(frame,trade.ClientRectangle);
                frame.Save(System.IO.Path.Combine(path,(item==null?"Trading-F7-":item==recipe?"Trading-Recipe-":"Trading-Focus-")+width+".png"));
            }
        }
        v.marketSnapshot.Remove(recipe);
        using(var panel=new TradePanel(v,null,true,true)){
            foreach(int width in new[]{960,1600}){
                panel.Size=new(width,width*9/16);
                using var frame=new Bitmap(panel.Width,panel.Height);
                panel.DrawToBitmap(frame,panel.ClientRectangle);
                frame.Save(System.IO.Path.Combine(path,"Stash-F8-"+width+".png"));
                panel.PreviewSelection(frame,path);
            }
        }
        if(!panelsOnly)v.atlasBook.CheckPlanner(v,path);
        v.SelectPage(0);
        PreviewAssistant(v,path);
        if(panelsOnly){
            using var tools=new BuddyPanel();
            tools.SetShortcuts(true,true,true,true,v.storage,false);
            tools.ClientSize=new Size(tools.ShortcutWidth,54);
            using var bitmap=new Bitmap(tools.Width,tools.Height);
            tools.DrawToBitmap(bitmap,tools.ClientRectangle);
            bitmap.Save(System.IO.Path.Combine(path,"Shortcuts.png"));
            return 0;
        }
        void Dialog(System.Windows.Forms.Form dialog,string name){
            using(dialog){
                dialog.Opacity=0;
                dialog.ShowInTaskbar=false;
                dialog.Show();
                using var frame=new System.Drawing.Bitmap(dialog.Width,dialog.Height);
                dialog.DrawToBitmap(frame,new System.Drawing.Rectangle(0,0,dialog.Width,dialog.Height));
                frame.Save(System.IO.Path.Combine(path,name+".png"));
            }
        }
        Dialog(v.SettingsWindow(),"Settings");
        Dialog(v.StyleDialog(),"Hud");
        Dialog(v.GuideWindow(),"Guide");
        Dialog(v.WelcomeWindow(false),"Welcome");
        Console.WriteLine("PASS Atlas navigation, maps and window sizes");
        return 0;
    }
    static void CheckDashboardStats(string path=null)
    {
        CheckCounterBackdrop(path);
        var journal=new List<Expedition>();
        var empty=Summarize(journal);
        if(empty.average!=null || empty.best!=null || empty.fastest!=null ||
            empty.maps.Count!=0 || LatestSession(journal).Count!=0)throw new Exception("Empty dashboard");
        static Expedition Run(string stamp,long value,int seconds,int party,string map)=>new(){
            id="Run-"+stamp+"-000-a123",result="Extracted",value=value,seconds=seconds,party=party,map=map
        };
        var win=Run("20261216-180000",200,80,2,Farm);
        win.minutes=1;
        var death=Run("20261216-173000",5000,300,3,Bridge);
        death.result="Died";
        var partial=Run("20261216-155000",200,600,0,Forest);
        partial.partial=true;
        var earlier=Run("20261216-140959",0,600,1,null);
        journal.AddRange(new[]{win,death,partial,earlier});
        var session=LatestSession(journal);
        if(session.Count!=3 || session[0]!=win || session[2]!=partial || journal.Count!=4)
            throw new Exception("Session idle gap boundary");
        var past=LatestSession(journal,session.Count);
        if(past.Count!=1 || past[0]!=earlier)throw new Exception("Past session paging");
        using(var view=new Loot()){
            view.journal.Clear();
            view.journal.AddRange(journal);
            view.RefreshStats();
            foreach(var size in new[]{new System.Drawing.Size(826,572),new System.Drawing.Size(1060,740)}){
                view.ClientSize=size;
                using var frame=new System.Drawing.Bitmap(size.Width,size.Height);
                using var g=System.Drawing.Graphics.FromImage(frame);
                foreach(int tab in new[]{OverviewPage,0,1,2}){
                    view.SelectPage(tab);
                    view.PaintHome(g);
                    var cached=view.dashboard;
                    view.PaintHome(g);
                    if(cached==null || cached!=view.dashboard || cached.Size!=size)
                        throw new Exception("Dashboard repaint invalidation");
                }
            }
            view.SelectPage(1);
            using var card=view.SessionCard();
            if(card.Width!=1080 || card.Height!=560 || view.Runs.Count!=3)
                throw new Exception("Session card");
            view.journal.Clear();
            view.RefreshStats();
            if(view.dashboard!=null || view.Runs.Count!=0)throw new Exception("Stale session");
        }
        var s=Summarize(journal);
        if(s.count!=4 || s.wins!=3 || s.longest!=2 || s.streak!=1 || s.total!=400 ||
           s.average!=133 || s.partial!=1 || s.best!=win || s.fastest!=win ||
           s.seconds!=1560 || s.perMinute!=18 || journal[0]!=win)
            throw new Exception("Dashboard records or earnings");
        if(s.maps.Count!=4 || s.groups.Count!=4 || s.groups[0].name!="Solo" ||
            s.groups[1].total!=200 || s.groups[2].wins!=0 || s.groups[3].name!="Unknown" ||
            s.maps.Find(g=>g.name==Bridge).total!=0 || s.maps[0].total!=200)
            throw new Exception("Dashboard breakdown");
        var loss=Summarize(new(){death});
        if(loss.average!=null || loss.total!=0 || loss.best!=null || loss.fastest!=null ||
            loss.seconds!=300)throw new Exception("Death is not extraction income");
        win.id="Run-20261217-000001";
        death.id="Run-20261216-235950";
        if(LatestSession(journal).Count!=1)throw new Exception("Midnight boundary");
        win.id="Run-a123";
        if(LatestSession(journal).Count!=1)throw new Exception("Missing start date");
        Console.WriteLine("PASS dashboard records, groups, extraction income and session boundaries");
    }
}
