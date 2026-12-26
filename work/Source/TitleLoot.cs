// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

partial class Loot {
    // A title names a single item. It is never a separate addition to the HUD.
    sealed record TitleLoot(Product Item, Product[] Family, Rectangle Source, bool Container, long Seen,
        bool Closed=false);
    TitleLoot pendingTitleLoot;
    readonly HashSet<Product[]> startingIcons=new();

    // A click is not proof of removal. Require the exact accepted bag, a
    // verified hover on its last slot and an unchanged prefix after the click.
    Entry pressedDocument;
    long pressedAt;
    void RememberDocumentPress(Reading bag,Entry hoverItem,Point cursor,long now){
        pressedDocument=null;
        if(bag==null || bag.full || !bag.valid || bag.ambiguous || bag.provisional ||
            hoverItem?.item==null || !hoverItem.bounds.Contains(cursor))return;
        foreach(var e in bag.slots){
            if(e.slot>=100 || e.bounds!=hoverItem.bounds || e.item!=hoverItem.item ||
                e.count!=1 || e.sharedIcon==null || e.item.max!=1 || EpicKeys.Contains(e.item.name))continue;
            pressedDocument=e;
            pressedAt=now;
            break;
        }
    }

    bool SameDocumentAfterPress(Reading old,Reading current,Entry kept,Entry other,Entry dest){
        if(pressedDocument!=other || Environment.TickCount64-pressedAt>600 ||
            old.full || current.full || !current.valid || current.capacity!=old.capacity ||
            kept.item==null || kept.count!=1 || kept.slot>=other.slot ||
            kept.slot!=dest.slot || kept.bounds!=dest.bounds || dest.count!=1 ||
            startingIcons.Contains(kept.sharedIcon))return false;
        int anchors=0;
        foreach(var prior in old.slots){
            if(prior.slot>=100 || prior==other || prior==kept)continue;
            if(prior.slot>other.slot || prior.item==null || prior.count<=0 ||
                !current.slots.Exists(e=>e.slot==prior.slot && e.bounds==prior.bounds &&
                    e.item==prior.item && e.count==prior.count))return false;
            anchors++;
        }
        return anchors>0 && current.slots.Count(e=>e.slot<100)==anchors+1;
    }

    void RememberTitleLoot(Entry entry,bool container){
        if(start==null || reported || entry.slot!=-1 || entry.count!=1 || entry.item.max!=1 ||
            entry.item.CoinValue!=0 || EpicKeys.Contains(entry.item.name) ||
            !sharedArt.TryGetValue(entry.item,out var family))return;
        pendingTitleLoot=new(entry.item,family,entry.bounds,container,Environment.TickCount64);
    }

    static void NameSlot(Entry slot,Product item){
        slot.item=item;
        slot.count=1;
    }

    static bool TooltipTruncatesBag(Bitmap frame,Reading current){
        // The edge of the game tooltip can look like one extra unknown slot.
        var tail=current.slots.Find(e=>e.slot==current.capacity && e.item==null);
        if(tail==null)return false;
        var source=current.slots.Find(e=>e.slot==tail.slot-1 && e.bounds.Y==tail.bounds.Y);
        return source!=null && ItemTooltip(frame,new TagPrice{x=source.bounds.X,y=source.bounds.Y,width=106},null,frame.Width);
    }

    bool ResolveTitleLoot(Bitmap frame,Reading old,Reading current){
        var hint=pendingTitleLoot;
        if(hint!=null && (Environment.TickCount64-hint.Seen>8000 || (hint.Closed && !current.full)))
            hint=pendingTitleLoot=null;

        foreach(var e in current.slots){
            if(e.item!=null || e.bounds.Width!=106 || e.slot>100)continue;
            e.sharedIcon=TitleFamily(frame,e.bounds.X,e.bounds.Y);
        }
        return ResolveSlotNames(old,current,hint,frame);
    }

