// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Windows.Forms;

partial class Loot {
    public static void CheckDashboardMenu(){
        // Hidden handles only. No dashboard window or menu is shown.
        foreach(string timing in new[]{"normal","before post","after post"}){
            using var owner=new Form();
            using var menu=QuickMenu();
            _=owner.Handle;
            _=menu.Handle;
            int disposed=0;
            menu.Disposed+=delegate { disposed++; };
            if(timing=="before post")owner.Dispose();
            RetireDashboardMenu(owner,menu);
            if(timing!="before post" && menu.IsDisposed)
                throw new Exception("Menu disposed inside Closed");
            if(timing=="after post")owner.Dispose();
            Application.DoEvents();
            if(!menu.IsDisposed || disposed!=1)
                throw new Exception($"Menu cleanup {timing}: disposed {disposed} times");
            Console.WriteLine("PASS dashboard menu cleanup "+timing);
        }
    }
}
