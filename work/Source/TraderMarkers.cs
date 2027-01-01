// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Windows.Forms;

partial class Loot {
    // Like PriceLayer: keep the colour key and click-through flags in place.
    // Invalidate alone can leave a newly allocated layered surface visible before WM_PAINT.
    static void PresentTraderLayer(Glass layer,Rectangle bounds){
        if(layer.Visible && layer.Size==bounds.Size){
            if(layer.Location!=bounds.Location)layer.Location=bounds.Location;
            layer.Invalidate();
            return;
        }
        double alpha=layer.Opacity;
        layer.Opacity=0;
        try{
            layer.Bounds=bounds;
            if(!layer.Visible)layer.Show();
            layer.Refresh(); // Return from the buffered paint before revealing any pixels.
        }catch{
            layer.Hide();
            throw;
        }finally{
            layer.Opacity=alpha;
        }
    }

    sealed class TraderFilters(TraderPanel panel):Glass {
        protected override CreateParams CreateParams{
            get{var p=base.CreateParams;p.ExStyle&=~0x20;return p;}
        }
        protected override void WndProc(ref Message m){
            if(m.Msg==0x21){m.Result=(IntPtr)3;return;}
            base.WndProc(ref m);
        }
        public void UpdateLayer(int origin,float zoom,bool ready,int? scrollY){
            if(!ready||scrollY==null||661-scrollY<174){if(Visible)Hide();return;}
            PresentTraderLayer(this,new Rectangle(origin+(int)(1790*zoom),(int)((661-scrollY.Value)*zoom),
                (int)Math.Round(600*zoom),(int)Math.Round(56*zoom)));
        }
        protected override void OnMouseDown(MouseEventArgs e){
            if(e.Button==MouseButtons.Left){panel.FilterClick(e.X*600/Width);panel.RefreshMarkers();}
        }
        protected override void OnPaint(PaintEventArgs e){
            e.Graphics.ScaleTransform(Width/600f,Height/56f);
            panel.DrawFilterBar(e.Graphics);
        }
    }

    // Click-through, recordable. Keep symbols inside the unused icon corners.
    sealed class TraderMarkers:Glass {
        readonly TraderPanel owner;
        bool disabled;
        int logicalHeight;
        public TraderMarkers(TraderPanel panel){owner=panel;AutoScaleMode=AutoScaleMode.None;}
        public void UpdateLayer(int origin,float zoom,bool ready,int inventoryOffset,int height){
            if(!ready||disabled){if(Visible)Hide();return;}
            try{
                logicalHeight=height;
                PresentTraderLayer(this,new Rectangle(origin,0,inventoryOffset+(int)Math.Round(2560*zoom),(int)Math.Round(height*zoom)));
            }catch(Exception e){
                disabled=true;Hide();
                System.Diagnostics.Trace.WriteLine("Trader markers unavailable: "+e.Message);
            }
        }
        protected override void OnPaint(PaintEventArgs e){
            e.Graphics.ScaleTransform(Height/(float)logicalHeight,Height/(float)logicalHeight);
            owner.DrawMarkers(e.Graphics);
        }
    }
}
