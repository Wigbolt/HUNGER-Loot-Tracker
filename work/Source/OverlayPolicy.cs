// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0

// Detected panels can outlive a hidden price window, including an empty container.
internal readonly record struct PanelState(bool Inventory,bool Container){
    public bool SupportsTrade(bool hub)=>hub || Inventory || Container;
    public bool ShowsPanel(int mode)=>mode==0 || Inventory || (mode!=2 && Container);
    public bool ShowsHud(int mode,bool raid)=>ShowsPanel(mode) || (mode==3 && raid);
}

internal static class OverlayPolicy {
    internal static bool Visible(PanelState panels,int mode,bool focused,bool enabled,
        bool locked,bool demo,bool tracking)=>
        focused ? enabled && panels.ShowsHud(mode,!locked || tracking) : !locked || demo;

    internal static bool Actions(bool open,bool ending,bool enabled,bool visible,bool locked,
        bool full,bool waiting)=>open && !ending && enabled && visible && locked && (full || waiting);
}
