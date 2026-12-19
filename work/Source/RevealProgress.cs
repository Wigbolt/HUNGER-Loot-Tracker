// SPDX-License-Identifier: GPL-3.0-only
using System.Collections.Generic;

partial class Loot {
    // Presentation only. Never retain a price, infer a pickup or modify scan evidence.
    readonly record struct RevealSummary(int Count,int Total,bool Partial,int Half);
    struct RevealProgress {
        TagPrice anchor;
        int expected,half,depth,confirmed;
        long last,uncertainSince;
        bool pending;

        public RevealSummary Read(List<TagPrice> labels,int raw,int hidden,bool partial,
            int width,int rows,int scroll,bool pressed,long now){
            int total=raw+hidden;
            var current=new RevealSummary(raw,total,partial,width);
            if(scroll!=0 || pressed || labels.Count==0){
                this=default;
                return current;
            }
            var first=labels[0];
            if(anchor!=null && (now<last || now-last>500 || labels.Count<confirmed ||
                first.x!=anchor.x || first.y!=anchor.y || first.width!=anchor.width ||
                first.panelOffset!=anchor.panelOffset || first.product.name!=anchor.product.name ||
                first.qty!=anchor.qty || rows!=depth))
                this=default;

            // During the eye animation a hidden slot can briefly disappear or look
            // revealed one scan before its price is confirmed. Advance both together.
            if(hidden==0 && expected==0)return current;
            if(total>expected)expected=total;
            if(labels.Count>=expected && !partial){
                this=default;
                return current;
            }
            if(partial || total<expected){
                if(!pending || labels.Count>confirmed)uncertainSince=now;
                pending=true;
                if(now-uncertainSince>=450){
                    this=default;
                    return current;
                }
            }else pending=false;

            anchor=first;
            last=now;
            depth=rows;
            confirmed=labels.Count;
            half=System.Math.Max(half,width);
            return new RevealSummary(confirmed,expected,partial && confirmed>=expected,half);
        }
    }
}