    // A sorted pickup can insert an envelope before another one. Match the
    // entire bag with one gap. Two possible gaps mean the names are ambiguous.
    static int DocumentGap(Reading longer,Reading shorter,Product[] family,bool equal=false,bool removal=false,Entry transfer=null){
        if(!longer.valid || !shorter.valid || longer.capacity!=shorter.capacity)return -1;
        var a=longer.slots.FindAll(e=>e.slot<100);
        var b=shorter.slots.FindAll(e=>e.slot<100);
        if(a.Count!=b.Count+(equal?0:1) || !b.Exists(e=>e.item!=null && e.sharedIcon==null))return -1;
        int gap=-1;
        for(int i=0;i<=(equal?0:b.Count);i++){
            if(!equal && (a[i].slot!=i+1 || (transfer==null ? a[i].sharedIcon!=family :
                a[i].item!=transfer.item || a[i].count!=transfer.count)))continue;
            int j=0,anchors=0;
            bool shiftedAnchor=false;
            for(;j<b.Count;j++){
                int k=equal || j<i?j:j+1;
                var x=a[k];var y=b[j];
                if(x.slot!=k+1 || y.slot!=j+1)break;
                if(x.sharedIcon==family && y.sharedIcon==family){
                    if(transfer!=null && (x.count!=1 || y.count!=1 ||
                        (x.item!=null && y.item!=null && x.item!=y.item)))break;
                    continue;
                }
                if(x.item==null || x.item!=y.item || x.count<1)break;
                // The pointer can mask the count of the item sliding into the dropped slot.
                if(removal && j==i && y.count<1)continue;
                if(x.count!=y.count)break;
                anchors++;
                if(k!=j)shiftedAnchor=true;
            }
            // Without a shifted anchor, keep the existing last-slot click check.
            if(j!=b.Count || anchors==0 || (removal && !shiftedAnchor))continue;
            if(gap!=-1)return -1;
            gap=i+1;
        }
        return gap;
    }

    // A compacting bag can put the second scroll on top of the first one's
    // old coordinates. Preserve order only for a proven, unrelated box move.
    static bool ConfirmTitleShift(Reading old,Reading current,Product[] family){
        static bool Complete(Reading r)=>r.valid && r.full && r.lockboxVisible && r.slingVisible &&
            !r.ambiguous && !r.provisional && !r.cachedBox && !r.cachedSling;
        // The current gear scan runs later. Only compare already visible storage.
        if(!Complete(old) || !Complete(current) || old.slots.Count!=current.slots.Count ||
            old.slots.Exists(p=>p.slot>100 && !current.slots.Exists(e=>e.slot==p.slot &&
                e.item==p.item && e.count==p.count && p.item!=null && p.count>0)))return false;
        if(old.slots.Exists(e=>e.slot==100))(old,current)=(current,old);
        var box=current.slots.Find(e=>e.slot==100);
        return box?.item!=null && box.count>0 && box.sharedIcon==null && !sharedArt.ContainsKey(box.item) &&
            !old.slots.Exists(e=>e.slot==100) && DocumentGap(old,current,family,transfer:box)>0;
    }

