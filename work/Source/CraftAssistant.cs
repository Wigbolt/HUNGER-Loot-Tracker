// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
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

    bool hideCraftIntro;
    // One snapshot per open assistant. Reuse sorted depth across recipes and slider positions.
    sealed class CraftAssistant:IDisposable {
        readonly Loot owner;
        readonly Timer clock=new();
        readonly Action refresh;
        readonly Dictionary<string,long> quantities=new(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string,CraftQuote> singles=new(),maxima=new();
        ILookup<string,Bid> orders;
        Storage stash;
        DateTimeOffset expires;
        Dictionary<string,List<Bid>> feed;
        bool market,enabled,visible=true;
        int feedCount;
        public CraftFilter Filter;
        public bool Planning;
        public string PlanLabel=>Planning?"Overview":"Plan craft";
        public bool Active {get;private set;}
        public bool Scanned=>enabled && stash?.Capacity>0;
        public bool Partial=>Scanned && !stash.Complete;
        public bool Estimated=>Scanned && (Partial || stash.Cached.Count>0);
        public string Guide=>enabled && owner.forceFreshStorage?"Scan requested. Open General Storage and scroll.":enabled?"Open General Storage and scroll through your stash.":"Enable My Stash in Settings to scan your items.";
        bool steps;
        public bool HelpVisible {get;private set;}=true;
        public void Help(bool close){
            steps=!close;
            HelpVisible=!close;
            owner.hideCraftIntro=close;
        }
        public static Rectangle Dismiss(Rectangle r)=>r.Width>800?new(r.Right-106,r.Top,106,r.Height):new(r.Right-29,r.Top,29,r.Height);
        public bool InStorage=>owner.stashVisible && owner.storageGeneral;
        public bool CanRefresh=>enabled && !owner.forceFreshStorage;
        public void RequestScan(){
            if(!CanRefresh)return;
            owner.RestartStorage(fresh:true);
            refresh();
        }
        public string Updated=>Scanned?$"Stash · {stash.Seen:dd MMM HH:mm}":"No scan yet";
        public string Results(int n)=>n+(n==1?" recipe":" recipes")+(Ready?" you can make":"");
        public string Status=>enabled && owner.forceFreshStorage?"Scan requested · Scroll through General Storage":!Scanned?Guide:
            $"{(Partial?"Partial scan":Estimated?"Cached estimate":"Last updated")} · {stash.Seen:dd MMM HH:mm} · "+
            (!market?"Market off":orders.Count==0?"Vendor only":"Bids + vendor");
        public CraftAssistant(Loot owner,Action refresh){
            this.owner=owner;
            HelpVisible=owner?.hideCraftIntro!=true;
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
            ResetSort();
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
            maxima.Clear();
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
        int sort;
        public string SortLabel=>sort==1?"Name A–Z":sort==2?"Most crafts":Filter switch{
            CraftFilter.Ready=>"Most crafts",CraftFilter.Profit=>"Best profit",CraftFilter.Sell=>"Best sale",_=>"Level"
        };
        public void SortNext()=>sort=sort==0?1:sort==1 && Filter!=CraftFilter.Ready?2:0;
        public void ResetSort()=>sort=0;
        public string[] Apply(IEnumerable<string> names){
            var rows=Filtered(names);
            if(!Scanned || sort==0)return rows;
            return sort==1?rows.OrderBy(n=>n,StringComparer.OrdinalIgnoreCase).ToArray():
                rows.OrderByDescending(n=>Quote(n,1).Max).ToArray();
        }
        string[] Filtered(IEnumerable<string> names){
            if(!Scanned || Filter==CraftFilter.All)return names.ToArray();
            CraftQuote One(string n)=>Quote(n,1);
            return Filter switch{
                CraftFilter.Ready=>names.Where(n=>One(n).Max>0).OrderByDescending(n=>One(n).Max).ToArray(),
                CraftFilter.Almost=>names.Where(n=>!Partial && One(n).Parts.Count(p=>p.Short>0) is 1 or 2).ToArray(),
                CraftFilter.Profit=>names.Where(n=>One(n).Advantage>0).OrderByDescending(n=>One(n).Advantage).ToArray(),
                CraftFilter.Sell=>names.Where(n=>One(n).Materials>0 && One(n).Advantage<0)
                    .OrderBy(n=>One(n).Advantage).ToArray(),
                _=>names.ToArray()
            };
        }
        static readonly string[] labels={"Craftable now","Almost there","Most profitable","Better to sell"};
        static readonly string[] tips={
            "Make these with materials already in your stash.",
            "You need 1 or 2 more ingredient types for one craft.",
            "Crafting earns more than selling the materials.",
            "Selling the materials earns more than crafting."
        };
        public string Hint=>steps?"1. Choose a profession.  2. Pick an item.  3. Check total gain.":!Scanned?"Scan General Storage to see what you can make.":
            Partial && Filter==CraftFilter.Almost?"Finish scanning to check missing ingredients.":
            Filter==CraftFilter.All?"Choose a profession, an item and a quantity.":tips[(int)Filter-1];
        public string Tip(Rectangle grid,Point p){
            if(Scanned)for(int i=0;i<4;i++)if(Chip(grid,i).Contains(p))return tips[i];
            return null;
        }
        public bool Ready=>Active && Scanned && Filter==CraftFilter.Ready;
        string Limit(long count)=>(Estimated && !Partial?"≈ ":"")+count+(Partial?"+":"")+"×";
        public int Preset(string name)=>Ready && name!=null && Catalog.Recipes.ContainsKey(name)?(int)Math.Min(999,Quote(name,1).Max):0;
        CraftQuote Maximum(string name,int count){
            if(!maxima.TryGetValue(name,out var quote))maxima[name]=quote=Quote(name,count);
            return quote;
        }
        public void DrawLimit(Graphics g,string name,Rectangle bounds,bool selected=false){
            var single=Quote(name,1);
            string value="Max "+Limit(single.Max).TrimEnd('×');
            bool twoLines=bounds.Height>=40;
            if(!twoLines)DashBox(g,bounds,Color.FromArgb(53,45,33),Color.FromArgb(97,76,45));
            // Fit the complete glyph outlines, including the cached estimate symbol.
            using var font=new Font("Segoe UI",twoLines?bounds.Height>48?17:14:12,FontStyle.Bold,GraphicsUnit.Pixel);
            using var path=new System.Drawing.Drawing2D.GraphicsPath();
            using var fmt=StringFormat.GenericTypographic;
            path.AddString(value,font.FontFamily,(int)font.Style,font.Size,Point.Empty,fmt);
            var ink=path.GetBounds();
            float fit=Math.Min(1f,(bounds.Width-6)/ink.Width);
            var state=g.Save();
            float left=twoLines?bounds.Right-3-ink.Width*fit:bounds.X+(bounds.Width-ink.Width*fit)/2;
            g.TranslateTransform(left-ink.Left*fit,bounds.Y+bounds.Height/(twoLines?4f:2f)-(ink.Y+ink.Height/2)*fit);
            g.ScaleTransform(fit,fit);
            g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using var gold=new SolidBrush(AtlasGold);
            g.FillPath(gold,path);
            g.Restore(state);
            if(twoLines){
                var lower=new Rectangle(bounds.X,bounds.Y+bounds.Height/2,bounds.Width,bounds.Height/2);
                if(selected && single.Advantage is long gain && gain!=0){
                    CardMoney(g,gain,bounds.Right-25,lower.Y+lower.Height/2,12,bounds.Width-25,
                        StringAlignment.Far,gain>0?ProfitInk:Color.LightSalmon,true,compact:true);
                    Text(g,"/ ea",lower,11,AtlasSoft,false,StringAlignment.Far);
                }else Text(g,"craftable",lower,12,AtlasSoft,false,StringAlignment.Far);
                return;
            }
        }
        public string RowHint(string name){
            var q=Quote(name,1);
            if(q==null)return null;
            if(Filter is CraftFilter.Profit or CraftFilter.Sell && q.Advantage.HasValue)
                return (q.Advantage>0?"Craft +":"Sell +")+FormatMoney(Math.Abs(q.Advantage.Value));
            return q.Max>0?$"Can craft {q.Max}"+(Partial?"+":""):
                Partial?"Scan incomplete":$"Missing {q.Missing}"+(q.Buy==null?" · No full offer":"");
        }
        public static Rectangle Chip(Rectangle box,int i)=>box.Height>=100?
            new(box.X+i%2*(box.Width/2+2),box.Y+20+i/2*(box.Height/2),box.Width/2-5,box.Height/2-23):new(box.X+i/2*(box.Width/2+3),box.Y+i%2*(box.Height/2),box.Width/2-6,box.Height/2-4);
        public void Choose(int i){
            ResetSort();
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
            for(int group=0;group<2;group++){
                var r=Chip(grid,group*2);
                bool stacked=grid.Height>=100;
                string heading=stacked?(group==0?"WHAT CAN I MAKE?":"WHAT EARNS MORE?"):(group==0?"Availability":"Profit");
                Text(g,heading,new(r.X,r.Y-20,stacked?grid.Width:r.Width,20),stacked?12:size-1,stacked?AtlasGold:AtlasSoft);
            }
            for(int i=0;i<4;i++)Button(Chip(grid,i),labels[i],(int)Filter==i+1);
        }
        public void Explain(Graphics g,Rectangle bounds,int px){
            if(!HelpVisible)return;
            if(bounds.Width>800){
                DashBox(g,bounds,Color.FromArgb(49,42,30),Color.FromArgb(89,71,41),4);
                string[] guide={"How it works","1  Pick a profession","2  Choose an item","3  Check total gain","4  Plan craft (optional)"};
                int pitch=(bounds.Width-110)/5;
                for(int i=0;i<guide.Length;i++){
                    int left=bounds.X+12+i*pitch;
                    Text(g,guide[i],new(left,bounds.Y,pitch-10,bounds.Height),px,i==0?AtlasGold:AtlasPaper,true);
                    if(i>0 && i<4)Text(g,"›",new(left+pitch-12,bounds.Y,12,bounds.Height),px,AtlasGold);
                }
                Text(g,"Hide guide ×",Dismiss(bounds),px-1,AtlasSoft,false,StringAlignment.Center);
                return;
            }
            using var brush=new SolidBrush(AtlasRail);
            g.FillRectangle(brush,bounds);
            using var face=new Font("Segoe UI",px,GraphicsUnit.Pixel);
            using var ink=new SolidBrush(AtlasPaper);
            using var fmt=new StringFormat{LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisWord};
            var copy=Rectangle.Inflate(bounds,-6,0);
            copy.Width-=26;
            FaceText(g,Hint,face,ink,copy,fmt);
            Text(g,"×",Dismiss(bounds),px+3,AtlasSoft,true,StringAlignment.Center);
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
                Text(g,!Scanned?enabled?"No stash scan":"Stash scanning is off":Ready?"Nothing ready in this selection":Partial && Filter==CraftFilter.Almost?"Incomplete scan":"No matching recipes",
                    new(x+12,y+10,w-24,34),px+3,AtlasGold,true);
                string msg=!Scanned?Guide:Partial?"Scroll through storage and hover marked items.":Ready?"Try Almost there or show all recipes.":"Clear the active filter or change your search.";
                Text(g,msg,new(x+12,y+46,w-24,28),cap,AtlasPaper);
                Text(g,!Scanned?"Vendor estimates are still in Recipe book.":Status,new(x+12,y+76,w-24,28),cap,AtlasSoft);
                return;
            }
            if(!Planning)crafts=1;
            var q=Quote(name,crafts);
            void Value(long? amount,int a,int b,int cy,Color color,int size,bool signed=false){
                if(amount.HasValue)CardMoney(g,amount.Value,b-pad,cy,size,b-a-pad*2,StringAlignment.Far,color,signed,compact:true);
                else Text(g,"—",new(a,cy-11,b-a-pad,22),px,AtlasSoft,false,StringAlignment.Far);
            }
            bool stocked=q.Missing==0;
            bool sell=q.Advantage<0 && q.Materials>0;
            long? benefit=sell?-q.Advantage:q.Advantage;
            var tone=benefit>0?ProfitInk:benefit<0?red:AtlasPaper;
            string basis=crafts==1?"per item":$"for {crafts}";
            bool full=stocked && !Partial && q.Max>0 && q.Max<=int.MaxValue;
            var best=full && q.Max!=crafts?Maximum(name,(int)q.Max):q;
            bool profitable=best.Advantage>0;
            DashBox(g,area,profitable?Color.FromArgb(25,40,28):AtlasRail,
                profitable?Color.FromArgb(51,85,54):AtlasRule,5);
            string count=Limit(q.Max).TrimEnd('×');
            int half=area.Height/2;
            Text(g,$"You can make {count} × {name}",new(x+pad,y+2,w-2*pad,half),px,AtlasPaper,true);
            if(full){
                var part=q.Parts.First(p=>p.Have/(p.Need/crafts)==q.Max);
                long left=part.Have-q.Max*(part.Need/crafts);
                string choice=best.Advantage switch{>0=>"Total gain",<0=>"Sell instead",0=>"Same value",_=>"No estimate"};
                int end=right-pad;
                if(best.Advantage is long diff && diff!=0){
                    int cash=Math.Min(w/3,Math.Abs(diff)<100?49:Math.Abs(diff)<10000?83:128);
                    Value(Math.Abs(diff),right-cash,right,y+half+half/2,ProfitInk,cap+1,true);
                    end-=cash;
                }
                int caption=small?78:103;
                Text(g,Planning?$"{left} {part.Name} left":small?"Craft vs. sell":"Compared with selling materials",new(x+pad,y+half,end-x-pad-caption,half),cap,AtlasSoft);
                Text(g,choice,new(end-caption,y+half,caption,half),cap,AtlasPaper,true,StringAlignment.Far);
            }else{
                string note=Partial?"Partial scan · verify your stash":q.Missing==0?"Materials in stock":
                    q.Buy!=null?$"Buy {q.Missing} more for {crafts} crafts":!market?"Market off":"Not enough listed for this quantity";
                int room=q.Buy>0?Math.Min(140,w/3):0;
                Text(g,note,new(x+pad,y+half,w-2*pad-room,half),cap,AtlasSoft);
                if(room>0)Value(q.Buy,right-room,right,y+half+half/2,AtlasGold,px);
            }
            y=area.Bottom+gap;
            int a=x+w*(stocked?39:34)/100,b=x+w*(stocked?54:49)/100,c=x+w*(stocked?68:63)/100,d=x+w*(stocked?85:78)/100;
            bool simple=stocked && !Planning;
            if(simple){a=x+w*46/100;b=x+w*64/100;c=d=x+w*81/100;}
            int header=small?22:28;
            void Columns(int h){
                foreach(int edge in new[]{a,b,c,d})g.DrawLine(line,edge,y,edge,y+h-1);
            }
            void Cell(string text,int l,int r,int h,Color color,bool bold=false)=>
                Text(g,text,new(l,y,r-l-3,h),cap,color,bold,StringAlignment.Far);
            g.FillRectangle(band,x,y,w,header);
            Text(g,"Ingredient",new(x+pad,y,a-x-pad,header),cap,AtlasGold,true);
            Cell(crafts==1?small?"Each":"Per craft":$"For {crafts}",a,b,header,AtlasGold,true);
            Cell(small?"Stash":"In stash",b,c,header,AtlasGold,true);
            if(!simple)Cell(stocked?small?"Left":"Left after":small?"Short":"Missing",c,d,header,AtlasGold,true);
            Cell(stocked?small?"Max":"Can make":"Buy cost",d,right,header,AtlasGold,true);
            Columns(header);
            y+=header;
            foreach(var part in q.Parts){
                var r=new Rectangle(x,y,w,rowH);
                RecipeRow(g,r,false,hover(part.Name,r));
                Columns(rowH);
                int icon=Math.Min(36,rowH-4);
                tile(g,new(x+3,y+(rowH-icon)/2,icon,icon),part.Name);
                Text(g,part.Name,new(x+icon+6,y,a-x-icon-8,rowH),part.Name.Length>20?px-1:px,AtlasPaper);
                Cell(part.Need.ToString(),a,b,rowH,AtlasPaper);
                Cell(part.Have+(Partial?"+":""),b,c,rowH,AtlasPaper);
                if(stocked){
                    long capacity=part.Have/(part.Need/crafts);
                    if(!simple)Cell((part.Have-part.Need)+(Partial?"+":""),c,d,rowH,part.Have==part.Need?AtlasGold:ProfitInk,true);
                    Cell(Limit(capacity),d,right,rowH,capacity==q.Max?AtlasGold:AtlasPaper,capacity==q.Max);
                }else{
                    Cell(part.Short==0?"—":Partial?"?":part.Short.ToString(),c,d,rowH,part.Short>0?red:AtlasSoft);
                    if(part.Short==0 || Partial)Cell("—",d,right,rowH,AtlasSoft);
                    else if(part.Listed<part.Short)Cell(part.Listed>0?$"Only {part.Listed}":"No ask",d,right,rowH,red);
                    else Value(part.Cost,d,right,y+rowH/2,AtlasPaper,px);
                }
                y+=rowH;
            }
            if(!Planning)return;
            int h=Math.Min(56,bottom-y-4);
            y+=4;
            int first=x+w*31/100,second=x+w*63/100;
            void Card(string label,long? amount,int l,int r,bool gain=false){
                DashBox(g,new(l,y,r-l-1,h-1),gain && benefit>0?Color.FromArgb(26,42,29):band.Color,
                    gain && benefit>0?Color.FromArgb(54,91,58):AtlasRule,4);
                Text(g,label,new(l+pad,y,r-l-2*pad,h/2),cap,AtlasSoft);
                Value(amount,l,r,y+h*3/4,gain?tone:AtlasPaper,px,gain);
            }
            Card(small?"Sell inputs":"Sell materials",q.Materials,x,first-4);
            Card(!stocked?small?"Net sale":"Sale after costs":small?"Sell output":"Craft & sell",q.Output-q.Buy,first,second-4);
            string decision=q.Advantage switch{
                >0=>small?"↑ Craft":"↑ Crafting gain",<0 when sell=>small?"↑ Sell":"↑ Selling gain",<0=>"Loss",0=>"Equal",_=>"No estimate"
            };
            Card(benefit.HasValue?$"{decision} · {basis}":decision,benefit,second,right,true);
            y+=h;
            if(bottom-y<36 || Partial)return;
            var missing=q.Parts.Where(p=>stocked?p.Have/(p.Need/crafts)==q.Max:p.Short>0)
                .Select(p=>$"{(stocked?(q.Max+1)*(p.Need/crafts)-p.Have:p.Short)} × {p.Name}");
            string next=stocked?$"For {q.Max+1} crafts, add ":"To finish, add ";
            int height=Math.Min(60,bottom-y-5);
            DashBox(g,new(x,y+4,w-1,height),Color.FromArgb(53,45,33),Color.FromArgb(97,76,45));
            using var face=new Font("Segoe UI",height>=40?px:cap,FontStyle.Bold,GraphicsUnit.Pixel);
            using var ink=new SolidBrush(AtlasGold);
            using var fmt=new StringFormat{LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisWord};
            FaceText(g,next+string.Join("  ·  ",missing),face,ink,new Rectangle(x+pad,y+4,w-2*pad,height),fmt);
        }
    }
}
