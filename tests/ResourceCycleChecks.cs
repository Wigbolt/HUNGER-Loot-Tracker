// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

partial class Loot {
    [DllImport("user32.dll")] static extern uint GetGuiResources(nint handle,uint flag);
    [DllImport("ntdll.dll")] static extern int NtQueryInformationProcess(nint process,int info,nint data,int bytes,out int used);
    [DllImport("ntdll.dll")] static extern int NtQueryObject(nint handle,int info,nint data,int bytes,out int used);
    // Inspect only this harness's own process. Resolve one handle per type.
    static unsafe string Types(nint process){
        int capacity=1024*1024;
        var memory=Marshal.AllocHGlobal(capacity);
        try{
            if(NtQueryInformationProcess(process,51,memory,capacity,out _)!=0)return "unavailable";
            var groups=new System.Collections.Generic.Dictionary<int,(string name,int count)>();
            var buffer=stackalloc byte[2048];
            for(int i=0;i<*(long*)memory;i++){
                var entry=(byte*)memory+16+40*i;
                int type=*(int*)(entry+28);
                if(!groups.TryGetValue(type,out var row)){
                    if(NtQueryObject(*(nint*)entry,2,(nint)buffer,2048,out _)!=0)continue;
                    row=(Marshal.PtrToStringUni(*(nint*)(buffer+8),*(ushort*)buffer/2),0);
                }
                groups[type]=(row.name,row.count+1);
            }
            return string.Join(" ",System.Linq.Enumerable.Select(groups.Values,x=>x.name+"="+x.count));
        }finally{Marshal.FreeHGlobal(memory);}
    }
    public static int ResourceCycles(int batches=6){
        FixtureInput.GuardBenchmark();
        Init();
        using var proc=Process.GetCurrentProcess();
        using var canvas=new Bitmap(1006,1150);
        using var graphics=Graphics.FromImage(canvas);
        var mode=Environment.GetEnvironmentVariable("HB_LAYER_TEST");
        using var shared=mode=="reuse" || mode=="resize"?new PriceLayer():null;
        Console.WriteLine("cycles,handles,user,gdi,private,managed,allocated");
        for(int batch=0;batch<batches;batch++){
            for(int i=0;i<20;i++){
                using var owned=shared==null?new PriceLayer():null;
                var layer=shared??owned;
                if(mode=="resize")scale=i%2==0?1f:.75f;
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
                if(shared==null)layer.Close();else layer.ClearAll();
            }
            Application.DoEvents();
            GC.Collect();GC.WaitForPendingFinalizers();GC.Collect();
            proc.Refresh();
            uint user=GetGuiResources(proc.Handle,1),gdi=GetGuiResources(proc.Handle,0);
            if(user==0 || gdi==0)throw new Exception("No GUI counters");
            if(batch==0 || batch==batches-1)Console.Error.WriteLine(Types(proc.Handle));
            Console.WriteLine($"{20*(batch+1)},{proc.HandleCount},{user},{gdi},{proc.PrivateMemorySize64},{GC.GetTotalMemory(false)},{GC.GetTotalAllocatedBytes()}");
        }
        return 0;
    }
}
