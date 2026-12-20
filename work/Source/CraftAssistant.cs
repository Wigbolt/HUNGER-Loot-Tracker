// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using static MarketRules;

partial class Loot {
    enum CraftFilter { All, Ready, Almost, Profit, Sell }
    sealed record Ingredient(string Name,long Have,long Need,long Short,long Listed,long Cost);
    sealed record CraftQuote(Ingredient[] Parts,long Max,long Missing,long? Buy,long? Materials,long? Output){
        public long? Advantage=>Output-Buy-Materials;
    }

    // One snapshot per open assistant. Reuse sorted depth across recipes and slider positions.
    sealed class CraftAssistant:IDisposable {
        readonly Loot owner;
        readonly Timer clock=new();
        readonly Action refresh;
        readonly Dictionary<string,long> quantities=new(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string,CraftQuote> singles=new();
        ILookup<string,Bid> orders;
        Storage stash;
        DateTimeOffset expires;
        Dictionary<string,List<Bid>> feed;
        bool market,enabled,visible=true;
        int feedCount;
        public CraftFilter Filter;
        public bool Active {get;private set;}
        public bool Scanned=>enabled && stash?.Capacity>0;
        public bool Partial=>Scanned && !stash.Complete;
        public bool Estimated=>Scanned && (Partial || stash.Cached.Count>0);
        public string Guide=>enabled?"Open General Storage and scroll through your stash.":"Enable My Stash in Settings to scan your items.";
        public string Status=>!Scanned?Guide:
            $"{(Partial?"Partial scan":Estimated?"Cached estimate":"Stash")} · {stash.Seen:dd MMM HH:mm} · "+
            (!market?"Market off":orders.Count==0?"Vendor only":"Bids + vendor");
        public CraftAssistant(Loot owner,Action refresh){
            this.owner=owner;
            this.refresh=refresh;
            clock.Tick+=delegate{Sync();};
        }
        public void Dispose()=>clock.Dispose();
        public void SetVisible(bool value){
            visible=value;
            if(visible)Sync();
            Schedule();
        }
        void Schedule(){
            clock.Stop();
            if(!Active || !visible || expires==DateTimeOffset.MaxValue)return;
            clock.Interval=(int)Math.Clamp(Math.Ceiling((expires-DateTimeOffset.UtcNow).TotalMilliseconds),1,int.MaxValue);
            clock.Start();
        }
        public void Toggle(){
            Active=!Active;
            Filter=Active?CraftFilter.Ready:CraftFilter.All;
            if(Active)Read(DateTimeOffset.UtcNow);
            else clock.Stop();
        }
        public void Sync()=>Sync(DateTimeOffset.UtcNow);
        internal void Sync(DateTimeOffset now){
            if(!Active || !visible)return;
            if(owner.storage==stash && enabled==setup.MyStash && market==setup.Market &&
                (!market || feed==(owner.marketSnapshot??owner.localBids.Value) && feedCount==feed.Count) && now<expires)return;
            Read(now);
            refresh();
        }
        void Read(DateTimeOffset now){
            market=setup.Market;
            enabled=setup.MyStash;
            stash=owner.storage;
            feed=market?owner.marketSnapshot??owner.localBids.Value:null;
            feedCount=feed?.Count??0;
            quantities.Clear();
            singles.Clear();
            if(Scanned)foreach(var s in stash.Slots.Values)
                quantities[s.Name]=quantities.GetValueOrDefault(s.Name)+s.Units;
            var live=feed==null || !Scanned?Enumerable.Empty<Bid>():feed.Values.SelectMany(v=>v);
            orders=live.Where(b=>b.Quantity>0 && b.Price>0 && Fresh(b,now))
                .OrderBy(b=>b.Side=="buy"?-b.Price:b.Price).ToLookup(b=>b.Name,StringComparer.OrdinalIgnoreCase);
            expires=orders.SelectMany(g=>g).Select(b=>b.Expires<b.Captured.AddMinutes(15)?b.Expires:b.Captured.AddMinutes(15))
                .DefaultIfEmpty(DateTimeOffset.MaxValue).Min();
            Schedule();
        }
        // Sell only the stock this batch would consume. Unused inventory cancels out.
        long? Sell(string name,long units){
            if(units==0)return 0;
            long? vendor=ValueOf(name);
            var (filled,total)=QuoteOrders(orders[name].Where(b=>b.Price>(vendor??0)),"buy",units);
            return filled==units?total:total+(units-filled)*vendor;
        }
        public CraftQuote Quote(string name,int crafts){
            if(!Scanned)return null;
            if(crafts==1 && singles.TryGetValue(name,out var cached))return cached;
            long max=long.MaxValue,missing=0;
            long? buy=0,materials=0;
            var parts=new List<Ingredient>();
            foreach(var (part,count) in Catalog.Recipes[name].Parts){
                long have=quantities.GetValueOrDefault(part),need=(long)count*crafts;
                max=Math.Min(max,have/count);
                long shortage=Math.Max(0,need-have);
                missing+=shortage;
                var (listed,cost)=QuoteOrders(orders[part],"sell",shortage);
                parts.Add(new(part,have,need,shortage,listed,cost));
                materials+=Sell(part,need-shortage);
                if(listed<shortage || Partial && shortage>0)buy=null;
                else buy+=cost;
            }
            var result=new CraftQuote(parts.ToArray(),max,missing,buy,materials,Sell(name,crafts));
            if(crafts==1)singles[name]=result;
            return result;
        }
        public string[] Apply(IEnumerable<string> names){
            if(!Scanned || Filter==CraftFilter.All)return names.ToArray();
            CraftQuote One(string n)=>Quote(n,1);
            return Filter switch{
                CraftFilter.Ready=>names.Where(n=>One(n).Max>0).OrderByDescending(n=>One(n).Max).ToArray(),
                CraftFilter.Almost=>names.Where(n=>!Partial && One(n).Missing==1).ToArray(),
                CraftFilter.Profit=>names.Where(n=>One(n).Advantage>0).OrderByDescending(n=>One(n).Advantage).ToArray(),
                CraftFilter.Sell=>names.Where(n=>One(n).Materials>0 && One(n).Advantage<0)
                    .OrderBy(n=>One(n).Advantage).ToArray(),
                _=>names.ToArray()
            };
        }
        static readonly string[] labels={"Craftable now","Almost there","Most profitable","Better to sell"};
        public string Hint=>Filter switch{
            CraftFilter.Ready=>"Ready from stash",
            CraftFilter.Almost=>Partial?"Finish the scan to check shortages":"One unit short of one craft",
            CraftFilter.Profit=>"Highest gain for one craft",
            CraftFilter.Sell=>"Selling beats one craft",
            _=>"All recipes"
        };
        public bool Ready=>Active && Scanned && Filter==CraftFilter.Ready;
        string Limit(long count)=>(Estimated && !Partial?"≈ ":"")+count+(Partial?"+":"")+"×";
        public int Preset(string name)=>Ready && name!=null && Catalog.Recipes.ContainsKey(name)?(int)Math.Min(999,Quote(name,1).Max):0;
        public void DrawLimit(Graphics g,string name,Rectangle bounds){
            var value=Limit(Quote(name,1).Max);
            DashBox(g,bounds,Color.FromArgb(53,45,33),Color.FromArgb(97,76,45));
            int size=Math.Min(bounds.Height*3/5,bounds.Width*3/(2*value.Length));
            Text(g,value,bounds,size,AtlasGold,true,StringAlignment.Center);
        }
        public string RowHint(string name){
            var q=Quote(name,1);
            if(q==null)return null;
            if(Filter is CraftFilter.Profit or CraftFilter.Sell && q.Advantage.HasValue)
                return (q.Advantage>0?"Craft +":"Sell +")+FormatMoney(Math.Abs(q.Advantage.Value));
            return q.Max>0?$"Can craft {q.Max}"+(Partial?"+":""):
                Partial?"Scan incomplete":$"Missing {q.Missing}"+(q.Buy==null?" · No full offer":"");
        }
        public static Rectangle Chip(Rectangle box,int i)=>new(box.X+i%2*(box.Width/2),box.Y+i/2*(box.Height/2),box.Width/2-4,box.Height/2-4);
        public void Choose(int i){
            var next=(CraftFilter)(i+1);
            Filter=Filter==next?CraftFilter.All:next;
        }
        static void Text(Graphics g,string value,Rectangle r,int size,Color color,bool bold=false,StringAlignment align=StringAlignment.Near){
            using var face=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
            using var brush=new SolidBrush(color);
            using var format=new StringFormat{Alignment=align,LineAlignment=StringAlignment.Center,
                FormatFlags=StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter};
            FaceText(g,value,face,brush,r,format);
        }
        public void Controls(Graphics g,Rectangle toggle,Rectangle grid,int size){
            void Button(Rectangle r,string label,bool active){
                DashBox(g,r,active?Color.FromArgb(56,46,31):AtlasRail,active?AtlasGold:AtlasRule);
                Text(g,label,r,size,active?AtlasGold:AtlasPaper,true,StringAlignment.Center);
            }
            Button(toggle,Active?"Recipe book":"Crafting Assistant",false);
            if(!Active || !Scanned)return;
            for(int i=0;i<4;i++)Button(Chip(grid,i),labels[i],(int)Filter==i+1);
        }
        public void Draw(Graphics g,string name,int crafts,Rectangle area,int gap,int rowH,int bottom,
            Action<Graphics,Rectangle,string> tile,Func<string,Rectangle,bool> hover){
            int x=area.X,y=area.Y,w=area.Width,right=area.Right;
            bool small=w<460;
            int px=small?12:15,cap=small?11:13,pad=small?4:8;
            using var rail=new SolidBrush(AtlasRail);
            using var band=new SolidBrush(Color.FromArgb(47,46,42));
            using var line=new Pen(AtlasRule);
            var red=Color.LightSalmon;
            if(!Scanned || name==null){
                g.FillRectangle(rail,x,y,w,bottom-y);
                Text(g,!Scanned?"No stash scan":Ready?"Nothing ready in this selection":Partial && Filter==CraftFilter.Almost?"Incomplete scan":"No matching recipes",
                    new(x+12,y+10,w-24,34),px+3,AtlasGold,true);
                string msg=!Scanned?Guide:Partial?"Scroll through storage and hover marked items.":Ready?"Try Almost there or show all recipes.":"Clear the active filter or change your search.";
                Text(g,msg,new(x+12,y+46,w-24,28),cap,AtlasPaper);
                Text(g,!Scanned?"Vendor estimates are still in Recipe book.":Status,new(x+12,y+76,w-24,28),cap,AtlasSoft);
                return;
            }
            var q=Quote(name,crafts);
            void Value(long? amount,int a,int b,int cy,Color color,int size,bool signed=false){
                if(amount.HasValue)CardMoney(g,amount.Value,b-pad,cy,size,b-a-pad*2,StringAlignment.Far,color,signed,compact:true);
                else Text(g,"—",new(a,cy-11,b-a-pad,22),px,AtlasSoft,false,StringAlignment.Far);
            }
            int split=x+w*26/100,mid=x+w*60/100;
            g.FillRectangle(rail,area);
            void Metric(int a,int b,string label,string text,long? value,Color color,bool signed=false){
                if(a!=x)g.DrawLine(line,a,y,a,area.Bottom);
                Text(g,label,new(a+pad,y+2,b-a-2*pad,area.Height*2/5),cap,AtlasSoft);
                if(text!=null)Text(g,text,new(a+pad,y+area.Height*2/5,b-a-2*pad,area.Height/2),a==x?px+6:px,color,true);
                else Value(value,a,b,y+area.Height*2/3,color,px+2,signed);
            }
            bool stocked=q.Missing==0;
            Metric(x,split,"From stash",Limit(q.Max),null,AtlasGold);
            Metric(split,mid,stocked?"Selected batch":"Cost to buy",stocked?$"{crafts} ready":Partial?"Verify scan":!market?"Market off":q.Buy==null?"Unavailable":null,q.Buy,stocked?ProfitInk:AtlasPaper);
            string decision=q.Advantage switch{>0=>"Crafting gains",<0 when q.Materials>0=>"Selling gains",<0=>"Skip craft",0=>"Break even",_=>"No estimate"};
            long? benefit=q.Advantage<0 && q.Materials>0?-q.Advantage:q.Advantage;
            Metric(mid,right,decision,null,benefit,benefit>0?ProfitInk:benefit<0?red:AtlasPaper,true);
            y=area.Bottom+gap;
            int a=x+w*(stocked?44:39)/100,b=x+w*(stocked?58:51)/100,c=x+w*(stocked?72:63)/100,d=x+w*(stocked?84:76)/100;
            int header=small?22:28;
            void Columns(int h){
                foreach(int edge in new[]{a,b,c,d})g.DrawLine(line,edge,y,edge,y+h-1);
            }
            void Cell(string text,int l,int r,int h,Color color,bool bold=false)=>
                Text(g,text,new(l,y,r-l-3,h),cap,color,bold,StringAlignment.Far);
            g.FillRectangle(band,x,y,w,header);
            Text(g,"Ingredient",new(x+pad,y,a-x-pad,header),cap,AtlasGold,true);
            Cell("Need",a,b,header,AtlasGold,true);
            Cell("Have",b,c,header,AtlasGold,true);
            Cell(stocked?"Left":small?"Miss":"Missing",c,d,header,AtlasGold,true);
            Cell(stocked?small?"Max":"Max crafts":"Buy cost",d,right,header,AtlasGold,true);
            Columns(header);
            y+=header;
            foreach(var part in q.Parts){
                var r=new Rectangle(x,y,w,rowH);
                RecipeRow(g,r,false,hover(part.Name,r));
                Columns(rowH);
                int icon=Math.Min(36,rowH-4);
                tile(g,new(x+3,y+(rowH-icon)/2,icon,icon),part.Name);
                Text(g,part.Name,new(x+icon+6,y,a-x-icon-8,rowH),px,AtlasPaper);
                Cell(part.Need.ToString(),a,b,rowH,AtlasPaper);
                Cell(part.Have+(Partial?"+":""),b,c,rowH,AtlasPaper);
                if(stocked){
                    long capacity=part.Have/(part.Need/crafts);
                    Cell((part.Have-part.Need)+(Partial?"+":""),c,d,rowH,AtlasSoft);
                    Cell(Limit(capacity),d,right,rowH,capacity==q.Max?AtlasGold:AtlasPaper,capacity==q.Max);
                }else{
                    Cell(part.Short==0?"—":Partial?"?":part.Short.ToString(),c,d,rowH,part.Short>0?AtlasGold:AtlasSoft);
                    if(part.Short==0 || Partial)Cell("—",d,right,rowH,AtlasSoft);
                    else if(part.Listed<part.Short)Cell(part.Listed>0?$"Only {part.Listed}":"No ask",d,right,rowH,red);
                    else Value(part.Cost,d,right,y+rowH/2,AtlasPaper,px);
                }
                y+=rowH;
            }
            int h=Math.Min(54,bottom-y);
            g.FillRectangle(band,x,y,w,h);
            int center=x+w/2;
            g.DrawLine(line,center,y,center,y+h-1);
            void Total(string label,long? amount,int l,int r){
                Text(g,label,new(l+pad,y,r-l-2*pad,h/2),cap,AtlasSoft);
                Value(amount,l,r,y+h*3/4,AtlasPaper,px);
            }
            Total("Sell materials",q.Materials,x,center);
            Total("Sell crafted items",q.Output,center,right);
            if(stocked && !Partial && bottom-y-h>=44){
                var limits=q.Parts.Where(p=>p.Have/(p.Need/crafts)==q.Max)
                    .Select(p=>$"{(q.Max+1)*(p.Need/crafts)-p.Have} × {p.Name}");
                Text(g,$"For {q.Max+1} crafts, add "+string.Join("  ·  ",limits),new(x+pad,y+h+4,w-2*pad,32),cap,AtlasGold);
            }
        }
    }
}
