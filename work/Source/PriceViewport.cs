// SPDX-License-Identifier: GPL-3.0-only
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
        // Always expand before animations, recipe targets or uncertain layouts.
        bool FitLayer(int extent,bool expand=false){
            using var position=new PriceStep(Part.Position);
            if(canvas.IsEmpty)canvas=Bounds;
            var area=Viewport(extent,expand);
            if(Bounds==area || Visible && Bounds.Contains(area))return false;
            if(Visible)area=canvas;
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
