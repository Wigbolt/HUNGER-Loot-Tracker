// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System.Collections.Generic;

partial class Loot {
    // Presentation only. Never retain a price, infer a pickup or modify scan evidence.
    readonly record struct RevealSummary(int Count,int Total,bool Partial,int Half);
    struct RevealProgress {
        TagPrice anchor;
        int expected,half,depth,confirmed;
        long last,uncertainSince;
        bool pending,waitingForCount;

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
            // An unpriced last icon can appear, disappear and return with a count.
            // Keep the previous reveal step until confirmation, with a fixed deadline.
            bool lastPending=partial && confirmed>0 && confirmed<expected && labels.Count>=expected;
            int next=lastPending?confirmed:labels.Count;
            // While another eye is visible the grid is still being revealed.
            // A temporarily missing slot or an unknown icon is not progress.
            // Reserve the bounded fallback for a settled grid with no eyes.
            if(hidden>0){
                pending=waitingForCount=false;
            }else if(partial || total<expected){
                if(!pending || next>confirmed){
                    uncertainSince=now;
                    waitingForCount=false;
                }
                pending=true;
                if(lastPending && labels.Exists(t=>t.qty<0))waitingForCount=true;
                if(now-uncertainSince>=(waitingForCount?700:450)){
                    this=default;
                    return current;
                }
            }else pending=false;

            anchor=first;
            last=now;
            depth=rows;
            confirmed=next;
            half=System.Math.Max(half,width);
            return new RevealSummary(confirmed,expected,partial && confirmed>=expected,half);
        }
    }
}
