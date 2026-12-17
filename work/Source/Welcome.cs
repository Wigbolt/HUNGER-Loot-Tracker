// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Forms;

partial class Loot {
    // Change this key only for a new feature tour, not for each patch.
    const string Tour="setup-v2";
    sealed class SetupOptions {
        public bool Recipes {get;set;}=true;
        public bool Sound {get;set;}=true;
        public string[] Hidden {get;set;}=Array.Empty<string>();
        public string Seen {get;set;}="";
    }
    static SetupOptions setup=new();
    static Dictionary<string,string[]> visibleRecipes;
    static string SetupPath=>Path.Combine(Path.GetDirectoryName(positionFile),"quick-setup.json");
    static Dictionary<string,string[]> FilterRecipes(SetupOptions options){
        var result=new Dictionary<string,string[]>();
        if(!options.Recipes)return result;
        foreach(var pair in craftHints){
            var rows=pair.Value.Where(row=>{
                int split=row.LastIndexOf(" ×",StringComparison.Ordinal);
                return split>0 && Catalog.Recipes.TryGetValue(row.Substring(0,split),out var recipe)
                    && !options.Hidden.Contains(recipe.Job);
            }).ToArray();
            if(rows.Length>0)result.Add(pair.Key,rows);
        }
        return result;
    }
    static void LoadSetup(){
        try{
            if(File.Exists(SetupPath)){
                var saved=JsonSerializer.Deserialize<SetupOptions>(File.ReadAllText(SetupPath));
                if(saved?.Hidden!=null)setup=saved;
            }
        }catch(Exception e)when(e is IOException or UnauthorizedAccessException or JsonException){}
        visibleRecipes=FilterRecipes(setup);
    }
    static void StoreSetup(string path,SetupOptions options){
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var tmp=path+".tmp";
        File.WriteAllText(tmp,JsonSerializer.Serialize(options));
        File.Move(tmp,path,true);
    }
    enum WelcomeKind { None,First,Returning }
    static WelcomeKind WelcomeFor(string seen,bool guide,int runs,bool configured)=>
        seen==Tour?WelcomeKind.None:guide || runs>0 || configured?WelcomeKind.Returning:WelcomeKind.First;

    bool StartupWelcome(){
        if(IsDisposed || Disposing)return false;
        var kind=WelcomeFor(setup.Seen,File.Exists(GuideFile),journal.Count,
            File.Exists(StylePath) || File.Exists(positionFile) || File.Exists(SetupPath));
        return kind==WelcomeKind.None || ShowWelcome(this,kind==WelcomeKind.Returning);
    }
    bool ShowWelcome(Form parent,bool returning){
        using var dialog=WelcomeWindow(returning);
        return dialog.ShowDialog(parent)==DialogResult.OK;
    }

    partial class PriceLayer {
        public static Bitmap Example(bool show){
            using var stream=Resource("guide");
            using var shot=new Bitmap(stream);
            var image=new Bitmap(540,720);
            using var g=Graphics.FromImage(image);
            g.Clear(Color.FromArgb(21,19,17));
            g.DrawImageUnscaled(shot,0,0);
            if(!show || !craftHints.TryGetValue("Flour",out var rows))return image;
            int index=Array.FindIndex(rows,r=>Output(r)=="Fresh Baguette");
            if(index<0)return image;
            using var strip=MakeStrip(rows,484,index);
            using var detail=MakeDetail(Output(rows[index]),484);
            g.DrawImageUnscaled(strip,28,365);
            int x=28+Center(484,rows.Length,index);
            using var thread=new Pen(Gold,2);
            g.DrawLine(thread,x,477,x,518);
            g.DrawImageUnscaled(detail,28,518);
            return image;
        }
    }

