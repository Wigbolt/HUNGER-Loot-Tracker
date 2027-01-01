// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

partial class Loot {
    public static void CheckStorageReview(){
        Init();
        void Require(bool ok,string label){if(!ok)throw new Exception(label);}
        CheckStorageQuestSlots();
        var item=products.First(p=>LearnProduct(p) && p.max>=4);
        using(var choices=new ListBox())
        using(var units=new NumericUpDown{Maximum=9999})
        using(var apply=new Button()){
            choices.Items.Add(item);
            var validateUnits=BindReviewUnits(choices,units,apply,false);
            choices.SelectedIndex=0;
            var input=units.Controls.OfType<TextBox>().Single();
            input.Text="2";
            Require(apply.Enabled,"typed units before focus loss");
            input.Text="0";
            Require(!apply.Enabled,"zero units");
            input.Text="3";
            Require(apply.Enabled,"retyped units");
            choices.BeginUpdate();
            choices.Items.Clear();
            choices.SelectedIndex=-1;
            choices.EndUpdate();
            validateUnits();
            Require(!apply.Enabled,"filter cleared selection");
        }
        Require(!LearnProduct(products.First(p=>p.name.Contains(" Recipe - "))) &&
            !LearnProduct(products.First(p=>p.name.EndsWith(" Key"))) &&
            !LearnProduct(sharedArt.Keys.First()),"unsafe artwork");
        var pixels=new int[2560*130];
        var frame=new Shelf(2,10,new(){{1,new(item.name,2,item.UnitPrice)}});
        frame.Unread[2]=new Point(112,0);
        var scan=new StorageScan(pixels);
        for(int i=0;i<3;i++){scan.Merge(frame);scan.Markers(frame);scan.TrackReview(frame);}
        var old=scan.Current;
        string key=scan.ReviewIcon(2);
        Require(key!=null && scan.ReviewIcon(1)==null,"unknown only");
        pixels[90*2560+200]=255;
        Require(key==ReviewKey(pixels,frame.Unread[2],false),"ignore stack digits");
        Require(!scan.Correct(old,2,key,item,item.max+1) && !scan.Correct(old,2,key,item,0),"invalid counts");
        Require(scan.Correct(old,2,key,item,4) && !scan.Correct(old,2,key,item,1),"stale edits");
        Require(scan.Current.Complete && !scan.Current.SavedScan && scan.Current.Cached.Contains(2) &&
            scan.Current.Slots[1].Units==2 && scan.Current.Slots[2].Units==4 && old.Missing==1,"immutable estimates");
        var prior=new Storage{Used=2,Capacity=10,Slots=new(scan.Current.Slots)};
        prior.Slots[2]=new(item.name,1,item.UnitPrice);
        Require(prior.CanRetain(scan.Current),"preserve complete scan");
        Require(scan.Correct(scan.Current,2,key,null,0) && scan.Current.Missing==1 && !scan.CanUndo(2),"undo");
        StorageScan Estimated(int count){
            var page=new Shelf(count+1,10,new(frame.Read));
            for(int id=2;id<=count+1;id++)page.Unread[id]=new Point(112*id,0);
            var active=new StorageScan(pixels);
            for(int i=0;i<3;i++){active.Merge(page);active.Markers(page);active.TrackReview(page);}
            foreach(int id in page.Unread.Keys)
                Require(active.Correct(active.Current,id,active.ReviewIcon(id),item,4),"manual setup");
            return active;
        }
        foreach(int count in new[]{1,2}){
            var active=Estimated(count);
            var corrected=new Shelf(count+1,10,new());
            for(int id=2;id<=count+1;id++)corrected.Read[id]=new("Scanned",1,100);
            Require(!active.Merge(corrected) && !active.Verifying,"first read is not a layout change");
            Require(active.Merge(corrected) && active.ResetReason==null && active.Current.Slots[1]==frame.Read[1] &&
                corrected.Read.All(p=>active.Current.Confirmed(p.Key) && active.Current.Slots[p.Key]==p.Value),
                "two reads override edits without losing another page");
        }
        var anchor=Estimated(1);
        var mismatch=new Shelf(2,10,new(){{1,new("Replacement",1,100)},{2,anchor.Current.Slots[2]}});
        Require(!anchor.Merge(mismatch) && anchor.Merge(mismatch) && anchor.Current.Slots[1]==frame.Read[1] &&
            anchor.Current.Confirmed(2),"a manual match cannot anchor an isolated replacement");
        Stock small=new("Stack",3,10),large=small with {Units=15};
        StorageScan WithManual(int source)=>new(){Current=new Storage{Used=2,Capacity=80,
            Slots=new(){[9]=small,[source]=large},Cached=[9],Manual=[9]}};
        foreach(int cover in new[]{0,1,2,3})
        foreach(bool leadSource in new[]{false,true})
        foreach(bool swap in new[]{false,true}){
            int source=cover==3?20:10;
            var swaps=WithManual(source);
            var priorSwap=swaps.Current;
            var ahead=leadSource?small:large;
            var interim=new Shelf(2,80,new(){[9]=ahead,[source]=ahead});
            Require(!swaps.Merge(interim),"unconfirmed interim stack");
            if(cover!=0){
                var hidden=new Shelf(2,80,new(){[9]=large}){Partial=cover==3,Titled=cover==3?9:0};
                if(cover==1)hidden.Unread[source]=new(1075,275);
                Require(!swaps.Merge(hidden) && !swaps.Merge(hidden) && swaps.Verifying &&
                    swaps.Current==priorSwap,"covered stack duplicated on manual promotion");
            }
            var clear=new Shelf(2,80,new(){[9]=large,[source]=swap?small:large});
            if(cover!=0 || swap || leadSource)
                Require(!swaps.Merge(clear) && swaps.Current==priorSwap,"first clear frame confirmed half a swap");
            Require(swaps.Merge(clear) && swaps.Current.Manual.Count==0 && swaps.Current.Cached.Count==0 &&
                swaps.Current.Vendor==(swap?180:300),"two clear reads failed to confirm stack quantities");
        }
        foreach(bool reverse in new[]{false,true}){
            var mixed=WithManual(10);
            var other=large with {Name="Other"};
            mixed.Current.Slots[10]=other;
            var moved=new Shelf(2,80,new());
            foreach(int id in reverse?new[]{10,9}:new[]{9,10})moved.Read[id]=id==9?other:small;
            Require(!mixed.Merge(moved) && mixed.Merge(moved) && !mixed.Current.Confirmed(10) &&
                mixed.Current.Confirmed(9),"changed source is not confirmed twice");
            Require(!mixed.Merge(moved) && mixed.Merge(moved) && mixed.Current.Cached.Count==0 &&
                mixed.Current.Vendor==180,"both moved items require independent confirmation");
        }
        var remote=WithManual(20);
        var pageNine=new Shelf(2,80,new(){[9]=large});
        Require(!remote.Merge(pageNine) && remote.Merge(pageNine) && remote.Current.Cached.SetEquals([20]),
            "remote duplicate cannot publish history");
        var pageTwenty=new Shelf(2,80,new(){[20]=small});
        Require(!remote.Merge(pageTwenty) && remote.Merge(pageTwenty) && remote.Current.Cached.Count==0 &&
            remote.Current.Vendor==180,"remote source did not settle");
        var folder=Directory.CreateTempSubdirectory();
        try{
            string a=Path.Combine(folder.FullName,"a.json"),b=Path.Combine(folder.FullName,"b.json");
            string path=Path.Combine(folder.FullName,"stash.json");
            UserData.SaveJson(path,prior);
            string before=File.ReadAllText(path);
            var estimate=Estimated(1).Current;
            estimate.HistoryPending=true;
            var writer=new StorageSave(path,estimate,false,null);
            writer.Write();
            Require(writer.Status==StorageSave.State.Retained && File.ReadAllText(path)==before,
                "late disk recovery protects complete scan when last slot manually estimated");
            UpdateSuggestion(a,key,item);
            Require(ReadSuggestions(a)[key]==item.name && ReadSuggestions(b).Count==0,"separate profiles");
            UpdateSuggestion(a,key,null);
            Require(ReadSuggestions(a).Count==0,"forget");
        }finally{folder.Delete(true);}
        Console.WriteLine("PASS stash correction, estimates, undo, local suggestions and ambiguity");
    }
}
