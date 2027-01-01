// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

partial class Loot {
    // A card can hide the bag header. Observe the container before the bag
    // scan, but only a later, independently accepted insertion can add loot.
    sealed record RecipeProof(Reading Before,int Row,Rectangle Source,Product[] Family,
        byte[] Ink,Task<string> Work,long Seen,bool Repeated=false);
    RecipeProof scrolledRecipe;

    void ObserveScrolledRecipe(Bitmap frame,Point pointer){
        long now=Environment.TickCount64;
        var proof=scrolledRecipe;
        if(proof!=null && (proof.Row!=scrollRow || now-proof.Seen>1000 ||
           proof.Work!=titleWork || !visibleSlots.Contains(proof.Source)))
            proof=scrolledRecipe=null;
        if(!inContainer || scrollRow<=0 || start==null || reported || !hoverEnabled.Checked ||
           pendingTitleLoot!=null || data is not {valid:true,full:false,ambiguous:false,provisional:false}){
            scrolledRecipe=null;
            return;
        }
        if(Control.MouseButtons!=MouseButtons.None || pointer.X>=1006 ||
           (titleWork?.IsCompleted==false && proof==null))return;
        var slot=visibleSlots.Find(r=>r.Width==106 && r.Contains(pointer));
        if(slot.IsEmpty || !ItemTooltip(frame,new TagPrice{x=slot.X,y=slot.Y,width=106},null))return;
        if(proof!=null && proof.Source!=slot)proof=scrolledRecipe=null;
        var family=TitleFamily(frame,slot.X,slot.Y);
        if(family==null || startingIcons.Contains(family) ||
           !Array.TrueForAll(family,p=>p.max==1 && p.name.Contains(" Recipe - ")) ||
           data.slots.Exists(e=>e.sharedIcon==family))return;
        // Only the left strip is guaranteed fresh. Do not feed stale pixels
        // from the gap between panels to OCR or accept cut-off last letters.
        var region=TitleRegion(slot);
        int width=Math.Min(region.Width,Math.Min(1006,frame.Width)-region.Left);
        if(width<100 || region.Bottom>frame.Height || region.Right>frame.Width)return;
        using var tile=frame.Clone(region,frame.PixelFormat);
        if(width<region.Width){
            using var g=Graphics.FromImage(tile);
            g.FillRectangle(Brushes.Black,width,0,region.Width-width,region.Height);
        }
        var ink=TitleInk(tile);
        if(ink==null)return;
        for(int y=0;y<region.Height;y++)
            for(int x=width-10;x<width;x++)if(ink[y*region.Width+x]>=117)return;
        if(proof!=null && proof.Source==slot && proof.Family==family && SameTitle(ink,proof.Ink)){
            scrolledRecipe=proof with {Seen=now,Repeated=true};
            return;
        }
        scrolledRecipe=null;
        if(titleWork?.IsCompleted==false)return;
        ForgetTitle();
        titleWork=Task.Run(()=>RecognizeTitle(ink,family));
        scrolledRecipe=new(data,scrollRow,slot,family,ink,titleWork,now);
    }

    void CheckScrolledRecipe(Bitmap frame,Reading old,Reading current){
        var proof=scrolledRecipe;
        if(proof==null)return;
        if(old==null || start==null || reported || !inContainer || !showPrices.Checked || !hoverEnabled.Checked || pendingTitleLoot!=null ||
           current.full || !current.valid || current.ambiguous || current.provisional ||
           proof.Work!=titleWork || proof.Row!=scrollRow || Environment.TickCount64-proof.Seen>1000 ||
           !visibleSlots.Contains(proof.Source)){
            scrolledRecipe=null;
            return;
        }
        // A different accepted bag breaks continuity, even if it later sorts back.
        if(!current.slots.Exists(e=>e.sharedIcon==proof.Family)){
            if(old!=proof.Before)scrolledRecipe=null;
            return;
        }
        int gap=DocumentGap(current,proof.Before,proof.Family);
        var dest=current.slots.Find(e=>e.slot==gap);
        var src=proof.Source;
        if(!proof.Repeated || gap<1 || dest is not {item:null,count:1} ||
           (old!=proof.Before && DocumentGap(old,proof.Before,proof.Family)!=gap) ||
           !RecipeLeftSource(frame,src,proof.Family)){
            scrolledRecipe=null;
            return;
        }
        if(proof.Work.IsCompletedSuccessfully && ResolveTitle(proof.Family,proof.Work.Result) is {max:1} item)
            NameSlot(dest,item);
    }

    static bool RecipeLeftSource(Bitmap frame,Rectangle src,Product[] original){
        if(EmptyCorners(frame,src.X,src.Y,src.Width))return true;
        // A different shared icon is positive evidence even without its title.
        // An unreadable or still identical roll cannot confirm a transfer.
        if(TitleFamily(frame,src.X,src.Y) is {} family)return family!=original;
        return Match(frame,src.X,src.Y,container:true)!=null;
    }
}
