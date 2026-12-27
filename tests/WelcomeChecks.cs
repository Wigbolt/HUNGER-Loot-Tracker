// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;

partial class Loot {
    static void CheckSetupViewport(Form dialog,int width){
        // 720p, a 48 DIP taskbar and standard vertical bars at 125% / 150%.
        var canvas=dialog.AutoScrollMinSize;
        foreach(var (available,bar) in new[]{(606,21),(594,26)}){
            int visible=width-(canvas.Height>available?bar:0);
            if(!dialog.AutoScroll || canvas.Width>visible ||
                dialog.Controls.Cast<Control>().Any(c=>c.Right>canvas.Width || c.Bottom>canvas.Height))
                throw new Exception($"Setup needs horizontal scrolling at {width}x{available}: {dialog.Text}");
        }
    }

    static void CheckWelcome(){
        if(WelcomeFor("",false,0,false)!=WelcomeKind.First ||
            WelcomeFor("crafting-v1",true,1,true)!=WelcomeKind.Returning ||
            WelcomeFor("",true,0,false)!=WelcomeKind.Returning ||
            WelcomeFor("",false,3,false)!=WelcomeKind.Returning ||
            WelcomeFor("",false,0,true)!=WelcomeKind.Returning ||
            WelcomeFor(Tour,true,1,true)!=WelcomeKind.None ||
            WelcomeFor(Tour,false,0,false)!=WelcomeKind.None)
            throw new Exception("Welcome route or first launch after RC84");
        var opt=new SetupOptions{Seen=Tour,Hidden=new[]{"Cook"},Sound=false};
        var dir=Path.Combine(Path.GetTempPath(),Path.GetRandomFileName());
        var path=Path.Combine(dir,"setup.json");
        try{
            var legacy=System.Text.Json.JsonSerializer.Deserialize<SetupOptions>("{\"Recipes\":false}");
            if(legacy.IndividualPrices || legacy.BookEnabled || !legacy.Market || legacy.AutoStart!=null)throw new Exception("Legacy defaults");
            SetupStore.Save(path,opt);
            var saved=System.Text.Json.JsonSerializer.Deserialize<SetupOptions>(File.ReadAllText(path));
            if(saved.Sound || saved.Seen!=Tour || saved.Hidden.Single()!="Cook")throw new Exception("Setup round trip");
            var filtered=FilterRecipes(saved);
            if(craftHints.Count>0 && (filtered.ContainsKey("Flour") || !filtered.ContainsKey("Polished Firing Pin") ||
                FilterRecipes(new SetupOptions()).Count!=craftHints.Count))throw new Exception("Profession filter");
            saved.Recipes=false;
            if(FilterRecipes(saved).Count!=0)throw new Exception("Prices only");
        }finally{
            if(File.Exists(path))File.Delete(path);
            if(Directory.Exists(dir))Directory.Delete(dir);
        }
        CheckPreferenceSave();
        CheckPreferenceStartup();
        Console.WriteLine("PASS RC84, clean setup, one-time offer, persistence and profession filters");
    }
    public static void CheckPreferenceStartup(){
        if(SetupPath!=Path.Combine(AppContext.BaseDirectory,"quick-setup.json") || File.Exists(SetupPath))
            throw new InvalidOperationException("Expected a fresh preferences fixture");
        var old=setup;
        var recipes=visibleRecipes;
        try{
            if(!LoadSetup() || !setup.Market || WelcomeFor(setup.Seen,false,0,false)!=WelcomeKind.First || File.Exists(SetupPath))
                throw new Exception("Clean setup did not use first-install defaults");
            SetupStore.Save(SetupPath,new(){Seen=Tour,Market=false,Hidden=["Cook"],Sound=false,AutoStart=false});
            var before=File.ReadAllBytes(SetupPath);
            using(var held=File.Open(SetupPath,FileMode.Open,FileAccess.Read,FileShare.None)){
                if(LoadSetup() || setup.Market)throw new Exception("Locked preferences enabled market defaults");
                int prompts=0;
                if(LoadSetup(()=>{prompts++;return false;}) || setup.Market || prompts!=1)
                    throw new Exception("Cancelled startup continued");
                if(!LoadSetup(()=>{held.Dispose();prompts++;return true;}) || prompts!=2)
                    throw new Exception("Unlock did not retry");
            }
            if(setup.Market || setup.Sound || setup.AutoStart!=false || setup.Hidden.Single()!="Cook" ||
               WelcomeFor(setup.Seen,false,0,true)!=WelcomeKind.None || !File.ReadAllBytes(SetupPath).SequenceEqual(before))
                throw new Exception("Unlock lost preferences");
            // A file that disappears during a retry is not a new installation.
            using(var held=File.Open(SetupPath,FileMode.Open,FileAccess.Read,FileShare.None)){
                bool Retry(){
                    if(!File.Exists(SetupPath))return false;
                    held.Dispose();
                    File.Delete(SetupPath);
                    return true;
                }
                if(LoadSetup(Retry) || setup.Market)throw new Exception("Missing retry reopened onboarding");
            }
            const string damaged="{\"Hidden\":null}";
            File.WriteAllText(SetupPath,damaged);
            if(!LoadSetup() || setup.Market || WelcomeFor(setup.Seen,false,0,true)!=WelcomeKind.Returning ||
                File.ReadAllText(SetupPath)!=damaged)throw new Exception("Damaged setup recovery");
        }finally{
            setup=old;
            visibleRecipes=recipes;
            File.Delete(SetupPath);
        }
        Console.WriteLine("PASS first install, unattended lock, cancel, retry, missing retry and damaged setup recovery");
    }
    static void CheckPreferenceSave(){
        var dir=Directory.CreateTempSubdirectory("buddy-setup-");
        string path=Path.Combine(dir.FullName,"quick-setup.json"),style=Path.Combine(dir.FullName,"hud-style.txt");
        string profile=Path.Combine(dir.FullName,"TraderProfile.txt");
        var current=new HudStyle{mode=1,opacity=83};
        var original=new SetupOptions{Seen=Tour,Sound=false,Hidden=["Cook"]};
        int applied=0;
        void Apply(HudStyle next){current=next;applied++;}
        try{
            SetupStore.Save(path,original);
            UserData.Write(profile,"Main");
            byte[] json=File.ReadAllBytes(path);
            void Block(string locked,bool switchProfile=false){
                byte[] before=File.Exists(style)?File.ReadAllBytes(style):null;
                var draft=original.Copy();
                draft.Sound=true;
                using(var held=File.Open(locked,FileMode.Open,FileAccess.Read,FileShare.Read))
                    try{
                        SaveWelcome(path,draft,style,current,3,Apply,switchProfile?()=>UserData.Write(profile,"Second"):null);
                        throw new Exception("Saved through lock "+locked);
                    }catch(Exception e)when(e is IOException or UnauthorizedAccessException){}
                // Cancel the failed edit. Reopening must see exactly the prior state.
                if(applied!=0 || current.mode!=1 || SetupStore.Load(path).Sound || !File.ReadAllBytes(path).SequenceEqual(json) ||
                    (before==null?File.Exists(style):!File.ReadAllBytes(style).SequenceEqual(before)) ||
                    File.ReadAllText(profile)!="Main" || dir.GetFiles().Length!=(before==null?2:3))
                    throw new Exception("Partial preferences after "+locked);
            }
            Block(path);
            UserData.Write(style,current.Encode()+"\r\n");
            Block(style);Block(path);Block(profile,true);
            Block(path);Block(style);
            // B must not report success and then get overwritten by A's rollback.
            void Compete(){
                try{SaveWelcome(path,original,style,current,2,Apply,null);}
                catch(IOException){return;}
                throw new Exception("Overlapping preferences accepted");
            }
            var failure=new IOException("Profile write failed");
            var other=original.Copy();
            other.Sound=true;
            try{
                SaveWelcome(path,other,style,current,3,Apply,()=>{
                    System.Threading.Tasks.Task.Run(Compete).GetAwaiter().GetResult();
                    throw failure;
                });
                throw new Exception("Profile failure ignored");
            }catch(IOException e)when(ReferenceEquals(e,failure)){}
            if(applied!=0 || !File.ReadAllBytes(path).SequenceEqual(json) || File.ReadAllText(style)!=current.Encode()+"\r\n")
                throw new Exception("Concurrent rollback changed preferences");
            var retry=SetupStore.Load(path);
            retry.Sound=true;
            SaveWelcome(path,retry,style,current,3,next=>{Compete();Apply(next);},()=>UserData.Write(profile,"Second"));
            if(applied!=1 || current.mode!=3 || current.opacity!=83 || File.ReadAllText(style)!=current.Encode() ||
                !SetupStore.Load(path).Sound || SetupStore.Load(path).Hidden.Single()!="Cook" ||
                File.ReadAllText(profile)!="Second" || dir.GetFiles().Length!=3)
                throw new Exception("Preference retry");
        }finally{dir.Delete(true);}
        Console.WriteLine("PASS preference locks in both orders, cancel, profile rollback and retry");
    }
    static void CheckVisibilityMenu(Form form){
        var button=form.Controls.OfType<Button>().Single(b=>b.Text.StartsWith("Overlay visibility"));
        foreach(string choice in new[]{"Inventory + loot","Always","Inventory only","Raid + panels","Off","Always"}){
            button.PerformClick();
            var menu=button.ContextMenuStrip;
            var item=menu.Items.Cast<ToolStripItem>().Single(i=>i.Text.EndsWith(choice));
            var bounds=item.Bounds;
            var mouse=new MouseEventArgs(MouseButtons.Left,1,bounds.Left+12,bounds.Top+bounds.Height/2,0);
            foreach(string method in new[]{"OnMouseDown","OnMouseUp"})
                typeof(ToolStrip).GetMethod(method,System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)
                    .Invoke(menu,new object[]{mouse});
            if(menu.Visible || menu.IsDisposed || !button.Text.Contains(choice))
                throw new Exception("Visibility selection failed: "+choice);
        }
        Console.WriteLine("PASS repeated overlay dropdown mouse selections");
    }
    public static int PreviewWelcome(string folder){
        Init();
        Application.EnableVisualStyles();
        using var app=new Loot();
        using var icon=new Icon("work/Source/Tracker.ico");
        app.Icon=icon;
        foreach(bool returning in new[]{true,false}){
            var path=Path.Combine(folder,"tour-test-"+Guid.NewGuid()+".json");
            using var form=app.WelcomeWindow(returning,path);
            CheckSetupViewport(form,940);
            form.Opacity=0;
            form.ShowInTaskbar=false;
            form.Show();
            using var image=new Bitmap(form.Width,form.Height);
            void Save(string name){
                form.DrawToBitmap(image,new Rectangle(Point.Empty,image.Size));
                image.Save(Path.Combine(folder,name+".png"),System.Drawing.Imaging.ImageFormat.Png);
            }
            void Click(string text)=>form.Controls.OfType<Button>().Single(b=>b.Text==text && b.Visible).PerformClick();
            PanelCheck Choice(string label)=>form.Controls.OfType<PanelCheck>().Single(b=>b.Text==label && b.Visible);
            var stack=form.Controls.OfType<PriceChoice>().Single(b=>b.Text=="Per stack (default)");
            var individual=form.Controls.OfType<PriceChoice>().Single(b=>b.Text=="Per item");
            if(!stack.Checked || individual.Checked)throw new Exception("Expected stack prices by default");
            Save(returning?"Returning":"Overlay");
            individual.PerformClick();
            if(stack.Checked || !individual.Checked)throw new Exception("Price selection");
            Save("PerItem");
            stack.PerformClick();
            if(!stack.Checked || individual.Checked)throw new Exception("Restore stack prices");
            individual.PerformClick();
            CheckVisibilityMenu(form);
            Click("G  Tinted Fade   ▸");
            Click("A  Classic   ▸");
            Click("B  Fade   ▸");
            Click("C  Engraved   ▸");
            Click("D  Tinted   ▸");
            Click("E  Split   ▸");
            Click("F  Pennant   ▸");
            Click("Medium   ▸");
            Save("StyleG");
            Choice("Loot gains").Checked=false;
            Click("Continue");
            Save("Crafting");
            Choice("Recipe hints").Checked=false;
            Click("Continue");
            Click("Select all");
            Choice("Cook").Checked=false;
            Save("Professions");
            Click("Continue");
            Save("Market");
            Choice("Market data").Checked=false;
            Click("Back");
            if(Choice("Cook").Checked)throw new Exception("Lost profession choice");
            Click("Continue");
            Click("Continue");
            Choice("Alert sound").Checked=false;
            Choice("Auto raid start").Checked=false;
            Choice("Auto raid end").Checked=false;
            Choice("Match alerts").Checked=false;
            Save("Raids");
            if(form.AcceptButton is not Button {Text:"Save settings"} || form.DialogResult!=DialogResult.None || File.Exists(path))
                throw new Exception("Premature completion");
            if(returning){
                try{
                    Click("Save settings");
                    var saved=System.Text.Json.JsonSerializer.Deserialize<SetupOptions>(File.ReadAllText(path));
                    if(saved.InventoryPriceStyle!=6 || saved.InventoryPriceSize!=2 || !saved.IndividualPrices || saved.Sound || saved.Recipes || !saved.BookEnabled || saved.Gains || saved.Market ||
                        saved.Hidden.Single()!="Cook" || WelcomeFor(saved.Seen,true,5,true)!=WelcomeKind.None)
                        throw new Exception("Returning setup");
                    var previous=setup;
                    app.ApplyPreferences(saved,app.overlayEnabled?app.hud.style.mode:-1,false);
                    if(!setup.IndividualPrices || app.showGain.Checked || setup.Market || !setup.BookEnabled || visibleRecipes.Count==0)
                        throw new Exception("Runtime switches or F6 lookup");
                    using var restarted=new Loot();
                    if(restarted.showGain.Checked || restarted.autoStart!=saved.AutoStart ||
                        restarted.autoReport!=saved.AutoEnd || restarted.matchAlerts!=saved.MatchAlerts)
                        throw new Exception("Restored preferences");
                    using var edit=restarted.WelcomeWindow(false,path,3);
                    CheckSetupViewport(edit,940);
                    edit.Opacity=0;
                    edit.ShowInTaskbar=false;
                    edit.Show();
                    var market=edit.Controls.OfType<PanelCheck>().Single(b=>b.Visible && b.Text=="Market data");
                    if(market.Checked)throw new Exception("Reopen preferences");
                    market.Checked=true;
                    edit.Controls.OfType<Button>().Single(b=>b.Text=="Save changes").PerformClick();
                    if(!System.Text.Json.JsonSerializer.Deserialize<SetupOptions>(File.ReadAllText(path)).Market)
                        throw new Exception("Enable after setup");
                    var restored=System.Text.Json.JsonSerializer.Deserialize<SetupOptions>(File.ReadAllText(path));
                    if(restored.InventoryPriceStyle!=6 || restored.InventoryPriceSize!=2 || !restored.IndividualPrices || restored.Gains || restored.Recipes || restored.Sound || restored.Hidden.Single()!="Cook")
                        throw new Exception("Saving one tab overwrote other choices");
                    setup=previous;visibleRecipes=FilterRecipes(previous);
                }finally{File.Delete(path);}
            }else{
                form.Close();
                if(File.Exists(path))throw new Exception("Cancelled setup saved");
            }
        }
        return 0;
    }
}