    sealed class JobButton:Button {
        public bool Selected;
        public JobButton(){DoubleBuffered=true;Cursor=Cursors.Hand;}
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;
            bool hot=Focused || ClientRectangle.Contains(PointToClient(Cursor.Position));
            g.Clear(Parent.BackColor);
            DashBox(g,ClientRectangle,Selected?Color.FromArgb(52,42,30):Rail,hot?Gold:DashBorder);
            DashText(g,Selected?"✓":"○",new Rectangle(9,0,20,Height),16,Selected?Gold:Muted,true,true);
            DashText(g,Text,new Rectangle(34,0,Width-38,Height),14,Selected?Paper:Muted,Selected);
        }
    }

    Form WelcomeWindow(bool returning,string preferencesPath=null){
        var area=Screen.FromControl(this).WorkingArea;
        var form=ReportWindow("HUNGER  /  Quick setup",Math.Min(976,area.Width-32),Math.Min(620,area.Height-54));
        form.BackColor=Color.FromArgb(25,23,21);
        form.AutoScroll=true;
        form.AutoScrollMinSize=new Size(956,604);
        var jobs=Catalog.Recipes.Values.Select(r=>r.Job).Distinct().OrderBy(j=>j).ToArray();
        var hidden=new HashSet<string>(setup.Hidden);
        hidden.IntersectWith(jobs);
        bool recipes=setup.Recipes,sound=setup.Sound;
        int mode=overlayEnabled?hud.style.mode:-1,step=0;
        var art=PriceLayer.Example(true);
        var plain=PriceLayer.Example(false);
        var alert=new Bitmap(408,160);
        using(var toast=new MatchToast("Match found","Your expedition is launching.",Icon,()=>false))
            toast.DrawToBitmap(alert,new Rectangle(Point.Empty,alert.Size));
        form.Disposed+=delegate{art.Dispose();plain.Dispose();alert.Dispose();};
        var choices=new List<(Button button,int page,Func<bool> active)>();
        var next=ReportButton(form,"Continue",196,540,284,true);
        var back=ReportButton(form,"Back",32,540,152);
        form.AcceptButton=next;
        void RefreshChoices(){
            form.SuspendLayout();
            back.Visible=step>0;
            next.Text=step==2?"Save settings":"Continue";
            foreach(var pair in choices){
                var b=pair.button;
                b.Visible=pair.page==step;
                if(pair.active==null)continue;
                bool selected=pair.active();
                if(b is JobButton job)job.Selected=selected;
                b.AccessibleDescription=selected?"Selected":"Not selected";
                b.BackColor=selected?Gold:Rail;
                b.ForeColor=selected?Surface:Paper;
                b.Invalidate();
            }
            form.ResumeLayout();
            form.Invalidate();
        }
        void Pick(int page,string text,int x,int y,int w,Func<bool> active,Action click){
            var b=ReportButton(form,text,x,y,w);
            b.Click+=delegate{click();RefreshChoices();};
            choices.Add((b,page,active));
        }
        string[] modes={"Always","Inventory + loot","Inventory only","Off"};
        string[] notes={"Keep the counter visible throughout a raid.","Show it while managing items or looting.","Show it only in your own inventory.","Hide the overlay until you turn it on again."};
        for(int i=0;i<4;i++){
            int m=i==3?-1:i;
            Pick(0,modes[i],32+228*(i%2),208+50*(i/2),220,()=>mode==m,()=>mode=m);
        }
        Pick(1,"Show recipes",32,194,220,()=>recipes,()=>recipes=true);
        Pick(1,"Prices only",260,194,220,()=>!recipes,()=>recipes=false);
        Pick(1,"Select all",350,252,130,null,()=>{hidden.Clear();recipes=true;});
        for(int i=0;i<jobs.Length;i++){
            string job=jobs[i];
            var button=new JobButton{Text=job,Bounds=new Rectangle(32+151*(i%3),308+48*(i/3),145,40)};
            form.Controls.Add(button);
            choices.Add((button,1,()=>recipes&&!hidden.Contains(job)));
            button.Click+=delegate{
                if(!recipes){recipes=true;hidden=new HashSet<string>(jobs);}
                if(!hidden.Add(job))hidden.Remove(job);
                if(hidden.Count==jobs.Length){recipes=false;hidden.Clear();}
                RefreshChoices();
            };
        }
        Pick(2,"Sound on",32,204,220,()=>sound,()=>sound=true);
        Pick(2,"Silent",260,204,220,()=>!sound,()=>sound=false);
        Pick(2,"Play sample",32,258,160,null,PreviewAlert);
        void MoveTo(int page){
            step=page;
            form.AutoScrollPosition=Point.Empty;
            RefreshChoices();
            next.Focus();
        }
        back.Click+=delegate{MoveTo(step-1);};
        next.Click+=delegate{
            if(step<2){MoveTo(step+1);return;}
            try{
                var options=new SetupOptions{Recipes=recipes,Sound=sound,Hidden=hidden.ToArray(),Seen=Tour};
                var style=HudStyle.Parse(hud.style.Encode());
                if(mode>=0 && style.mode!=mode){style.mode=mode;SaveStyle(style);ApplyStyle(style);}
                StoreSetup(preferencesPath??SetupPath,options);
                setup=options;
                visibleRecipes=FilterRecipes(options);
                hover.Clear();
                prices.ClearAll();
                if(overlayEnabled!=(mode>=0))Toggle();
                form.DialogResult=DialogResult.OK;
            }catch(Exception ex)when(ex is IOException or UnauthorizedAccessException){
                MessageBox.Show(form,ex.Message,"Could not save setup");
            }
        };
        form.Paint+=(_,e)=>{
            var g=e.Graphics;
            g.TranslateTransform(form.AutoScrollPosition.X,form.AutoScrollPosition.Y);
            void Label(string s,int y,int size,Color color,bool title=false)=>
                SettingText(g,s,new Rectangle(32,y,448,size+12),size,color,title);
            string[] headings={"Overlay","Crafting","Alerts"};
            for(int i=0;i<3;i++){
                int x=32+152*i;
                DashText(g,$"0{i+1}   {headings[i]}",new(x,26,144,30),15,i==step?Gold:DashMuted,true);
                using var rule=new Pen(i<=step?Gold:DashBorder,2);
                g.DrawLine(rule,x,63,x+143,63);
            }
            void Caption(string s)=>DashText(g,s,new(526,574,414,26),14,DashMuted,false,true);
            if(step==0){
                Label(returning?"Welcome back":"Your loot overlay",88,32,Paper,true);
                Label(returning?"Review your settings. Your raid history stays intact.":"Track the value of what you pick up during a raid.",137,16,DashMuted);
                Label("When should the overlay appear?",169,18,Paper,true);
                Label(notes[mode<0?3:mode],312,16,Gold);
                Label(returning?"Starting a raid":"Your first raid",388,22,Paper,true);
                Label("Set HUNGER to English for automatic detection.",428,16,DashMuted);
                Label("After spawning, open your inventory with Tab.",456,16,DashMuted);
                Label("That first scan sets your starting value.",484,16,DashMuted);
                if(mode==0 || mode==1)g.DrawImage(plain,new Rectangle(526,30,414,552));
                else{
                    Banner(g,new(526,30,414,276));
                    using var shade=new SolidBrush(Color.FromArgb(155,20,17,14));
                    g.FillRectangle(shade,526,30,414,276);
                    DashText(g,mode<0?"Overlay off":"Inventory only",new(526,136,414,44),22,Paper,true,true);
                    DashText(g,mode<0?"No in-game prices or recipes":"Open your inventory to see prices",
                        new(526,180,414,28),16,Paper,false,true);
                }

                DashBox(g,new(526,332,414,216),Rail,DashBorder);
                DashText(g,"DURING A RAID",new(526,350,414,28),13,Gold,true,true);
                if(mode==0){
                    var style=hud.style;
                    float scale=Math.Min(1f,360f/style.HudWidth);
                    var state=g.Save();
                    g.TranslateTransform(733-style.HudWidth*scale/2,432-style.HudHeight*scale/2);
                    g.ScaleTransform(scale,scale);
                    if(style.frame)SlotFrame(g,new(0,0,style.HudWidth,style.HudHeight));
                    DrawMoney(g,12477,false,style.HudWidth,style.HudHeight,style);
                    g.Restore(state);
                }else DashText(g,mode<0?"Overlay off":"Hidden during combat",new(526,410,414,44),22,Paper,true,true);
                DashText(g,"Ctrl + F9    Toggle the overlay",new(526,492,414,32),16,DashMuted,false,true);
            }else if(step==1){
                Label("Recipes on hover",88,32,Paper,true);
                Label("Hover over a material in a raid or at the Château.",135,16,DashMuted);
                Label("Click a recipe to see what else you need.",159,16,DashMuted);
                int count=recipes?jobs.Length-hidden.Count:0;
                Label($"Professions   ·   {count} of {jobs.Length}",254,19,Paper,true);
                Label(mode<0?"These choices apply when you turn the overlay on.":
                    recipes?"Select a profession to include or hide its recipes.":"Select a profession to show only its recipes.",470,16,DashMuted);
                bool show=recipes&&!hidden.Contains("Cook");
                g.DrawImage(show?art:plain,new Rectangle(526,22,414,552));
                Caption(show?"Recipe preview    /    Flour → Fresh Baguette":"Price preview    /    Flour");
                if(!show){
                    DashText(g,recipes?"Cook recipes hidden":"Prices only",new(526,373,414,40),20,Gold,true,true);
                    DashText(g,"Flour still shows its price.",new(526,416,414,28),16,Paper,false,true);
                }
            }else{
                Label("Raid alerts",88,32,Paper,true);
                Label("Play a sound for match alerts and the reminder",135,16,DashMuted);
                Label("to open your inventory after spawning?",161,16,DashMuted);
                Label("Your setup",336,22,Paper,true);
                void Summary(string key,string value,int y){
                    Label(key,y,16,DashMuted);
                    DashText(g,value,new(196,y,284,28),16,Paper,true,false,true);
                }
                Summary("Overlay",modes[mode<0?3:mode],380);
                int selected=jobs.Length-hidden.Count;
                Summary("Crafting",!recipes?"Prices only":selected==1?jobs.First(j=>!hidden.Contains(j)):$"{selected} professions",416);
                Summary("Sound",sound?"On":"Silent",452);
                DashBox(g,new(526,30,414,520),Rail,DashBorder);
                DashText(g,"MATCH ALERT PREVIEW",new(526,65,414,28),13,Gold,true,true);
                g.DrawImageUnscaled(alert,529,116);
                void Tip(string s,int y)=>SettingText(g,s,new(552,y,366,28),16,DashMuted);
                SettingText(g,"Away from the game?",new(552,318,366,36),22,Paper,true);
                Tip("Click the alert to return to HUNGER.",366);
                Tip("Silent mode keeps visual alerts available.",394);
                Tip(matchAlerts?"Match alerts are enabled in Settings.":"Match alerts are off in Settings.",440);
                Tip(autoStart?"Auto raid start is enabled.":"Turn on auto raid start to receive alerts.",468);
                Caption("Change these choices in Settings → Quick setup");
            }
        };
        RefreshChoices();
        return form;
    }
}
