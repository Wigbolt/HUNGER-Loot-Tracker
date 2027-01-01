// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;

partial class Loot {
    // Both the cached grid and the scrolling path must verify faint cartridge counts.
    static int ContainerAmount(Bitmap b,Product item,int x,int y)=>
        item.name=="Heavy Ammunition" ? RaidAmount(b,item,x,y) : Amount(b,x,y,false);

    // Reuse only raw recognition. Transfer, hover and confidence logic still runs.
    // Compare every pixel including the quantity, pips, rim and tooltip area.
    sealed class PriceSlots {
        sealed class Cell {
            public int[] pixels;
            public Product item;
            public int sequence,quantity;
            public bool scaled;
        }
        readonly Dictionary<Rectangle,Cell> cells=new();
        int scan;
        public void Begin()=>scan++;
        // Invalidate ownership without allocating another 45–92 KB array per slot.
        public void Reset(){scan++;foreach(var cell in cells.Values)cell.item=null;}
        public Product Resolve(Bitmap b,Rectangle r,out int quantity){
            quantity=0;
            int w=r.Width;
            if(scrollRow!=0 || !ReferenceEquals(cachedFrame,b) || scanPixels==null){
                pp.misses++;
                return Match(b,r.X,r.Y,w==218,true);
            }
            if(!cells.TryGetValue(r,out var cell)){
                if(cells.Count==64)cells.Clear();
                cell=new Cell{pixels=new int[w*106]};
                cells.Add(r,cell);
            }
            int start=r.Y*2560+r.X;
            bool scaled=ScaledInput(b);
            bool same=cell.sequence==scan-1 && cell.item!=null && cell.scaled==scaled;
            cell.sequence=scan;
            for(int j=0;same && j<106;j++)
                same=scanPixels.AsSpan(start+j*2560,w).SequenceEqual(cell.pixels.AsSpan(j*w,w));
            if(same){
                pp.hits++;
                quantity=cell.quantity;
                return cell.item;
            }
            pp.misses++;
            cell.item=null;
            var product=Match(b,r.X,r.Y,w==218,true);
            if(product==null)return null;
            if(w==106 && product.max!=1){
                using(new PriceStep(Part.Qty))quantity=ContainerAmount(b,product,r.X+74,r.Y+77);
                if(quantity<1)return product;
            }else quantity=1;
            for(int j=0;j<106;j++)
                scanPixels.AsSpan(start+j*2560,w).CopyTo(cell.pixels.AsSpan(j*w,w));
            cell.scaled=scaled;cell.quantity=quantity;cell.item=product;
            return product;
        }
    }

    static bool Intersects(List<Rectangle> list,Rectangle box){
        foreach(var r in list)if(r.IntersectsWith(box))return true;
        return false;
    }
    static TagPrice PriorSlot(List<TagPrice> prior,int x,int y,int w,int offset,
        bool positive=false,Product item=null,int? count=null){
        if(prior!=null)foreach(var t in prior)
            if(t.x==x && t.y==y && t.width==w && t.panelOffset==offset &&
               (!positive || t.qty>0) && (item==null || item==t.product) &&
               (!count.HasValue || count==t.qty))return t;
        return null;
    }
    partial class PriceLayer {
        readonly record struct LabelState(Product Item,int Qty,int Unit,bool Covered,bool Marked);
        readonly record struct ViewState(int Half,int Row,int Revealed,int All,int Depth,
            Product Craft,int X,int Y,Product Focus,int Offset,float Scale,Point Alignment);
        ViewState? lastView;
        Dictionary<Rectangle,LabelState> painted=new(),incoming=new();
        bool CompareLabels(out int extent){
            using var step=new PriceStep(Part.Compare);
            extent=gridDepth;
            incoming.Clear();
            int added=0,changed=0,same=0;
            foreach(var t in labels){
                extent=Math.Max(extent,Math.Abs(t.y-(533+t.panelOffset)));
                var rect=InlineBar(t);
                var state=new LabelState(t.product,t.qty,t.UnitPrice,t.behindTooltip,MarkedMaterial(t.product.name));
                incoming[rect]=state;
                if(!painted.TryGetValue(rect,out var old))added++;
                else if(state!=old)changed++;
                else same++;
            }
            int removed=painted.Count-(incoming.Count-added);
            if(pp!=null){pp.added=added;pp.changed=changed;pp.same=same;pp.removed=removed;}
            return added+changed+removed==0 && labels.Count==incoming.Count;
        }
    }
}
