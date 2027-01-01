// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using static MarketRules;

partial class Loot {
    sealed partial class TradePanel {
        string pickedName;
        bool compactDetails;
        Holding Picked=>shownStock.FirstOrDefault(x=>x.Name==pickedName)??shownStock.FirstOrDefault();
        bool SideDetails=>Inner>=940 && Height>=625;
        int TableRight=>RightEdge-(SideDetails?Math.Clamp(Inner*22/100,234,332)+16:0);
        int TableWidth=>TableRight-Pad;
        static string Expiry(Bid bid,DateTimeOffset now){
            if(bid==null)return "—";
            if(bid.Expires<=now)return "Expired";
            long minutes=(long)Math.Ceiling((bid.Expires-now).TotalMinutes);
            if(minutes>=1440)return $"{minutes/1440}d {minutes/60%24}h";
            if(minutes>=60)return $"{minutes/60}h {minutes%60}m";
            return minutes+"m";
        }
        Action StockAction(Holding row,Action<Holding> action){
            var store=Store;
            int version=hitVersion;
            return ()=>{
                if(version!=hitVersion || store!=Store || !StorageList || stockPage!=0)return;
                var current=shownStock.FirstOrDefault(h=>h.Name==row.Name);
                if(current==null)return;
                Bid best=null;
                if(setup.Market && (owner.marketSnapshot??owner.localBids.Value).TryGetValue(current.Name,out var orders)){
                    var now=DateTimeOffset.UtcNow;
                    best=orders.Where(b=>Fresh(b,now) && b.Side=="buy").MaxBy(b=>b.Price);
                }
                if(best!=row.Best){Reload();return;}
                action(current);
            };
        }
        void OpenStockLink(Holding h){
            if(setup.Market)Visit(CompanionLink(h.Best)??TradeUrl);
        }
        void PickStock(Holding h){
            ClearHits();
            pickedName=h.Name;
            compactDetails=!SideDetails;
            LayoutStorageSearch();
            Focus();
            Invalidate();
        }
        void DrawStockTable(Graphics g,bool priced){
            int px=Math.Clamp(TableWidth/64,12,17),cap=Math.Max(11,px-2);
            int head=StockStart-StockButton,bottom=StockStart+StockVisible*StockRow;
            bool narrow=TableWidth<760;
            int[] edges=narrow?new[]{0,24,33,42,56,71,88,100}:new[]{0,27,35,43,57,72,88,100};
            int Edge(int k)=>Pad+TableWidth*edges[k]/100;
            Rectangle Box(int i,int y,int h){
                int inset=i==1 || i==2 || i==6?1:Math.Clamp(TableWidth/100,4,13);
                return new(Edge(i)+inset,y,Edge(i+1)-Edge(i)-2*inset,h);
            }
            var now=DateTimeOffset.UtcNow;
            using var rule=new Pen(AtlasRule);
            using var rail=new SolidBrush(AtlasRail);
            using var band=new SolidBrush(Color.FromArgb(44,43,41));
            using var timeFont=PanelFont(g,cap);
            using var selectedRow=new SolidBrush(Color.FromArgb(53,45,32));
            g.FillRectangle(rail,Pad,head,TableWidth,bottom-head);
            g.FillRectangle(band,Pad,head,TableWidth,StockButton);
            string[] titles={"Item","Owned","Wanted",narrow?"Vendor / ea":"Vendor each",narrow?"Bid / ea":"Best bid each","Extra total ↓","Companion"};
            for(int i=0;i<7;i++){
                var area=Box(i,head,StockButton);
                Caption(g,titles[i],area,FitCaption(g,titles[i],area.Width-4,cap),i==5?AtlasGold:AtlasSoft,true,i>=3 && i<=5,i==1||i==2||i==6);
            }
            stockEnd=Math.Max(0,shownStock.Length-StockVisible);
            stockOffset=Math.Min(stockOffset,stockEnd);
            var active=Picked;
            if(active==null){
                string empty=!setup.MyStash && Store.Capacity==0?"Enable My Stash in Settings to start scanning.":
                    Store.Capacity==0?"Open "+StoreName+" to scan your items.":
                    !priced && stockFilter<2?"No current bids. Choose All items.":"No matching items";
                Caption(g,empty,new(Pad,StockStart,TableWidth,StockRow),px,AtlasSoft,center:true);
            }
            for(int i=0;i<StockVisible && i+stockOffset<shownStock.Length;i++){
                var h=shownStock[i+stockOffset];
                int row=StockStart+i*StockRow,size=Math.Min(StockRow*2/3,TableWidth/20);
                Rectangle Cell(int k)=>Box(k,row,StockRow);
                var target=new Rectangle(Pad,row,TableWidth,StockRow);
                if(SideDetails && h==active){
                    g.FillRectangle(selectedRow,target);
                    g.FillRectangle(Brushes.Tan,Pad,row,3,StockRow);
                }else if(target.Contains(mouse))g.FillRectangle(band,target);
                g.DrawLine(rule,Pad,row,TableRight,row);
                Tile(g,h.Name,Cell(0).Left,row+(StockRow-size)/2,size);
                var name=new Rectangle(Cell(0).Left+size+8,row,Cell(0).Width-size-8,StockRow);
                using(var face=PanelFont(g,px,UiFont.Weight.Bold)){
                    const TextFormatFlags flags=TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|TextFormatFlags.WordBreak;
                    var bounds=TextRenderer.MeasureText(g,h.Name,face,new Size(name.Width,int.MaxValue),flags);
                    name.Y+=Math.Max(0,(name.Height-bounds.Height)/2);
                    name.Height=Math.Min(name.Height,bounds.Height);
                    TextRenderer.DrawText(g,h.Name,face,name,AtlasPaper,flags|TextFormatFlags.EndEllipsis);
                }
                AtlasText(g,h.Units.ToString(),Cell(1),px,AtlasPaper,true);
                Caption(g,h.Demand>0?h.Demand.ToString():"—",Cell(2),px,AtlasPaper,center:true);
                AtlasMoney(g,h.Price,Cell(3),px,true,AtlasPaper,compact:true);
                if(h.Best is Bid bid){
                    int line=px+4;
                    var price=Cell(4);
                    price.Height=line;
                    price.Y=row+StockRow/2-line;
                    if(bid.Price>0)AtlasMoney(g,bid.Price,price,px,true,AtlasPaper,compact:true);
                    else Caption(g,"Open",price,px,AtlasSoft,right:true);
                    price.Y+=line;
                    string prefix=bid.Count>1?"First ":narrow?"":"Ends in ";
                    var timeInk=bid.Expires-now<TimeSpan.FromMinutes(10)?AtlasGold:AtlasSoft;
                    string time=prefix+Expiry(bid,now);
                    int clockX=price.Right-TextRenderer.MeasureText(g,time,timeFont,Size.Empty,TextFormatFlags.NoPadding).Width-14;
                    if(clockX>=price.Left){
                        int cy=price.Top+line/2;
                        using var outline=new Pen(timeInk);
                        g.DrawEllipse(outline,clockX,cy-4,9,9);
                        g.DrawLine(outline,clockX+4,cy-2,clockX+4,cy+1);
                        g.DrawLine(outline,clockX+4,cy+1,clockX+6,cy+1);
                    }
                    TextRenderer.DrawText(g,time,timeFont,price,timeInk,AtlasFlags|TextFormatFlags.Right);
                }else Caption(g,"—",Cell(4),px,AtlasSoft,right:true);
                long extra=h.Profit.extra;
                if(extra>0)AtlasMoney(g,extra,Cell(5),px,true,ProfitInk,bold:true,compact:true,gain:true);
                else Caption(g,"—",Cell(5),px,AtlasSoft,right:true);
                if(setup.Market){
                    var go=Cell(6);
                    hits.Add((go,StockAction(h,OpenStockLink)));
                    bool direct=CompanionLink(h.Best)!=null;
                    Caption(g,direct?"↗":"Market ↗",go,direct?px+5:cap,go.Contains(mouse)?AtlasPaper:AtlasGold,center:true);
                }
                hits.Add((target,StockAction(h,PickStock)));
            }
            using var separator=new Pen(Color.FromArgb(79,71,59));
            for(int k=1;k<7;k++)g.DrawLine(k==5?separator:rule,Edge(k),head,Edge(k),active==null?StockStart:bottom);
            g.DrawRectangle(rule,Pad,head,TableWidth-1,bottom-head);
            if(stockEnd>0){
                int height=StockRow*StockVisible;
                int thumb=Math.Max(15,height*StockVisible/shownStock.Length);
                g.FillRectangle(Brushes.Tan,TableRight-4,StockStart+(height-thumb)*stockOffset/stockEnd,4,thumb);
            }
            if(SideDetails && active!=null)
                DrawItemDetails(g,active,new(TableRight+16,StockControls,RightEdge-TableRight-16,bottom-StockControls),false);
            string market=!setup.Market?"Market off":!priced?"Market data unavailable":
                $"Market snapshot · {(int)(now-data.Min(x=>x.Captured)).TotalMinutes} min ago";
            if(overlay){
                int width=Inner/2-115;
                if(error!=null)Caption(g,error,new(Pad,Height-37,width,32),cap,Color.LightSalmon);
                Caption(g,market,new(RightEdge-width,Height-37,width,32),cap,AtlasSoft,right:true);
                return;
            }
            Caption(g,error??$"{shownStock.Length} item types  ·  Bids limited by demand",new(Pad,bottom,Inner*55/100,35),cap,AtlasSoft);
            Caption(g,(Small?"":"HUNGER Companion   ·   ")+market,new(SX(55),bottom,RightEdge-SX(55),35),cap,AtlasSoft,right:true);
        }
        void DrawItemDetails(Graphics g,Holding h,Rectangle r,bool compact){
            DashBox(g,r,AtlasRail,AtlasRule,6);
            int margin=Math.Clamp(r.Width/16,12,20);
            int left=r.Left+margin,right=r.Right-margin;
            int px=Math.Clamp(r.Height/36,13,16);
            int line=Math.Clamp(r.Height/14,24,44);
            int button=Math.Clamp(r.Height/13,30,44);
            int actions=r.Bottom-button*2-10;
            int info=actions-5*line-2*margin;
            int split=compact?r.Left+r.Width*43/100:left;
            int centerWidth=compact?split-left-margin:right-left;
            int top=r.Top+(compact?margin:12);
            if(compact)info=r.Top+Math.Max(6,(actions-r.Top-5*line-2*margin)/2);
            void ActionBox(string title,Rectangle area,Action click,bool solid){
                bool hot=area.Contains(mouse);
                if(solid)DashBox(g,area,hot?Color.Wheat:AtlasGold,AtlasGold);
                Caption(g,title,area,FitCaption(g,title,area.Width-12,px),solid?AtlasRail:hot?AtlasPaper:AtlasGold,true,center:true);
                hits.Add((area,click));
            }
            if(compact)ActionBox("‹   Back to items",new(left,top,centerWidth,button),()=>BackToStorage(),false);
            else AtlasLabel(g,"SELECTED ITEM",new(left,top,centerWidth,20),11,AtlasSoft,1.6f);
            int iconTop=top+(compact?button:24);
            int iconSpace=(compact?r.Bottom-8:info)-iconTop;
            int size=Math.Clamp(iconSpace-68,30,104);
            int iconY=iconTop+Math.Max(0,(iconSpace-size-62)/2);
            Tile(g,h.Name,left+(centerWidth-size)/2,iconY,size);
            int titleY=iconY+size+4;
            int titleSize=Math.Min(px+7,21);
            while(titleSize>12){
                using var font=PanelFont(g,titleSize,UiFont.Weight.Bold);
                if(TextRenderer.MeasureText(g,h.Name,font).Width<=centerWidth)break;
                titleSize--;
            }
            AtlasText(g,h.Name,new(left,titleY,centerWidth,27),titleSize,AtlasPaper,true);
            string quantities=$"{h.Units} owned   ·   {h.Demand} wanted";
            Caption(g,quantities,new(left,titleY+27,centerWidth,21),FitCaption(g,quantities,centerWidth,px-1,UiFont.Weight.Regular),AtlasSoft,center:true);
            using var rule=new Pen(AtlasRule);
            g.DrawLine(rule,split,info,right,info);
            info+=margin/2;
            void Field(string label,long? amount,bool gain=false,string text=null,Color? ink=null){
                int labelWidth=(right-split)*(amount.HasValue?45:52)/100;
                int labelSize=FitCaption(g,label,labelWidth-4,px-1,UiFont.Weight.Regular);
                Caption(g,label,new(split,info,labelWidth,line),labelSize,gain?ProfitInk:AtlasPaper);
                var value=new Rectangle(split+labelWidth,info,right-split-labelWidth,line);
                if(amount.HasValue)AtlasMoney(g,amount.Value,value,px,true,gain?ProfitInk:AtlasPaper,bold:true,compact:true,gain:gain);
                else Caption(g,text??"—",value,px,ink??AtlasSoft,true,right:true);
                info+=line;
            }
            Field("Vendor each",h.Price);
            Field("Best bid each",h.Best?.Price>0?h.Best.Price:null,text:h.Best==null?"—":"Open");
            var now=DateTimeOffset.UtcNow;
            Field(h.Best?.Count>1?"First expiry":"Expires in",null,text:Expiry(h.Best,now),
                ink:h.Best?.Expires-now<TimeSpan.FromMinutes(10)?AtlasGold:AtlasPaper);
            g.DrawLine(rule,split,info+margin/2,right,info+margin/2);
            info+=margin;
            var (units,extra)=h.Profit;
            Field(units>0?$"Sell {units}":"Above vendor",units>0?units*h.Price+extra:null);
            Field("Extra total",extra>0?extra:null,true);
            if(setup.Market){
                ActionBox(CompanionLink(h.Best)==null?"Open market  ↗":"View on Companion  ↗",
                    new(split,actions,right-split,button),StockAction(h,OpenStockLink),true);
                ActionBox("View all bids   ›",new(split,actions+button,right-split,button),StockAction(h,ViewBids),false);
                if(compact && error!=null)Caption(g,error,new(left,r.Bottom-28,centerWidth,24),12,AtlasGold,center:true);
            }else Caption(g,"Market off",new(split,actions,right-split,button),px,AtlasSoft,center:true);
        }
    }
}
