// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

partial class Loot {
    Form InventoryIntro(string path){
        var area=Screen.FromControl(this).WorkingArea;
        var form=ReportWindow(Brand+"  /  What's new",Math.Min(620,area.Width-32),Math.Min(452,area.Height-54));
        form.AutoScroll=true;
        form.AutoScrollMinSize=new Size(620,452);
        var draft=setup.Copy();
        int size=Math.Clamp(draft.InventoryPriceSize,0,2);
        int style=Math.Clamp(draft.InventoryPriceStyle,0,InventoryLayer.Styles.Length-1);
        var toggle=new PanelCheck{Text="Show prices on items",Checked=draft.InventoryPrices,Bounds=new(412,35,185,36)};
        form.Controls.Add(toggle);
        var names=new[]{"Burgundy Ragout","Bloat Spine","Lodestone Slag","Brass Plate","Chipped Flint"};
        var items=names.Select(name=>products.FirstOrDefault(p=>p.name==name)).ToArray();
        var tiles=new Bitmap(554,106);
        using(var g=Graphics.FromImage(tiles))
            for(int i=0;i<names.Length;i++)PriceLayer.Tile(g,new Rectangle(i*112,0,106,106),names[i]);
        form.Disposed+=delegate{tiles.Dispose();};
        var back=ReportButton(form,"‹",32,297,44);
        var next=ReportButton(form,"›",236,297,44);
        back.AccessibleName="Previous style";
        next.AccessibleName="Next style";
        void Change(int step){
            style=(style+step+InventoryLayer.Styles.Length)%InventoryLayer.Styles.Length;
            form.Invalidate();
        }
        back.Click+=delegate{Change(-1);};
        next.Click+=delegate{Change(1);};
        string[] sizes={"Small","Medium","Large"};
        for(int i=0;i<sizes.Length;i++){
            int index=i;
            var choice=new PriceChoice{Text=sizes[i],Bounds=new(312+i*94,297,88,38),Checked=size==i};
            choice.CheckedChanged+=delegate{if(choice.Checked){size=index;form.Invalidate();}};
            form.Controls.Add(choice);
        }
        void UpdatePreview(){
            back.Enabled=next.Enabled=toggle.Checked;
            foreach(var button in form.Controls.OfType<PriceChoice>())button.Enabled=toggle.Checked;
            form.Invalidate();
        }
        toggle.CheckedChanged+=delegate{UpdatePreview();};
        UpdatePreview();
        var keep=ReportButton(form,"Keep current",292,385,140);
        var save=ReportButton(form,"Save settings",444,385,144,true);
        form.AcceptButton=save;
        form.CancelButton=keep;
        keep.DialogResult=DialogResult.Cancel;
        save.DialogResult=DialogResult.OK;
        form.FormClosing+=(_,e)=>{
            var options=setup.Copy();
            if(form.DialogResult==DialogResult.OK){
                options.InventoryPrices=toggle.Checked;
                options.InventoryPriceSize=size;
                options.InventoryPriceStyle=style;
            }
            options.InventoryPricesIntroduced=true;
            try{
                SetupStore.Save(path,options);
                setup=options;
            }catch(Exception ex)when(ex is IOException or UnauthorizedAccessException){
                WarnOnce("Inventory price settings",ex);
                if(form.DialogResult==DialogResult.OK){
                    e.Cancel=true;
                    MessageBox.Show(form,ex.Message,"Could not save preferences");
                }
            }
        };
        form.Paint+=(_,e)=>{
            var g=e.Graphics;
            g.TranslateTransform(form.AutoScrollPosition.X,form.AutoScrollPosition.Y);
            DashText(g,"NEW IN HUNGER BUDDY",new(32,12,320,22),13,BookAccent,true);
            AtlasTitle(g,"Inventory prices",new(31,35,370,42),30);
            DashText(g,"See what your loot is worth without hovering over every item.",new(32,76,560,26),16,AtlasPaper);
            g.DrawImageUnscaled(tiles,33,119);
            if(toggle.Checked)for(int i=0;i<items.Length;i++)
                if(items[i]?.UnitPrice>0)InventoryLayer.Example(g,size,style,new(33+i*112,119,106,106),items[i].UnitPrice,true);
            DashText(g,"Raid preview   ·   Desktop recordings can include prices.",new(32,228,555,25),14,AtlasSoft);
            DashText(g,"STYLE",new(32,266,240,26),13,BookAccent,true);
            DashText(g,InventoryLayer.Styles[style],new(76,297,160,38),16,AtlasPaper,true,true);
            DashText(g,"SIZE",new(312,266,240,26),13,BookAccent,true);
            using var pen=new Pen(AtlasRule);
            g.DrawLine(pen,32,361,588,361);
            DashText(g,"Change later in Settings → Overlay",new(32,385,255,38),14,AtlasSoft);
        };
        return form;
    }
}
