// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

partial class Loot {
    static void CheckPanelText(){
        using var sample=new Bitmap(900,90);
        using var g=Graphics.FromImage(sample);
        const TextFormatFlags flags=TextFormatFlags.NoPadding;
        using var probe=UiFont.Pixels(48);
        foreach(float factor in new[]{1f,1.25f,1.5f,1.75f,2f}){
            using var canvas=new Bitmap(100,50);
            using var surface=Graphics.FromImage(canvas);
            using var enlarged=UiFont.Pixels(48*factor);
            int measured=TextRenderer.MeasureText(surface,"Hg",enlarged,Size.Empty,flags).Height;
            textCorrections.Add(surface,new(FitPanelText(probe.GetHeight(96),measured)));
            foreach(var (label,px,width) in new[]{
                ("Shop offers",14,88),("Value history",13,112),("Scan review",13,112),
                ("Wanted",12,63),("Companion",12,95),("Vendor each",12,110)}){
                using var face=PanelFont(surface,px*factor,UiFont.Weight.Bold);
                var extent=TextRenderer.MeasureText(surface,label,face,Size.Empty,flags);
                if(extent.Width>width || extent.Height>px*1.6 || extent.Height<px*.9)
                    throw new Exception($"Launcher text at {factor}: {label} {extent}");
            }
        }
        using var reference=new Font("Segoe UI",48,GraphicsUnit.Pixel);
        foreach(float extra in new[]{1f,1.25f,1.5f,2f}){
            using var enlarged=new Font("Segoe UI",48*extra,GraphicsUnit.Pixel);
            int height=TextRenderer.MeasureText(g,"Hg",enlarged,Size.Empty,flags).Height;
            float scale=FitPanelText(reference.GetHeight(96),height);
            if(scale>1 || Math.Abs(scale*height-reference.GetHeight(96))>2)
                throw new Exception($"Panel font correction {extra}");
            foreach(var (label,px,width,bold) in new[]{
                ("HUNGER Buddy",19,155,true),("Crafting Assistant",16,154,false),
                ("Trading Post",16,112,false),("Scroll to auto-scan",15,150,false),
                ("83/241  ·  158 left",15,150,false),("Highest bid · each",17,160,true),
                ("HUNGER Companion",14,146,false),("↗ +122%",18,105,true),("Offers",17,56,false)}){
                using var font=new Font("Segoe UI",(float)Math.Round(px*1.5*scale)*extra,
                    bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
                if(TextRenderer.MeasureText(g,label,font,Size.Empty,flags).Width>width*1.5)
                    throw new Exception($"Clipped panel text at {extra}: {label}");
            }
        }
    }

    public static int CheckScanFeedback(string folder){
        CheckPanelText();
        var s=new Storage{Used=195,Capacity=255};
        for(int i=1;i<=195;i++)s.Slots[i]=new Stock("Test",1,2476);
        for(int i=1;i<=109;i++)s.Cached.Add(i);
        var f=new ScanFeedback();
        void Check(bool ok){if(!ok)throw new Exception("Stash feedback "+f.Label);}
        Check(f.Update(s,false,0) && !f.Complete && f.Label=="86/195  ·  109 left" && f.Hint=="Scroll to auto-scan");
        Check(!f.Update(s,false,1500));
        Check(!f.Update(s,false,1550,true) && f.Hint=="Scroll to auto-scan");
        Check(f.Update(s,false,1560,reviewReady:true) && f.Hint=="Find red ! slots");
        Check(f.Update(s,false,1570,true,reviewReady:true) && f.Hint=="Hover to verify");
        Check(f.Update(s,false,1580,true,true,true) && f.Hint=="Hover or F8 review");
        s.FromCompleteScan=true;
        var restored=new ScanFeedback();
        Check(restored.Update(s,false,0,true) && restored.Hint==null && restored.Label=="195/195 saved"
            && !restored.Complete && restored.Added==0 && !restored.Update(s,false,1000));
        s.FromCompleteScan=false;
        s.Cached.Remove(1);
        Check(f.Update(s,false,1600) && f.Added==1 && !f.Complete);
        Check(f.Update(s,false,2700) && f.Added==0 && !f.Complete);
        s.Cached.Clear();
        Check(f.Update(s,true,3000) && !f.Complete);
        Check(f.Update(s,false,3100) && f.Complete && f.Label=="Scan complete");
        s.Slots.Remove(195);
        Check(f.Update(s,false,3200) && !f.Complete && f.Added==0);
        s.Slots[195]=s.Slots[1];
        Check(f.Update(s,false,3300) && f.Complete && f.Added==1);
        Check(f.Update(s,false,3800) && f.Update(s,false,4200) && !f.Update(s,false,4300));
        s.Slots[195]=new Stock("Replacement",1,2480);
        Check(!f.Update(s,false,6600) && f.Added==0 && !f.Update(s,false,6700));
        Check(f.Update(new Storage{Capacity=30},false,7000) && !f.Complete);
        var empty=new Storage{Capacity=30};
        Check(f.Label=="Empty" && f.Update(empty,false,7100,blocked:"Waiting for capture") &&
            f.Label=="Checking…" && f.Hint=="Waiting for capture");
        Check(f.Update(empty,false,7200) && f.Label=="Empty" && f.Hint==null);
        Check(f.Update(s,false,7300) && f.Complete);
        Check(f.Update(s,false,7400,blocked:"Retrying capture") && !f.Complete && f.Added==0 && f.Hint=="Retrying capture");
        string scroll=ScanFeedback.ReadHint("Uncover scrollbar","digits");
        Check(f.Update(s,true,7500,blocked:scroll) && f.Hint=="Check scrollbar");
        Check(!f.Update(s,true,7600,blocked:scroll));
        var noOcr=ScanFeedback.ReadHint("Check capacity badge","OCR unavailable");
        Check(noOcr=="Can't read badge · No OCR");
        Check(f.Update(s,true,7700,blocked:noOcr) && f.Hint=="OCR unavailable");
        Check(ScanFeedback.ReadHint("Check capacity badge","Windows OCR")=="Check capacity badge" &&
            ScanFeedback.ReadHint("Check storage tab","OCR unavailable")=="Check storage tab");
        Check(f.Update(s,true,7750,blocked:"Check capacity badge") && f.Hint=="Check badge");
        Check(f.Update(s,false,7800) && f.Complete && f.Label=="Scan complete" && f.Hint==null);
        if(folder!=null){
            Directory.CreateDirectory(folder);
            using var tools=new BuddyPanel();
            void Preview(string name,int height=54,bool weapon=false){
                tools.SetShortcuts(true,true,true,true,s,false,weaponTab:weapon,marked:true,reviewReady:name!="scroll",questKey:true);
                tools.ClientSize=new Size(tools.ShortcutWidth*height/54,height);
                using var image=new Bitmap(tools.Width,height);
                tools.DrawToBitmap(image,tools.ClientRectangle);
                image.Save(Path.Combine(folder,name+".png"));
            }
            for(int i=1;i<=109;i++)s.Cached.Add(i);
            Preview("scroll");
            s.FromCompleteScan=true;
            Preview("saved");
            s.FromCompleteScan=false;
            tools.ResetFeedback();
            s.Cached.Clear();
            for(int i=1;i<=9;i++)s.Cached.Add(i);
            Preview("cached");
            Preview("cached-small",27);
            s.Cached.Remove(1);
            Preview("confirmed");
            s.Cached.Clear();
            Preview("start");
            System.Threading.Thread.Sleep(450);
            Preview("finish");
            System.Threading.Thread.Sleep(450);
            Preview("complete");
            Preview("small",27);
            Preview("weapon",54,true);
            s.Cached.Add(1);
            Preview("weapon-review",54,true);
        }
        Console.WriteLine("PASS stash feedback, cache, pause, reopen, completion and idle");
        return 0;
    }
}
