// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

partial class Loot {
    [DllImport("user32.dll")] static extern uint GetGuiResources(nint handle,uint flag);
    public static int ResourceCycles(int batches=6){
        FixtureInput.GuardBenchmark();
        Init();
        using var proc=Process.GetCurrentProcess();
        using var canvas=new Bitmap(1006,1150);
        using var graphics=Graphics.FromImage(canvas);
        Console.WriteLine("cycles,handles,user,gdi,private,managed");
        for(int batch=0;batch<batches;batch++){
            for(int i=0;i<20;i++){
                using var layer=new PriceLayer();
                layer.SetCanvas(new Rectangle(SystemInformation.VirtualScreen.Left-2000,0,1006,950));
                foreach(string name in new[]{"Polished Firing Pin","Sharp Screws","Silver Key","Sharp Screws"})
                    layer.shown.Add(new TagPrice{x=395+112*layer.shown.Count,y=533,width=106,qty=1,
                        product=products.Find(p=>p.name==name)});
                layer.Show();
                foreach(int x in new[]{430,430,535,645,430,0}){
                    layer.Height=x==645?900:1100;
                    layer.SelectCraft(new Point(x,550),true);
                    layer.PaintPrices(graphics);
                    layer.Invalidate();
                    layer.Update();
                }
                layer.Hide();
                layer.Close();
            }
            Application.DoEvents();
            GC.Collect();GC.WaitForPendingFinalizers();GC.Collect();
            proc.Refresh();
            uint user=GetGuiResources(proc.Handle,1),gdi=GetGuiResources(proc.Handle,0);
            if(user==0 || gdi==0)throw new Exception("No GUI counters");
            Console.WriteLine($"{20*(batch+1)},{proc.HandleCount},{user},{gdi},{proc.PrivateMemorySize64},{GC.GetTotalMemory(false)}");
        }
        return 0;
    }
}