    bool ResolveSlotNames(Reading old,Reading current,TitleLoot hint,Bitmap frame){
        if(start==null || old==null)return false;
        // An accepted hidden-box reading already saw the exact title outside.
        // Losing it from the bag later is not proof of a return to the box.
        if(old.valid && old.cachedBox && old.ambiguous && !old.lockboxVisible &&
           savedBox is {item:{max:1} stored,count:1,sharedIcon:not null} &&
           !old.slots.Exists(e=>e.slot==100) &&
           old.slots.Count(e=>e.slot<100 && e.item==stored && e.count==1 &&
               e.sharedIcon==savedBox.sharedIcon)>boxOutsideCount)
            savedBox=null;
        if(hint is {Container:false} && !current.slots.Exists(e=>e.sharedIcon==hint.Family && e.bounds==hint.Source)){
            // A tooltip can obscure the Tab grid until the next accepted scan is
            // the right-hand bag. Match the same logical slot, never the icon alone.
            var source=old.slots.Find(e=>e.bounds==hint.Source && e.sharedIcon==hint.Family);
            var dest=source==null?null:current.slots.Find(e=>e.slot==source.slot && e.sharedIcon==hint.Family);
            if(old.full!=current.full && old.valid && current.valid && old.capacity==current.capacity &&
               source is {slot:>0 and <100} && dest!=null &&
               (source.item==null || source.item==hint.Item) &&
               ((old.slots.Count(e=>e.sharedIcon==hint.Family)==1 &&
                 current.slots.Count(e=>e.sharedIcon==hint.Family)==1) ||
                DocumentGap(old,current,hint.Family,true)>0))
                hint=hint with {Source=dest.bounds};
            // A held scan must not erase a source hover before DocumentGap
            // can verify that the roll compacted one slot to the left.
            else if(old.full!=current.full || source is not {slot:>1 and <100} ||
                    !current.slots.Exists(e=>e.slot==source.slot-1 && e.sharedIcon==hint.Family) ||
                    old.slots.Count(e=>e.sharedIcon==hint.Family)!=current.slots.Count(e=>e.sharedIcon==hint.Family)+1)
                hint=pendingTitleLoot=null;
        }

        // A last-item pickup can close the loot panel before a second scan.
        // Only the very next accepted Tab scan may use that observation.
        bool used=hint?.Closed==true;
        foreach(var group in current.slots.Where(e=>e.sharedIcon!=null).GroupBy(e=>e.sharedIcon)){
            var prior=old.slots.FindAll(e=>e.sharedIcon==group.Key);
            var slots=group.ToList();
            if(prior.Count>1 && slots.Count==prior.Count &&
               prior.Where((e,i)=>e.slot!=slots[i].slot).Any()){
                // The tooltip must agree with either the previous or projected
                // occupant. A third possibility invalidates the assumed order.
                bool agrees=hint?.Family!=group.Key || hint.Container || prior.Where((p,i)=>
                    p.item==hint.Item && (p.bounds==hint.Source || slots[i].bounds==hint.Source)).Any();
                if(agrees && !startingIcons.Contains(group.Key) && ConfirmTitleShift(old,current,group.Key)){
                    for(int i=0;i<slots.Count;i++)
                        if(slots[i].item==null && prior[i].item!=null)NameSlot(slots[i],prior[i].item);
                }
                // A pending hover still points at the old coordinate.
                if(hint?.Family==group.Key && !hint.Container)used=true;
                continue;
            }
            // A hidden box carries a value, but no visible icon to match. Rejoin
            // only its own verified title when the same single box slot returns.
            if(old.cachedBox && old.valid && !old.provisional && !old.ambiguous &&
               current.valid && current.full && current.lockboxVisible && !current.provisional && !current.ambiguous &&
               prior.Count==0 && slots.Count==1 && slots[0] is {slot:100,item:null,count:1} box &&
               savedBox is {item:{max:1} title,count:1} && savedBox.bounds==box.bounds &&
               savedBox.sharedIcon==group.Key && sharedArt.TryGetValue(title,out var family) && family==group.Key &&
               !startingIcons.Contains(family) && !EpicKeys.Contains(title.name) &&
               old.slots.Exists(e=>e.slot==100 && e.item==title && e.count==1))
                prior.Add(savedBox);
            if(prior.Count>0 && Math.Abs(prior.Count-slots.Count)==1 &&
               !startingIcons.Contains(group.Key) && prior.TrueForAll(e=>e.slot<100) &&
               slots.TrueForAll(e=>e.slot<100)){
                bool pickup=slots.Count>prior.Count;
                int gap=pickup?DocumentGap(current,old,group.Key):DocumentGap(old,current,group.Key,removal:true);
                // An additional identical roll can sort before or after a known
                // one. Without a unique gap, neither coordinate proves identity.
                if(pickup && gap<0){
                    if(hint?.Family==group.Key)used=true;
                    continue;
                }
                if(gap>0){
                    foreach(var dest in slots){
                        if(pickup && dest.slot==gap){
                            if(hint is {Container:true} && hint.Family==group.Key &&
                               (current.full ? hint.Closed && current.lockboxVisible :
                                frame!=null && TitleFamily(frame,hint.Source.X,hint.Source.Y)!=group.Key)){
                                NameSlot(dest,hint.Item);
                                used=true;
                            }
                            continue;
                        }
                        int source=dest.slot<gap?dest.slot:dest.slot+(pickup?-1:1);
                        var known=prior.Find(e=>e.slot==source);
                        // A title can refer to either end of a verified shift.
                        // A shared coordinate cannot identify either roll, but
                        // the unique gap still preserves their verified order.
                        if(!pickup && hint is {Container:false} && hint.Family==group.Key &&
                           (hint.Source==dest.bounds || hint.Source==known?.bounds)){
                            bool unique=dest.slot<gap ? known?.bounds==dest.bounds :
                                old.full==current.full && (hint.Source==dest.bounds
                                    ? !prior.Exists(p=>p.bounds==hint.Source)
                                    : !slots.Exists(s=>s.bounds==hint.Source));
                            if(dest.item!=null || dest.count!=1)continue;
                            if(unique){
                                // A conflicting, unambiguous hover invalidates the old price.
                                if(known is {count:1} && (known.item==null || known.item==hint.Item))
                                    NameSlot(dest,hint.Item);
                                continue;
                            }
                        }
                        if(known?.item!=null && known.count==1)NameSlot(dest,known.item);
                    }
                    if(hint?.Container!=false)continue;
                }
            }
            // A drag may briefly show the source and its copy in the box.
            // A second change or an existing same-art box makes bag order ambiguous.
            if(prior.Count>0 && slots.Count>prior.Count && (slots.Count>prior.Count+1 ||
               (prior.Count>1 && prior.Exists(p=>p.slot==100)) ||
               prior.Exists(p=>!slots.Exists(s=>s.slot==p.slot)))){
                if(hint?.Family==group.Key)used=true;
                continue;
            }
            // The icon alone cannot say which of two envelopes disappeared.
            if(slots.Count==1 && prior.Count==2 && pressedDocument!=null && hint==null){
                var kept=prior[0]==pressedDocument?prior[1]:prior[0];
                if(SameDocumentAfterPress(old,current,kept,kept==prior[0]?prior[1]:prior[0],slots[0]))
                    NameSlot(slots[0],kept.item);
            }
            if(slots.Count>=prior.Count){
                foreach(var previous in prior){
                    if(previous.item==null)continue;
                    var dest=slots.Count==1?slots[0]:slots.Find(e=>e.slot==previous.slot);
                    // Cross-storage moves need the accepted gear and bag evidence in Sections.
                    if(dest!=null && (previous.slot==100)==(dest.slot==100) && dest.item==null)
                        NameSlot(dest,previous.item);
                }
            }
            if(hint==null || hint.Family!=group.Key)continue;
            if(!hint.Container){
                // The hovered roll can have disappeared while its neighbour
                // compacted into exactly the same location.
                if(prior.Count>slots.Count){used=true;continue;}
                var inspected=slots.Find(e=>e.bounds==hint.Source);
                if(inspected!=null && !startingIcons.Contains(group.Key)){
                    NameSlot(inspected,hint.Item);
                    used=true;
                }
                continue;
            }

            if(slots.Count!=prior.Count+1 || (startingIcons.Contains(group.Key) && prior.Count==0))continue;
            if(current.full){
                if(!hint.Closed || prior.Count!=0 || !current.lockboxVisible)continue;
                // The first envelope can sort before existing items too. Keep the
                // exact-position fallback for empty bags and sparse layouts.
                if(DocumentGap(current,old,group.Key)!=slots[0].slot &&
                    (current.slots.Count(e=>e.slot<100)!=old.slots.Count(e=>e.slot<100)+1 ||
                     old.slots.Any(e=>e.slot<100 && (e.item==null || !current.slots.Exists(s=>
                        s.slot==e.slot && s.item==e.item && s.count==e.count)))))continue;
            }else if(TitleFamily(frame,hint.Source.X,hint.Source.Y)==group.Key)continue;
            if(prior.Exists(e=>!slots.Exists(s=>s.slot==e.slot)))continue;
            var added=slots.Find(e=>!prior.Exists(p=>p.slot==e.slot));
            if(added!=null && added.slot<100){
                NameSlot(added,hint.Item);
                used=true;
            }
        }
        return used;
    }
}
