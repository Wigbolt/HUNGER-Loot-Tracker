// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Windows.Forms;

partial class Loot {
    static bool ReviewMatches(string name,string query)=>
        name.Contains(query,StringComparison.OrdinalIgnoreCase);
    static bool ReviewProduct(Product p)=>p!=null && !p.skin && p.name!=KeyLabel &&
        p.max>0 && p.UnitPrice is >0 and <=10000000 && !conflictingTitles.Contains(TitleKey(p.name));
    static bool LearnProduct(Product p)=>ReviewProduct(p) && !sharedArt.ContainsKey(p) &&
        !p.name.Contains("Key",StringComparison.OrdinalIgnoreCase) &&
        !p.name.Contains("Recipe",StringComparison.OrdinalIgnoreCase);

    // Keep only an exact digest of the centre of the icon. Exclude borders,
    // stack digits and the marker. Never use a suggestion as scan evidence.
    static string ReviewKey(int[] pixels,Point origin,bool wide){
        Span<int> sample=stackalloc int[16*16];
        for(int y=0;y<16;y++)for(int x=0;x<16;x++)
            sample[y*16+x]=pixels[(origin.Y+13+y*4)*2560+origin.X+(wide?30+x*10:22+x*4)]&0xffffff;
        return (wide?"W":"G")+Convert.ToHexString(SHA256.HashData(
            System.Runtime.InteropServices.MemoryMarshal.AsBytes(sample)));
    }
    static string ReviewFile=>Path.Combine(CharacterRoot,"stash-suggestions.json");
    static Dictionary<string,string> ReadSuggestions(string file){
        if(!File.Exists(file))return new();
        if(new FileInfo(file).Length>256000)throw new InvalidDataException();
        return UserData.ReadJson<Dictionary<string,string>>(file)??new();
    }
    static void UpdateSuggestion(string file,string key,Product product){
        var map=ReadSuggestions(file);
        map.Remove(key);
        if(LearnProduct(product))map[key]=product.name;
        UserData.SaveJson(file,map.TakeLast(512).ToDictionary());
    }

    sealed partial class StorageScan {
        readonly Dictionary<int,string> artwork=new();
        readonly Dictionary<int,(Stock value,bool manual)> originals=new();
        public void TrackReview(Shelf frame){
            if(ResetReason!=null){artwork.Clear();originals.Clear();}
            if(frame==null || Verifying)return;
            foreach(int id in artwork.Keys.Where(Current.Confirmed).ToArray()){
                artwork.Remove(id);
                originals.Remove(id);
            }
            foreach(var (id,p) in frame.Unread)
                if(Unresolved.Contains(id) && !frame.Read.ContainsKey(id))
                    artwork[id]=ReviewKey(buffer,p,Weapons);
        }
        public string ReviewIcon(int id)=>!Verifying && Unresolved.Contains(id) && !Current.SavedScan &&
            !Current.Confirmed(id) && (Current.Missing>0 || Current.Cached.Contains(id))?artwork.GetValueOrDefault(id):null;
        public bool CanUndo(int id)=>originals.ContainsKey(id);
        public bool Correct(Storage expected,int id,string key,Product product,int units){
            if(id<1 || id>Current.GridSize || Current!=expected || key==null || ReviewIcon(id)!=key)return false;
            Stock value;
            bool manual=product!=null;
            if(product==null){
                if(!originals.Remove(id,out var original))return false;
                (value,manual)=original;
            }else{
                if(!ReviewProduct(product) || units<1 || units>Math.Min(9999,Weapons?1:product.max))return false;
                originals.TryAdd(id,(Current.Slots.GetValueOrDefault(id),Current.Manual.Contains(id)));
                value=new(product.name,units,product.UnitPrice);
            }
            var next=new Storage{Used=Current.Used,Capacity=Current.Capacity,Seen=DateTime.Now,
                Slots=new(Current.Slots),Cached=new(Current.Cached),Manual=new(Current.Manual),FromCompleteScan=false};
            if(manual)next.Manual.Add(id);else next.Manual.Remove(id);
            if(value==null){next.Slots.Remove(id);next.Cached.Remove(id);}
            else{next.Slots[id]=value;next.Cached.Add(id);}
            previous.Remove(id);
            possibleReturns.Remove(id);
            Current=next;
            return true;
        }
    }

    static Action BindReviewUnits(ListBox list,NumericUpDown count,Button apply,bool weapons){
        // Value is committed on focus loss. Validate the text while typing
        // without forcing the editor to reformat a partially entered number.
        void ValidateUnits(){
            var selected=list.SelectedItem as Product;
            apply.Enabled=selected!=null && int.TryParse(count.Text,out int units) &&
                units>=1 && units<=(weapons?1:Math.Min(9999,selected.max));
        }
        count.TextChanged+=(_,_)=>ValidateUnits();
        list.SelectedIndexChanged+=(_,_)=>ValidateUnits();
        ValidateUnits();
        return ValidateUnits;
    }

