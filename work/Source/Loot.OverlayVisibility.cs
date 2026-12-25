// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
// Copyright (C) 2026 Wigbolt
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using System.Collections.Generic;
partial class Loot {
    void SyncOverlay(bool focused,bool inventory=false,bool container=false)
    {
        if(!focused || !overlayEnabled || !hud.locked)ClearTrader();
        if(!focused || !overlayEnabled)CloseBuddyTools();
        if(!focused || !overlayEnabled || !hud.locked || HubOnly || (!inventory && !container))
            HideBagPrices();
        // Explicit launcher previews and unlocked positioning work outside the game.
        bool tracking=focused && overlayEnabled && hud.locked && !HubOnly && (readyForBag || start!=null);
        bool visible=OverlayPolicy.Visible(new(inventory,container),hud.style.mode,focused,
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
