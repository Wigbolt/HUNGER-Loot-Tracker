// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

partial class Loot {
    // An ingredient and a plan to craft that ingredient can coexist in the RC109 file.
    const string Pin="material:";
    static string Plain(string key)=>key.StartsWith(Pin,StringComparison.Ordinal)?key.Substring(Pin.Length):key;

    sealed partial class RecipeBook {
        string info,menuKey,hotLink;
        Rectangle popup;
        int usesPage;
        const int PerPage=6;
        Rectangle TitleBox=>new(846,100+GuideShift,547,GuideShift>0?52:75);
        static readonly Rectangle PrevBox=new(1270,254,51,40),NextBox=new(1332,254,51,40);
        bool IsMaterial(string key)=>scope==Materials || key.StartsWith(Pin,StringComparison.Ordinal);
        string Detail=>info??(names.Length>0 && IsMaterial(names[selected])?Plain(names[selected]):null);
        string[] Uses(string part)=>all.Where(n=>Catalog.Recipes[n].Parts.ContainsKey(part)).ToArray();
        void Remember()=>trail.Push((scope,search.Text,names[selected],first,info,usesPage,assistant.Filter));
        void Inspect(string part){
            if(all.Contains(part)){OpenPart(part);return;}
            Remember();
            info=part;
            usesPage=0;
            Invalidate();
        }
        string UsageAt(Point p,string part){
            if(p.Y<304 || p.Y>=304+PerPage*53)return null;
            return Uses(part).ElementAtOrDefault(usesPage*PerPage+(p.Y-304)/53);
        }
        string TargetKey(Point p){
            if(p.X>=346 && p.X<778 && p.Y>=TopRow && p.Y<TopRow+PageSize*Row){
                int i=first+(p.Y-TopRow)/Row;
                if(i>=names.Length)return null;
                return scope==Materials?Pin+names[i]:names[i];
            }
            if(material!=null && ItemBox.Contains(p))return Pin+material;
            if(names.Length==0 || Assist && !assistant.Scanned)return null;
            if(TitleBox.Contains(p) || !Overview && TrackBox.Contains(p))
                return Detail!=null?Pin+Detail:names[selected];
            var link=LinkAt(p);
            return link==null?null:Detail==null?Pin+link:link;
        }
        void DismissMenu(){menuKey=null;Invalidate();}
        void ShowMenu(Point p){
            menuKey=TargetKey(p);
            int y=p.Y+6;
            if(menuKey!=null && Detail==null && p.X>=846 && p.Y>=PartY && p.Y<PartY+5*PartH)
                y=PartY+((p.Y-PartY)/PartH+1)*PartH+2;
            popup=new Rectangle(Math.Clamp(p.X,10,1090),Math.Clamp(y,155,694),329,93);
            Invalidate();
        }
        void ToggleWish(string key,bool button){
            var old=wishes.GetValueOrDefault(key);
            bool pin=key.StartsWith(Pin,StringComparison.Ordinal);
            var plan=pin?new Plan():Current(key);
            var next=old==null || (button && !pin && old!=plan)?plan:null;
            savingFailed=!ChangeWish(savePath,key,next);
            if(!savingFailed && (scope==Saved || scope==Materials)){
                string prior=names.ElementAtOrDefault(selected);
                int index=selected;
                Filter();
                int keep=Array.IndexOf(names,prior);
                SelectRow(keep<0?index:keep);
            }
            Invalidate();
        }
        void PaintMenu(Graphics g){
            if(menuKey==null)return;
            DashBox(g,popup,AtlasRail,AtlasRule);
            using var font=new Font("Segoe UI",17,GraphicsUnit.Pixel);
            using var gold=new SolidBrush(AtlasGold);
            using var fmt=new StringFormat{LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap,
                Trimming=StringTrimming.EllipsisCharacter};
            int x=popup.X+15,y=popup.Y;
            string kind=Plain(menuKey)==menuKey?"Recipe":"Material";
            FaceText(g,kind+" · "+Plain(menuKey),font,Brushes.WhiteSmoke,new Rectangle(x,y,299,42),fmt);
            g.DrawLine(Pens.DimGray,x,y+43,x+299,y+43);
            WishStar(g,x+10,y+67,9);
            FaceText(g,wishes.ContainsKey(menuKey)?"Remove from wishlist":"Add to wishlist",font,gold,
                new Rectangle(x+32,y+44,265,46),fmt);
        }
    }
}
