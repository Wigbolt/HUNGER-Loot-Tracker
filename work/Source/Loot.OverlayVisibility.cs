// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
// Copyright (C) 2026 Wigbolt
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using System.Collections.Generic;
partial class Loot {
    // Only a hidden panel-dependent HUD needs corroboration. The raid probe
    // already captured the coins, so this never requests another screen read.
    static bool DeferGridHud(IPanelSamples source,int left,int mode,bool tracking){
        if(source==null || default(PanelState).ShowsHud(mode,tracking) ||
           !new PanelState(false,true).ShowsHud(mode,tracking))return false;
        // A Hub plan has no guaranteed coin crop. Its pixels can belong to a prior raid.
        if(source is WideFrame wide && (wide.Mode & CaptureMode.Raid)==0)return true;
        var (image,x,y)=source.Sample(PanelRecognition.Pouch,left);
        return !PouchAnchor(image,x+12,y+12);
    }

    // The aligned capture can expose coins missed by the unshifted probe.
    // A pouch-only fallback already passed the same-frame check.
    static bool ConfirmGridHud(bool grid,PanelResult ready,Bitmap frame)=>
        !grid || ready?.Reading is {valid:true,capacity:>=2} || PouchAnchor(frame,1314,139);

    void SyncOverlay(bool focused,bool inventory=false,bool container=false)
    {
        if(!focused || !QuestMarkersActive)questLayer?.Clear();
        if(NeedsCharacter)return;
        if(!focused || !overlayEnabled || !hud.locked)ClearTrader();
        if(!focused || !overlayEnabled)CloseBuddyTools();
        if(!focused || !overlayEnabled || !hud.locked || HubOnly || (!inventory && !container))
            HideBagPrices();
        // Explicit launcher previews and unlocked positioning work outside the game.
        bool tracking=focused && overlayEnabled && hud.locked && !HubOnly && (readyForBag || start!=null);
        bool visible=!(focused && hud.locked && stashVisible && !HubOnly) &&
            OverlayPolicy.Visible(new(inventory,container),hud.style.mode,focused,
            overlayEnabled,hud.locked,!focused && gain.IsDemo,tracking);
        if(visible && !hud.Visible && Bench!="F") hud.Show();
        if(!visible && hud.Visible) {
            gain.Stop();
            hover.Clear();
            prices.ClearAll();
            ShowActions(false);
            hud.Hide();
        }
    }
    void Toggle()
    {
        if(raidReport!=null) raidReport.Close();
        overlayEnabled=!overlayEnabled;
        RememberVisibility();
        if(!overlayEnabled) {
            gain.Stop();
            DismissPrices();
        }
        bool focused=HungerFocused(GetForegroundWindow());
        SyncOverlay(focused,inventoryOpen,inContainer);
        ShowActions(inventoryOpen && focused);
        UpdateOverview();
        WriteLog("OVERLAY "+(overlayEnabled?"enabled":"hidden"));
        Invalidate();
    }
}
