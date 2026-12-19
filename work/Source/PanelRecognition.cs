// SPDX-License-Identifier: GPL-3.0-only
using System.Drawing;

partial class Loot {
    enum PanelKind { None, LootGrid, Bag, SplitBag, Hover }
    // A scaled sample borrows scratch storage until the next call. Consume it immediately.
    interface IPanelSamples {
        (Bitmap Image,int X,int Y) Sample(Rectangle area,int origin);
    }
    static class PanelRecognition {
        internal static readonly Rectangle Inventory=new(88,168,36,36),Grid=new(1098,674,36,36),
            Stash=new(50,201,112,44),Pouch=new(1302,127,239,25);

        static bool HasHeader(IPanelSamples source,Rectangle area,int origin){
            var (image,x,y)=source.Sample(area,origin);
            return Header(image,x,y);
        }
        internal static PanelKind Detect(IPanelSamples source,CaptureMode mode,int left,bool inContainer){
            bool grid=HasHeader(source,Grid,left);
            bool full=!grid && HasHeader(source,Inventory,left);
            bool split=!grid && !full && left!=0 && HasHeader(source,Inventory,0);
            if((mode & CaptureMode.Raid)!=0){
                if(grid)return PanelKind.LootGrid;
                if((!full && !split) || inContainer){
                    var (image,x,y)=source.Sample(Pouch,left);
                    if(PouchAnchor(image,x+12,y+12))return PanelKind.LootGrid;
                }
                if(full || split)return split?PanelKind.SplitBag:PanelKind.Bag;
            }
            if((mode & CaptureMode.Hub)!=0){
                if(grid || full || split)return PanelKind.Hover;
                var (image,x,y)=source.Sample(Stash,left);
                if(StashWidth(image,x,y)!=0)return PanelKind.Hover;
            }
            return PanelKind.None;
        }
    }
}
