// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;

partial class Loot {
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
            StoreSetup(path,opt);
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
        Console.WriteLine("PASS RC84, clean setup, one-time offer, persistence and profession filters");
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
            var handle=form.Handle;
            foreach(Control c in form.Controls)_=c.Handle;
            using var image=new Bitmap(form.Width,form.Height);
            void Save(string name){
                form.DrawToBitmap(image,new Rectangle(Point.Empty,image.Size));
                image.Save(Path.Combine(folder,name+".png"),System.Drawing.Imaging.ImageFormat.Png);
            }
            void Click(string text){
                var button=form.Controls.OfType<Button>().Single(b=>b.Text==text);
                typeof(Button).GetMethod("OnClick",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)
                    .Invoke(button,new object[]{EventArgs.Empty});
            }
            Save(returning?"Returning":"Quick-setup");
            Click("Continue");
            Click("Select all");
            Save("Crafting");
            Click("Prices only");
            Save("Prices-only");
            Click("Cook");
            Click("Continue");
            Click("Silent");
            Save(returning?"Alerts":"Silent");
            Click("Back");
            if(form.Controls.OfType<JobButton>().Single(b=>b.Selected).Text!="Cook")
                throw new Exception("Lost profession choice");
            Click("Continue");
            if(form.AcceptButton is not Button {Text:"Save settings"} || form.DialogResult!=DialogResult.None || File.Exists(path))
                throw new Exception("Premature completion");
            if(returning){
                try{
                    Click("Save settings");
                    var saved=System.Text.Json.JsonSerializer.Deserialize<SetupOptions>(File.ReadAllText(path));
                    if(form.DialogResult!=DialogResult.OK || saved.Sound || !saved.Recipes ||
                        saved.Hidden.Contains("Cook") || saved.Hidden.Length!=8 ||
                        WelcomeFor(saved.Seen,true,5,true)!=WelcomeKind.None)throw new Exception("Returning setup");
                }finally{File.Delete(path);}
            }else{
                form.Close();
                if(File.Exists(path))throw new Exception("Cancelled setup saved");
            }
        }
        return 0;
    }
}
