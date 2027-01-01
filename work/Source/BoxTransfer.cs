// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;

partial class Loot {
    // Only accepted full readings reach this point. A drag can show both ends,
    // then neither, before only the destination remains. Never add a synthetic slot.
    const int BoxMoveWindowMs=1200,BoxDragWindowMs=2000;
    Reading boxOrigin;
    long boxOriginAt;
    Entry movingSource;
    int movingTarget;

    // A dragged sprite can cover its own slot for one capture. A confident
    // but unrelated icon bypasses the normal unreadable-slot retry. Keep the
    // last accepted reading for one scan only, never transplant the old name.
    bool checkingReplacement;
    long replacementUntil;
    Entry draggedStack;
    long stackDragUntil;
    bool heldWithdrawalGap,heldWithdrawalCopy;

    // Dragging a named recipe can paint an unrelated sprite over the empty
    // lockbox before the source slot changes. Arm once from the previous hover.
    void BeginBoxDrag(Reading prior,System.Drawing.Rectangle hovered,Product item,long now){
        draggedStack=null;
        if(prior is {valid:true,full:true,lockboxVisible:true,slingVisible:true,gearPartial:false,
                     ambiguous:false,provisional:false} && !hovered.IsEmpty && item is {max:>1} &&
           !prior.slots.Exists(e=>e.item==null || e.count<1 || e.item==item && e.slot>100 ||
               e.slot==100 && e.bounds!=hovered) &&
           !prior.equipped.Exists(e=>e.item==item)){
            heldWithdrawalGap=heldWithdrawalCopy=false;
            draggedStack=prior.slots.Find(e=>e.slot is >0 and <=100 && e.bounds==hovered && e.item==item && e.count>1);
            stackDragUntil=now+BoxMoveWindowMs;
        }
        if(prior is not {valid:true,full:true,lockboxVisible:true,slingVisible:true} ||
           hovered.IsEmpty || item is not {max:1} || !sharedArt.TryGetValue(item,out var family) ||
           startingIcons.Contains(family) || EpicKeys.Contains(item.name) ||
           prior.slots.Exists(e=>e.slot==100) ||
           !prior.slots.Exists(e=>e.slot is >0 and <100 && e.bounds==hovered && e.item==item && e.count==1))return;
        replacementUntil=now+600;
    }

    // A sprite moving across a previously empty lockbox or sling can itself
    // look like a new item. Only defer an isolated addition while all original
    // slots are still occupied by the same items. Never extend the deadline.
    static bool ExtraStorageIcon(Reading before,Reading after,Entry stack=null){
        if(before==null || !before.full || !after.full || before.capacity!=after.capacity ||
            before.slots.Count+1!=after.slots.Count || !before.lockboxVisible || !after.lockboxVisible ||
            !before.slingVisible || !after.slingVisible)return false;
        int extras=0;
        foreach(var current in after.slots){
            var prior=before.slots.Find(e=>e.slot==current.slot);
            if(prior!=null){
                if(prior.item!=current.item || prior.count!=current.count)return false;
            }else if(current.slot<100 || current.sharedIcon!=null || ++extras>1)return false;
            else if(stack==null ? current.count!=1 :
                current.slot!=100 || current.item!=stack.item || current.count!=stack.count)return false;
        }
        return extras==1;
    }
    // A withdrawn stack can briefly appear at both ends (including a merge),
    // then at neither. Hold each state once, only while every other slot agrees.
    bool RetryStackWithdrawal(Reading before,Reading after,Entry box){
        if(!after.full || !after.lockboxVisible || !after.slingVisible || after.capacity!=before.capacity)return false;
        int delta=after.slots.Count-before.slots.Count;
        if(delta is < -1 or > 1)return false;
        bool gap=delta==-1;
        if(gap){
            if(heldWithdrawalGap || after.slots.Exists(e=>e.slot==100))return false;
        }else if(heldWithdrawalCopy)return false;
        bool copy=false;
        foreach(var current in after.slots){
            var prior=before.slots.Find(e=>e.slot==current.slot);
            if(prior!=null && current.item==prior.item && current.count==prior.count)continue;
            if(gap || copy || current.slot<1 || current.slot>after.capacity || current.sharedIcon!=null ||
               current.item!=box.item || current.count!=(prior?.count??0)+box.count ||
               (delta==1 ? prior!=null : prior?.item!=box.item))return false;
            copy=true;
        }
        if(gap)heldWithdrawalGap=true;
        else if(copy)heldWithdrawalCopy=true;
        return gap || copy;
    }
    bool RetryTitleReplacement(Reading before,Reading after){
        // A drag sprite can show the complete stack at both ends for one frame.
        // A repeated copy or removal is real. Unrelated changes still need the title checks.
        if(draggedStack!=null){
            if(before==null || !before.slots.Contains(draggedStack) || Environment.TickCount64>stackDragUntil)
                draggedStack=null;
            else if(after.valid && !after.provisional && !after.ambiguous && !after.gearPartial &&
                    before.coins.AsSpan().SequenceEqual(after.coins)){
                if(draggedStack.slot==100){
                    if(RetryStackWithdrawal(before,after,draggedStack))return true;
                }else if(ExtraStorageIcon(before,after,draggedStack)){
                    draggedStack=null;
                    return true;
                }
            }
        }
        if(replacementUntil!=0 && Environment.TickCount64<replacementUntil &&
            ExtraStorageIcon(before,after))return true;
        if(checkingReplacement){checkingReplacement=false;return false;}
        if(before==null || !before.valid || before.full!=after.full || before.capacity!=after.capacity ||
            before.slots.Count!=after.slots.Count || before.lockboxVisible!=after.lockboxVisible ||
            before.provisional || before.ambiguous || before.gearPartial || after.gearPartial)return false;
        int changed=0;
        for(int i=0;i<before.slots.Count;i++){
            var source=before.slots[i];
            var dest=after.slots[i];
            if(source.slot!=dest.slot)return false;
            if(source.item==dest.item && source.count==dest.count)continue;
            if(++changed>1 || source.item is not {max:1} || source.count!=1 ||
                dest.item==null || dest.count!=1 || !sharedArt.TryGetValue(source.item,out var family) ||
                startingIcons.Contains(family) || dest.sharedIcon!=null ||
                EpicKeys.Contains(source.item.name))return false;
        }
        if(changed==1)replacementUntil=Environment.TickCount64+600;
        return checkingReplacement=changed==1;
    }

