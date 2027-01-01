// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

partial class Loot {
    public static void CheckContainerKeys(){
        if(products.Count==0)Init();
        using var frame=new Bitmap(1024,768);
        var a=products.First(p=>p.name=="The Pit Key");
        var b=products.First(p=>p.name=="Jacques Folly Key");
        var c=products.First(p=>p.name=="Undercroft Key");
        TagPrice Tag(int slot,Product p)=>new(){x=227+112*slot,y=421,width=106,product=p,qty=1};
        int Move(Product before,Product after,bool repack=false){
            var memory=new ContainerMemory();
            List<TagPrice> old=[Tag(0,a),Tag(1,before),Tag(2,b),Tag(3,c)];
            List<TagPrice> now=[Tag(0,after),Tag(1,repack?c:b),Tag(2,repack?b:c)];
            memory.Confirm(frame,old,0,10);
            return memory.Confirm(frame,now,0,90,false,old).Count;
        }
        int Recover(Product old,Product now){
            var memory=new ContainerMemory();
            var first=Tag(0,old);
            var next=Tag(1,now);
            first.detail=next.detail=Enumerable.Repeat((short)20,280).ToArray();
            memory.ForDisplay(frame,[first],[first],335,100,false);
            return memory.ForDisplay(frame,[next],[],335,500,false).Count;
        }
        var first=AverageKey()??throw new Exception("Missing epic key prices");
        var next=AverageKey();
        int compact=Move(first,next),repack=Move(first,next,true),recover=Recover(first,next);
        Console.WriteLine($"Average key compact={compact}/3 repack={repack}/3 recover={recover}/1");
        if(compact!=3 || repack!=3 || recover!=1)throw new Exception("Average key disappeared");
        if(Move(first,b)==3 || Recover(a,b)!=0 || Recover(first,a)!=0 ||
           Recover(first,new Product{name=KeyLabel,max=1,price=first.price+1})!=0)
            throw new Exception("Different key or valuation reused");
        var memory=new ContainerMemory();
        var source=Tag(1,first);
        var target=Tag(0,next);
        source.detail=target.detail=Enumerable.Repeat((short)20,280).ToArray();
        memory.Confirm(frame,[source],335,100);
        if(memory.Confirm(frame,[target],335,180,false,[source]).Count!=1)
            throw new Exception("Verified key move dropped");

        source.y=target.y=533;
        var removed=Tag(0,a);
        removed.y=533;
        memory.Clear();
        memory.ForDisplay(frame,[removed,source],[removed,source],0,100,false);
        if(memory.ForDisplay(frame,[target],[],0,180,false).SingleOrDefault()!=target)
            throw new Exception("Small tray shift lost key");
        memory.Clear();
        source.x=target.x;
        memory.ForDisplay(frame,[source],[source],0,100,false);
        if(memory.ForDisplay(frame,[target],[],0,180,false).SingleOrDefault()!=target)
            throw new Exception("Tray did not restore freshly read key");

        Console.WriteLine("PASS container key identity");
    }

    public static void CheckUpdateGuards(){
        using var app=new Loot{available="test",zipDigest="sha256:"+new string('a',64)};
        if(!app.CanInstallUpdate(false) || app.CanInstallUpdate(true))throw new Exception("Idle update guard");
        app.start=new();
        if(app.CanInstallUpdate(false))throw new Exception("Raid start did not block install");
        app.reported=true;
        if(!app.CanInstallUpdate(false))throw new Exception("Reported raid still blocking install");
        app.zipDigest=null;
        if(app.CanInstallUpdate(false))throw new Exception("Missing digest accepted");
        using var closed=new System.Windows.Forms.Form();
        closed.Dispose();
        PostUpdateProgress(closed,()=>throw new Exception("Progress delivered after close"));
        Console.WriteLine("PASS update guards");
    }
}
