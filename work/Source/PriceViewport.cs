// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;

partial class Loot {
    partial class PriceLayer {
        Rectangle canvas;
        int inset;
        public void SetCanvas(Rectangle area){
            canvas=area;
            inset=0;
            if(Bounds!=area)ApplyBounds(area);
        }
        // Keep the entire original horizontal extent. Only trim empty bands.
        // A single row needs the connector and the entire slide, not a desktop-sized bitmap.
        Rectangle HoverBand(){
            int edge=639+labels[0].panelOffset;
            foreach(var tag in labels)if(tag.y+106!=edge)return canvas;
            int top=Math.Max(0,(int)Math.Floor(edge*scale)+gridOffset.Y-8);
            int bottom=Math.Min(canvas.Height,(int)Math.Ceiling(edge*scale)+gridOffset.Y+SlideHeight+8);
            // Reserve room when the strip moves, before any recipe can be clicked.
            // A long tooltip can put some details above and others below the strip.
            if(craftItem!=null && CraftRows(craftItem) is {} rows){
                var strip=new Rectangle(0,edge+12+dropTo+43+53,1,116);
                foreach(string row in rows){
                    var detail=DetailArea(strip,DetailHeight(Catalog.Recipes[Output(row)]),false);
                    top=Math.Min(top,Math.Max(0,(int)Math.Floor(detail.Top*scale)+gridOffset.Y-8));
                    bottom=Math.Max(bottom,Math.Min(canvas.Height,(int)Math.Ceiling(detail.Bottom*scale)+gridOffset.Y+8));
                }
            }
            return bottom>top?new Rectangle(canvas.X,canvas.Y+top,canvas.Width,bottom-top):canvas;
        }
        bool FitLayer(int extent,bool expand=false){
            using var position=new PriceStep(Part.Position);
            if(canvas.IsEmpty)canvas=Bounds;
            var area=Viewport(extent,expand);
            bool band=area==canvas && extent==0 && depth==0 && viewportRow==0 &&
                hubSource.IsEmpty && labels is { Count:>0 } && (focus!=null || motion.Enabled) &&
                (selection<0 || !expand && DetailFits(CraftRows(craftItem)));
            if(band)area=HoverBand();
            if(Bounds==area || Visible && Bounds.Contains(area))return false;
            if(Visible && !band)area=canvas;
            inset=area.Top-canvas.Top;
            ApplyBounds(area);
            return true;
        }
        // Layered windows can expose black backing pixels between resize and WM_PAINT.
        void ApplyBounds(Rectangle area){
            if(!Visible){Bounds=area;return;}
            double previous=Opacity;
            Opacity=0;
            try{
                Bounds=area;
                RequestPaint(false);
                RefreshPrices();
            }catch{
                Hide();
                throw;
            }
            Opacity=previous;
        }
        Rectangle Viewport(int extent,bool expand=false){
            Rectangle area=canvas;
            if(!expand && focus==null && craftItem==null && !motion.Enabled && Drop==0 &&
                viewportRow==0 && labels is { Count:>0 }){
                int offset=labels[0].panelOffset;
                int top=offset+(extent>0?533-extent+76:651);
                int bottom=offset+(extent>0?724+extent:740);
                int a=Math.Max(0,(int)Math.Floor(top*scale)+gridOffset.Y-8);
                int b=Math.Min(canvas.Height,(int)Math.Ceiling(bottom*scale)+gridOffset.Y+8);
                if(b>a)area=new Rectangle(canvas.X,canvas.Y+a,canvas.Width,b-a);
            }
            return area;
        }
        public bool ExpandLayer()=>FitLayer(0,true);
        public void PrepareWindow(){
            if(Visible || IsHandleCreated)return;
            Opacity=0;
            _=Handle;
            PrepareSlide();
            // Prime the UI-thread coin sprites and text path without making an HWND visible.
            using var scratch=new Bitmap(320,96);
            using var g=Graphics.FromImage(scratch);
            ItemBar(g,new Rectangle(0,0,116,BarHeight),10101,false,false,ItemSize(scale));
            Money(g,new Rectangle(0,40,300,46),10101,true,"","");
        }
    }
}