    void ForgetBoxMove(){
        draggedStack=null;
        pickupBefore=pickupOverlap=pickupGap=null;
        pickupSource=null;
        ClearTitleMove();
    }
    void ClearTitleMove(){
        checkingReplacement=false;
        replacementUntil=0;
        boxOrigin=null;
        movingSource=null;
    }

    // A wide stowed weapon cannot be a single-slot document. Keep it unpriced
    // and require the very same occupied sling position on both readings.
    static bool UnnamedWeapon(Entry e)=>e.slot is >=101 and <=105 && e.item==null &&
        e.sharedIcon==null && e.count==1 && e.bounds is {Width:218,Height:106};

    static bool SameContents(List<Entry> before,List<Entry> after,Entry source,Entry target){
        // The backpack compacts after a move. Match quantities with multiplicity.
        if(before.Count-(source==null?0:1)!=after.Count-(target==null?0:1))return false;
        var left=new List<Entry>(before);
        if(source!=null)left.Remove(source);
        foreach(var e in after){
            if(e==target)continue;
            if(e.count<1 || (e.item==null && !UnnamedWeapon(e)))return false;
            int i=e.item==null
                ? left.FindIndex(p=>p.slot==e.slot && p.bounds==e.bounds && UnnamedWeapon(p))
                : left.FindIndex(p=>p.item==e.item && p.count==e.count &&
                    (p.slot==e.slot || (p.slot<100 && e.slot<100)));
            if(i<0)return false;
            left.RemoveAt(i);
        }
        return left.Count==0;
    }

    void FollowBoxMove(Reading current,long now){
        if(start==null || !current.valid || !current.full || !current.lockboxVisible || current.gearPartial ||
            current.provisional || current.ambiguous || !current.slingVisible){
            ClearTitleMove();
            return;
        }
        // A tooltip can obscure the grid during a drag. Only an observed overlap
        // may use the longer source window. Repeated overlaps never renew it.
        if(boxOrigin!=null && (now-boxOriginAt>(movingSource==null?BoxDragWindowMs:BoxMoveWindowMs) ||
            boxOrigin.capacity!=current.capacity))
            ClearTitleMove();
        Entry target=null;
        foreach(var e in current.slots){
            if((e.item!=null && e.count>0) || UnnamedWeapon(e))continue;
            if(target!=null || e.item!=null || e.count>1 || e.slot>100){
                ClearTitleMove();
                return;
            }
            target=e;
        }
        if(boxOrigin!=null && (target!=null || movingSource!=null)){
            var prior=boxOrigin;
            if(prior.equipped.Count!=current.equipped.Count ||
               prior.equipped.Exists(p=>!current.equipped.Exists(e=>e.slot==p.slot && e.item==p.item && e.count==p.count))){
                ClearTitleMove();
                return;
            }
            if(target!=null && (target.sharedIcon==null || target.count!=1)){
                // While dragging, the cursor can hide the new box icon or its count.
                // Keep the original deadline, never name the extra slot from this frame.
                if(target.slot==100 && target.bounds is {Width:106,Height:106} &&
                   (target.sharedIcon==null || prior.slots.Exists(e=>e.sharedIcon==target.sharedIcon)) &&
                   !prior.slots.Exists(e=>e.slot==100) && SameContents(prior.slots,current.slots,null,target))return;
                ClearTitleMove();
                return;
            }
            var source=movingSource;
            if(target!=null && source==null){
                foreach(var e in prior.slots){
                    if(e.sharedIcon!=target.sharedIcon &&
                       !(e.item!=null && sharedArt.TryGetValue(e.item,out var known) && known==target.sharedIcon))continue;
                    if(source!=null){ClearTitleMove();return;}
                    source=e;
                }
            }
            if(source!=null && source.count==1 && source.item is {max:1} &&
               sharedArt.TryGetValue(source.item,out var family) && (source.sharedIcon==null || family==source.sharedIcon) &&
               !startingIcons.Contains(family) && !EpicKeys.Contains(source.item.name) &&
               !prior.equipped.Exists(e=>e.item==source.item) &&
               (target==null || (target.sharedIcon==family && (source.slot==100)!=(target.slot==100) &&
                (movingSource==null || target.slot==movingTarget)))){
                if(target!=null && SameContents(prior.slots,current.slots,null,target)){
                    // The named source is still present. The additional icon stays unknown.
                    if(movingSource==null)boxOriginAt=now;
                    movingSource=source;
                    movingTarget=target.slot;
                    return;
                }
                if(now-boxOriginAt<=BoxMoveWindowMs && SameContents(prior.slots,current.slots,source,target)){
                    if(target==null)return; // Only an observed overlap may bridge an empty reading.
                    NameSlot(target,source.item);
                    WriteLog($"LOCKBOX verified title transfer {source.slot}->{target.slot}: {source.item.name}");
                }
            }
        }
        ClearTitleMove();
        if(target!=null && target.item==null)return;
        boxOrigin=current;
        boxOriginAt=now;
    }
}