    sealed partial class TradePanel {
        void CorrectSlot(StorageScan scan,int id,string key){
            var expected=Store;
            if(scan!=ActiveScan || scan.Current!=expected || key!=scan.ReviewIcon(id))return;
            string file=ReviewFile;
            string failure="Could not access local suggestions.";
            string saved=null;
            try{saved=ReadSuggestions(file).GetValueOrDefault(key);}
            catch(Exception e) when(e is IOException or UnauthorizedAccessException or InvalidDataException or System.Text.Json.JsonException){
                MessageBox.Show(this,failure,Brand);
            }
            var options=products.Where(ReviewProduct).DistinctBy(p=>p.name).OrderBy(p=>p.name).ToArray();
            var suggestion=options.FirstOrDefault(p=>p.name==saved && LearnProduct(p));
            var slot=expected.Slots.GetValueOrDefault(id);
            using var dialog=new Form{Text="Review slot "+id,ClientSize=new Size(460,380),
                FormBorderStyle=FormBorderStyle.FixedDialog,StartPosition=FormStartPosition.CenterParent,
                MaximizeBox=false,MinimizeBox=false,ShowInTaskbar=false,AutoScaleMode=AutoScaleMode.Dpi};
            var prompt=new Label{Text="Search by name. Check the stack size before applying.",Bounds=new(14,12,430,23)};
            var search=new TextBox{Bounds=new(14,38,432,26)};
            var list=new ListBox{Bounds=new(14,70,432,148),FormattingEnabled=true};
            var countLabel=new Label{Text="Units",Bounds=new(14,225,80,24)};
            var count=new NumericUpDown{Bounds=new(100,222,90,25),Maximum=9999,
                Value=scan.Weapons?1:slot?.Units??0,Enabled=!scan.Weapons};
            var remember=new CheckBox{Bounds=new(14,254,430,25),Text="Suggest this name for this character next time"};
            var note=new Label{Bounds=new(14,284,432,40),Text="Corrections stay estimated until verified by a scan."};
            var apply=new Button{Text="Apply",Bounds=new(344,332,102,32),DialogResult=DialogResult.OK};
            var undo=new Button{Text="Undo edit",Bounds=new(14,332,100,32),Enabled=scan.CanUndo(id),DialogResult=DialogResult.Retry};
            var forget=new Button{Text="Forget hint",Bounds=new(122,332,100,32),Enabled=saved!=null,DialogResult=DialogResult.Ignore};
            var cancel=new Button{Text="Cancel",Bounds=new(234,332,102,32),DialogResult=DialogResult.Cancel};
            dialog.Controls.AddRange([prompt,search,list,countLabel,count,remember,note,apply,undo,forget,cancel]);
            dialog.CancelButton=cancel;
            var validateUnits=BindReviewUnits(list,count,apply,scan.Weapons);
            void ValidateChoice(){
                var p=list.SelectedItem as Product;
                remember.Enabled=LearnProduct(p);
                if(!remember.Enabled)remember.Checked=false;
                int max=p==null?0:scan.Weapons?1:Math.Min(9999,p.max);
                if(max==1 && count.Value==0)count.Value=1;
                countLabel.Text="Units"+" / "+max;
            }
            void Filter(){
                list.BeginUpdate();
                list.Items.Clear();
                list.Items.AddRange(options.Where(p=>ReviewMatches(p.name,search.Text.Trim())).ToArray());
                list.SelectedIndex=-1;
                list.EndUpdate();
                ValidateChoice();
                validateUnits(); // Items.Clear may not raise SelectedIndexChanged.
            }
            search.TextChanged+=(_,_)=>Filter();
            list.SelectedIndexChanged+=(_,_)=>ValidateChoice();
            Filter();
            if(slot!=null)list.SelectedItem=options.FirstOrDefault(p=>p.name==slot.Name);
            else if(suggestion!=null){
                list.SelectedItem=suggestion;
                prompt.Text="Local suggestion selected. Verify the name and units.";
            }
            var result=dialog.ShowDialog(this);
            if(result is not (DialogResult.OK or DialogResult.Retry or DialogResult.Ignore) || file!=ReviewFile)return;
            var chosen=list.SelectedItem as Product;
            if(result==DialogResult.OK && chosen==null)return; // Only Undo may clear an edit.
            if(result!=DialogResult.Ignore){
                if(scan!=ActiveScan || Store!=expected || !scan.Correct(expected,id,key,
                    result==DialogResult.Retry?null:chosen,(int)count.Value)){
                    MessageBox.Show(this,"Scan changed. Reopen this slot.",Brand);
                    return;
                }
                owner.RecordStorage(scan.Current,scan.Weapons);
                Reload();
            }
            if(result==DialogResult.Ignore || result==DialogResult.OK && (remember.Checked || saved!=null && saved!=chosen?.name)){
                try{UpdateSuggestion(file,key,result==DialogResult.OK && remember.Checked?chosen:null);}
                catch(Exception e) when(e is IOException or UnauthorizedAccessException or InvalidDataException or System.Text.Json.JsonException){
                    MessageBox.Show(this,failure,Brand);
                }
            }
        }
    }
}
