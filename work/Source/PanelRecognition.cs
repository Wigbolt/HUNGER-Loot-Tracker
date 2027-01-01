// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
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

        static readonly Point[] Lit=new[]{new Point(5,5),new Point(17,5),new Point(29,5),new Point(17,17),new Point(5,29)};
        internal static Rectangle Search(Rectangle area,float ratio){
            int pad=(int)System.Math.Ceiling(8/ratio)+3;
            area.Inflate(pad,pad);
            return area;
        }
        // Search in physical pixels. Keep the existing bright/dark header gate and
        // reject isolated bright specks and multiple distinct matches.
        internal static Point? Locate(Bitmap tile,int pad,float ratio){
            using var pixels=new HoverPixels(tile);
            System.Span<int> matches=stackalloc int[17];
            matches.Clear();
            int minX=9,maxX=-9,minY=9,maxY=-9;
            for(int dy=-8;dy<=8;dy++)for(int dx=-8;dx<=8;dx++){
                int x=pad+(int)System.Math.Round(dx/ratio),y=pad+(int)System.Math.Round(dy/ratio);
                if(G(tile,x+17,y+17)<=150 || !Header(tile,x,y))continue;
                int hits=0;
                foreach(var p in Lit){
                    int a=x+p.X,b=y+p.Y;
                    if(G(tile,a-1,b)+G(tile,a+1,b)+G(tile,a,b-1)+G(tile,a,b+1)>560)hits++;
                }
                if(hits!=5 || G(tile,x+29,y+29)>140 || G(tile,x+17,y+29)>140 || G(tile,x+29,y+17)>140)continue;
                // A bright edge in scenery can resemble the inner grid. Require dark
                // space immediately outside the upper row and the left column too.
                if(G(tile,x+5,y-3)>125 || G(tile,x+17,y-3)>125 || G(tile,x+29,y-3)>125 ||
                   G(tile,x-3,y+5)>125 || G(tile,x-3,y+17)>125 || G(tile,x-3,y+29)>125)continue;
                matches[dy+8]|=1<<(dx+8);
                minX=System.Math.Min(dx,minX);maxX=System.Math.Max(dx,maxX);
                minY=System.Math.Min(dy,minY);maxY=System.Math.Max(dy,maxY);
            }
            if(minX>maxX || maxX-minX>11*ratio || maxY-minY>11*ratio)return null;
            int Mid(int a,int b)=>a==-8 && b<0?-8:b==8 && a>0?8:(a+b)/2;
            var shift=new Point(Mid(minX,maxX),Mid(minY,maxY));
            bool valid=Header(tile,pad+(int)System.Math.Round(shift.X/ratio),pad+(int)System.Math.Round(shift.Y/ratio));
            // Snapping axes independently can land outside the matching cluster.
            // Only recover from a solid 3x3 group that passed every gate above.
            int cx=(minX+maxX)/2,cy=(minY+maxY)/2;
            if((cx==shift.X && cy==shift.Y) || System.Math.Abs(cx)>=8 || System.Math.Abs(cy)>=8)return valid?shift:null;
            int mask=7<<(cx+7);
            if((matches[cy+7]&matches[cy+8]&matches[cy+9]&mask)!=mask)return valid?shift:null;
            if(!valid)return new Point(cx,cy);

            // Never move a valid corner or a narrow edge. For a single clipped
            // axis compare the outer halves of the five bright cells.
            if(!(cx==shift.X && maxY-minY>=4 || cy==shift.Y && maxX-minX>=4))return shift;
            int Support(int dx,int dy,int offset=3){
                int x=pad+(int)System.Math.Round(dx/ratio)+offset*(shift.X/8);
                int y=pad+(int)System.Math.Round(dy/ratio)+offset*(shift.Y/8);
                int n=0;
                foreach(var p in Lit)if(G(tile,x+p.X,y+p.Y)>150)n++;
                return n;
            }
            if(Support(shift.X,shift.Y)>=3 || Support(cx,cy)!=5)return shift;
            // A strip across the top or left can hide several outer samples.
            // Keep the valid edge if it still has light one pixel in and
            // the proposed centre is brighter on the side facing that edge.
            if((shift.X==-8 || shift.Y==-8) && Support(shift.X,shift.Y,2)>0 &&
               Support(cx,cy,4)>Support(cx,cy,-4))return shift;
            return new Point(cx,cy);
        }
        static bool HasHeader(IPanelSamples source,Rectangle area,int origin){
            var (image,x,y)=source.Sample(area,origin);
            return Header(image,x,y) || source is WideFrame wide && wide.FindShift(area,origin);
        }
        internal static PanelKind Detect(IPanelSamples source,CaptureMode mode,int left,bool inContainer){
            bool grid=HasHeader(source,Grid,left);
            bool full=!grid && HasHeader(source,Inventory,left);
            bool split=!grid && !full && left!=0 && HasHeader(source,Inventory,0);
            if((mode & CaptureMode.Raid)!=0){
                if(grid)return PanelKind.LootGrid;
                if((!full && !split) || inContainer){
                    var (image,x,y)=source.Sample(Pouch,left);
                    if(PouchAnchor(image,x+12,y+12,inContainer && !full && !split))return PanelKind.LootGrid;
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
