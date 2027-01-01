// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;

class FlickerChecks {
    [STAThread] static void Main()=>Loot.CheckFlicker();
}

partial class Loot {
    public static void CheckFlicker(){
        using var frame=new Bitmap(1006,720);
        foreach(var (name,wrong,x,qty) in new[]{("Latch Hook","Tempered Trigger Arm",339,3),("Burgundy Ragout","Seamstress Needle",675,1)}){
            var memory=new ContainerMemory();
            void Draw(bool alternate=false){
                using var g=Graphics.FromImage(frame);
                g.Clear(Color.Black);
                for(int y=563;y<611;y+=9)g.FillRectangle(Brushes.Gray,x+24,y+(alternate?3:0),60,3);
            }
            TagPrice Tag(string id,int count)=>new(){x=x,y=533,width=106,product=new Product{name=id},qty=count,detail=IconDetail(frame,x,533)};
            void Step(long ms,string id,string expected,bool pressed=false,int count=0){
                var raw=new List<TagPrice>();
                for(int pos=339;pos<x;pos+=112){
                    var other=Tag("Neighbour "+pos,1);
                    other.x=pos;
                    raw.Add(other);
                }
                if(id!=null)raw.Add(Tag(id,count==0?qty:count));
                var stable=memory.Confirm(frame,raw,0,ms,pressed);
                var view=memory.ForDisplay(frame,raw,stable,0,ms,pressed);
                int neighbours=ms==970 ? 0 : (x-339)/112;
                if(view.Count!=neighbours+(expected==null?0:1) || expected!=null && view[^1].product.name!=expected)
                    throw new Exception(name+" display at "+ms);
                if(ms==1080 && stable.Count!=neighbours)throw new Exception("Display leaked into recognition");
            }
            void Start(){
                memory.Clear();
                Draw();
                Step(970,name,null);
                Step(1000,name,name);
            }
            Start(); Step(1080,wrong,name); Step(1110,name,name); Step(1140,name,name);
            Start(); Step(1080,wrong,name); Step(1110,null,null);
            Start(); Step(1080,null,null);
            Start(); Step(1080,wrong,null,true);
            Start(); Step(1080,wrong,null,count:qty+1);
            Start(); Draw(true); Step(1080,wrong,null);
            Start(); Step(1080,wrong,name); Step(1110,wrong,wrong);
            Start(); Step(1080,wrong,name); Step(1110,"Other",null);
            Start(); Step(1350,wrong,null);
            Console.WriteLine("PASS "+name+" transient mismatch, pickup, click, count, replacement, expiry");
        }
    }
}
