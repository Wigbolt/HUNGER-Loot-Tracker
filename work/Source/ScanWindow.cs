// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System.Drawing;
using System.Windows.Forms;

partial class Loot {
    // A client can move or shrink during either await without losing focus
    // or causing WM_DISPLAYCHANGE. The caller rejects and invalidates dirty reads.
    void RecheckScanWindow(){
        var desktop=Screen.PrimaryScreen?.Bounds.Size??Size.Empty;
        if(gameWindow!=0 && !LayoutChanged(desktop,gameWindow,monitorDpi) &&
            GameFits(gameWindow,desktop))return;

        displayDirty=true;
        nextDisplayCheck=0;
        initialWaitDisplay=Size.Empty;
        inventoryOpen=false;
        candidate="";
        DismissPrices();
        hover.Clear();
        ClearTrader();
    }
}
