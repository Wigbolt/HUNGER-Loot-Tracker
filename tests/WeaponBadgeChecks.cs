// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;

class WeaponBadgeChecks {
    [STAThread] static void Main()=>Loot.CheckWeaponBadge();
}

partial class Loot {
    public static void CheckWeaponBadge(){
        using var badge=new Bitmap(1210,250);
        using(var g=Graphics.FromImage(badge))g.Clear(Color.White);
        void Glyph(int x,params int[] columns){
            for(int i=0;i<columns.Length;i++)
            for(int j=0;j<16;j++)
                badge.SetPixel(x+i,216+j,(columns[i]&(1<<j))!=0?Color.Black:Color.White);
        }
        // Independent badge crop, reduced to black and white columns.
        Glyph(1071,32792,57374,63491,56835,51075,49662,49212);
        Glyph(1080,7704,32638,57831,49347,49347,32638,15900);
        Glyph(1107,12288,28686,49159,49283,49603,32638,15932);
        Glyph(1116,8184,32766,57351,49155,57351,32766,8184);
        if(StorageBadge.Read(badge)!=default)throw new Exception("Missing slash");
        Glyph(1093,32768,57344,15360,1792,448,56,14,3);
        if(StorageBadge.Read(badge)!=(28,30))throw new Exception("Weapon count");
        Glyph(1080,7704^3);
        if(StorageBadge.Read(badge)!=(28,30))throw new Exception("Two noisy pixels");
        Glyph(1080,65535);
        if(StorageBadge.Read(badge)!=default)throw new Exception("Covered digit");
        Glyph(1080,8184,32766,57351,49155,57351,32766,8184);
        if(StorageBadge.Read(badge)!=(20,30))throw new Exception("Zero mistaken for eight");
        Console.WriteLine("PASS Weapon Storage badge, noise, occlusion, slash and zero");
    }
}
