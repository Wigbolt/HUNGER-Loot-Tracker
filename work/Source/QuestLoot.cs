// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

partial class Loot
{
    readonly List<QuestSlot> questLoot=new(48);
    bool keepQuestLoot;
    bool ScanQuestLoot=>overlayEnabled && hud.Visible && hud.locked && QuestMarkersActive;

    static Rectangle QuestLootBounds(Rectangle cell)
    {
        int left=PanelOrigin(cell.Left)+gridOffset.X;
        int Px(int v)=>(int)Math.Round(v*scale);
        return Rectangle.FromLTRB(left+Px(cell.Left),gridOffset.Y+Px(cell.Top),
            left+Px(cell.Right),gridOffset.Y+Px(cell.Bottom));
    }

    void AddQuestLoot(Rectangle cell,Product item)
    {
        if(item==null || item.name==KeyLabel || sharedArt.ContainsKey(item) ||
            cell.Width is not (106 or 218) || cell.Height!=106)return;
        questLoot.Add(new(QuestLootBounds(cell),item.name));
    }

    void QuestContainerSlots(List<TagPrice> tags)
    {
        foreach(var tag in tags)
            if(!tag.behindTooltip && tag.qty>0 && (!tag.held ||
                (new Rectangle(tag.x,tag.y,tag.width,106).Contains(GridCursor) && HoverDetail(liveFrame,tag,GridCursor))))
                AddQuestLoot(new(tag.x,tag.y,tag.width,106),tag.product);
    }

    // A native tooltip can truncate the row or hide the quantity. Only keep
    // icons that match a previously accepted cell AND the current raw pixels.
    static bool RepeatQuestCell(Reading prior,Reading bag,Entry current){
        if(prior is not {valid:true} || prior.full!=bag.full || current.item==null ||
            current.sharedIcon!=null || current.slot is <1 or >=100)return false;
        foreach(var old in prior.slots)
            if(old.slot==current.slot && old.bounds==current.bounds && old.item==current.item &&
                old.sharedIcon==null)return true;
        return false;
    }

    // The pointer and the inline price can hide different parts of the same
    // icon. Verify the remaining artwork without writing to either reading.
    static Product HoveredBagIcon(Bitmap frame,Reading prior,Reading bag,Entry cell,Point cursor){
        if(cell.item!=null || cell.sharedIcon!=null || cell.slot is <1 or >=100 ||
            prior is not {valid:true} || !bag.valid || prior.full!=bag.full ||
            !cell.bounds.Contains(cursor) || cell.bounds.Size!=new Size(106,106))return null;
        foreach(var old in prior.slots){
            if(old.slot!=cell.slot || old.bounds!=cell.bounds || old.item==null || old.count<1 ||
                old.sharedIcon!=null || old.item.skin || old.item.name==KeyLabel)continue;
            int x=cell.bounds.X,y=cell.bounds.Y;
            if(!HighlightRim(frame,x,y) || EmptyCorners(frame,x,y,106))return null;
            var hit=HighlightedSlot(frame,bag.full,cursor,old);
            if(hit?.item==old.item && hit.bounds==cell.bounds &&
                MatchesExposed(IconFeatures(frame,x,y,false),new(cursor.X-x-6,cursor.Y-y-6,40,52),old.item))
                return old.item;
        }
        return null;
    }

    static bool ObscuredBagIcon(Bitmap frame,Reading prior,Reading bag,Point cursor){
        if(prior is not {valid:true} || prior.full!=bag.full || prior.capacity!=bag.capacity ||
            !prior.coins.AsSpan().SequenceEqual(bag.coins))return false;
        // Sections appends cached gear after Live validates the visible grid.
        int visible=prior.slots.Count;
        while(visible>0){
            int slot=prior.slots[visible-1].slot;
            if((slot==100 && prior.cachedBox && !bag.lockboxVisible) ||
               (slot>100 && prior.cachedSling && !bag.slingVisible))visible--;
            else break;
        }
        if(visible!=bag.slots.Count)return false;
        Entry hidden=null;
        for(int i=0;i<bag.slots.Count;i++){
            var cell=bag.slots[i];
            var old=prior.slots[i];
            if(cell.slot!=old.slot || cell.bounds!=old.bounds)return false;
            if(cell.item==old.item && cell.count==old.count)continue;
            if(hidden!=null || cell.item!=null || !cell.bounds.Contains(cursor) ||
                (cell.count>0 && cell.count!=old.count))return false;
            hidden=cell;
        }
        return hidden!=null && HoveredBagIcon(frame,prior,bag,hidden,cursor)!=null;
    }

    int QuestBagSlots(Bitmap frame,Reading bag,Reading prior,Point cursor){
        if(bag is not {valid:true})return questLoot.Count;
        foreach(var e in bag.slots)
            if(RepeatQuestCell(prior,bag,e))AddQuestLoot(e.bounds,e.item);
            else if(HoveredBagIcon(frame,prior,bag,e,cursor) is Product icon)AddQuestLoot(e.bounds,icon);
        int confirmed=questLoot.Count;
        foreach(var e in bag.slots)
            if(e.count>0 && e.sharedIcon==null && !RepeatQuestCell(prior,bag,e))
                AddQuestLoot(e.bounds,e.item);
        return confirmed;
    }

    void PublishQuestLoot()
    {
        if(ScanQuestLoot && !stashVisible && !traderVisited && Control.MouseButtons==MouseButtons.None &&
            GetForegroundWindow()==gameWindow){
            // No new desktop image. Keep the last confirmed geometry on a stationary panel.
            if(keepQuestLoot)return;
            if(questLoot.Count>0){
                SetQuestSlots(false,questLoot);
                return;
            }
        }
        SetQuestSlots(false,Array.Empty<QuestSlot>());
    }
}
