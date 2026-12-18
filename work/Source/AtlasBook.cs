// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

partial class Loot {
    AtlasBook atlasBook;
    void LayoutAtlasBook(Rectangle bounds,int page){
        if(page!=2){
            if(atlasBook!=null)atlasBook.Hide();
            return;
        }
        if(atlasBook==null){
            atlasBook=new AtlasBook();
            Controls.Add(atlasBook);
            Activated+=delegate{if(atlasBook.Visible)atlasBook.Sync();};
        }
        atlasBook.Bounds=bounds;
        if(!atlasBook.Visible)atlasBook.Open(false);
        else atlasBook.Sync();
        atlasBook.Show();
        atlasBook.BringToFront();
    }

    // Only the catalogue, pricing and persisted plans are shared with the F6 overlay.
    // The launcher page never takes game focus or registers a message filter.
    sealed partial class AtlasBook:UserControl {
        readonly TextBox query=new(){BorderStyle=BorderStyle.None,ForeColor=AtlasPaper,BackColor=Color.FromArgb(21,21,20),
            PlaceholderText="Recipe or ingredient",AccessibleName="Recipe or ingredient"};
        readonly Font searchFont=new("Georgia",15,GraphicsUnit.Pixel);
        readonly Dictionary<(string,int),Bitmap> tiles=new();
        readonly List<(Rectangle rect,Action open,string pin)> hits=new();
        readonly Stack<string> back=new();
        readonly Dictionary<string,Plan> drafts=new();
        Dictionary<string,Plan> snapshot;
        SetupOptions preferences;
        Dictionary<string,int> targets=new();
        string[] recipes=Array.Empty<string>(),rows=Array.Empty<string>();
        string job,detail;
        bool saved,materials,saveFailed;
        int offset,usageOffset,grab=-1;
        Point mouse=new(-1,-1);
        int Split=>Width*39/100;
        int Row=>Height<620?49:60;
        const int ListY=145;
        int Count=>Math.Max(1,(Height-ListY-30)/Row);
        Rectangle Track=>new(Split-10,ListY,10,Count*Row);
        Rectangle Thumb{
            get{
                int h=Math.Max(30,Track.Height*Count/Math.Max(Count,rows.Length));
                return new(Track.X+2,Track.Y+(Track.Height-h)*offset/Math.Max(1,rows.Length-Count),6,h);
            }
        }
        public AtlasBook(){
            DoubleBuffered=true;
            ResizeRedraw=true;
            BackColor=AtlasInk;
            query.Font=searchFont;
            query.TextChanged+=delegate{Reload(false);};
            query.GotFocus+=(_,e)=>Invalidate();
            query.LostFocus+=(_,e)=>Invalidate();
            Controls.Add(query);
        }
        protected override void Dispose(bool disposing){
            if(disposing){
                hints.Dispose();
                searchFont.Dispose();
                ClearTiles();
            }
            base.Dispose(disposing);
        }
        void ClearTiles(){
            foreach(var tile in tiles.Values)tile.Dispose();
            tiles.Clear();
        }
        void Tile(Graphics g,Rectangle bounds,string name){
            var key=(name,bounds.Width);
            if(!tiles.TryGetValue(key,out var icon)){
                if(tiles.Count>=128)ClearTiles();
                icon=tiles[key]=new Bitmap(bounds.Width,bounds.Width);
                using var canvas=Graphics.FromImage(icon);
                PriceLayer.Tile(canvas,new(0,0,bounds.Width,bounds.Width),name);
            }
            g.DrawImageUnscaled(icon,bounds.Location);
        }
        public void Open(bool wishlist){
            if(snapshot!=wishes)drafts.Clear();
            if(saved!=wishlist || !Visible){
                saved=wishlist;
                materials=false;
                job=null;
                query.Clear();
                Reload(false);
            }else Sync();
        }
        public void Sync(){
            if(snapshot!=wishes || preferences!=setup){
                drafts.Clear();
                Reload(true);
            }
        }
        void Reload(bool preserve){
            snapshot=wishes;
            preferences=setup;
            targets=MaterialTargets();
            recipes=Catalog.Recipes.Where(p=>!setup.Hidden.Contains(p.Value.Job))
                .OrderBy(p=>p.Value.Level).ThenBy(p=>p.Key,StringComparer.OrdinalIgnoreCase).Select(p=>p.Key).ToArray();
            if(!recipes.Any(n=>Catalog.Recipes[n].Job==job))job=null;
            string q=query.Text.Trim();
            bool Match(string name)=>name.Contains(q,StringComparison.OrdinalIgnoreCase);
            var results=recipes.Where(n=>(job==null || Catalog.Recipes[n].Job==job) &&
                (!saved || wishes.ContainsKey(n)) && (Match(n) || Catalog.Recipes[n].Parts.Keys.Any(Match)));
            if(materials)results=targets.Keys.Where(Match).OrderBy(n=>n).Select(n=>Pin+n);
            else if(saved)results=results.Concat(wishes.Keys.Where(n=>n.StartsWith(Pin) && Match(Plain(n))).OrderBy(Plain));
            rows=results.ToArray();
            if(!preserve || !rows.Contains(detail)){
                offset=0;
                SelectItem(rows.FirstOrDefault());
            }
            ScrollList(offset);
        }
        void SelectItem(string key,bool follow=false){
            if(follow && detail!=null)back.Push(detail);
            else back.Clear();
            detail=key;
            usageOffset=0;
            Invalidate();
        }
        void Wish(string key,bool button){
            var old=wishes.GetValueOrDefault(key);
            var plan=key.StartsWith(Pin)?new Plan():drafts.GetValueOrDefault(key)??old??new Plan();
            saveFailed=!ChangeWish(WishlistPath,key,old==null || (button && old!=plan)?plan:null);
            if(!saveFailed){
                snapshot=wishes;
                drafts.Remove(key);
                if(saved)Reload(true);
            }
            Invalidate();
        }
        void ScrollList(int n){
            offset=Math.Clamp(n,0,Math.Max(0,rows.Length-Count));
            Invalidate();
        }
        protected override void OnResize(EventArgs e){
            base.OnResize(e);
            if(query==null)return;
            query.SetBounds(39,86,Math.Max(12,Split-52),24);
            ScrollList(offset);
        }
        protected override bool ProcessCmdKey(ref Message msg,Keys key){
            int delta=key switch{Keys.Up=>-1,Keys.Down=>1,Keys.PageUp=>-Count,Keys.PageDown=>Count,_=>0};
            if(delta==0 || rows.Length==0)return base.ProcessCmdKey(ref msg,key);
            int i=Math.Clamp(Array.IndexOf(rows,detail)+delta,0,rows.Length-1);
            SelectItem(rows[i]);
            ScrollList(Math.Clamp(offset,i-Count+1,i));
            return true;
        }
        protected override void OnMouseWheel(MouseEventArgs e)=>ScrollList(offset-Math.Sign(e.Delta)*2);
        // Reserve the footer and action area first, then share remaining space with the table.
        int BreathingRoom=>Math.Clamp((Height-526)/12,0,22);
        int WishY=>Height-29-55-BreathingRoom;
        BatchSlider CraftSlider=>new(new Rectangle(Split+25,WishY-46-BreathingRoom,Width-Split-26,32));
        string dragRecipe;
        readonly ToolTip hints=new();
        bool OnSlider(Point p)=>detail!=null && detail==Plain(detail) && CraftSlider.Track.Contains(p);
        void SetCrafts(string name,int value){
            int crafts=Math.Clamp(value,1,999);
            if(drafts.TryGetValue(name,out var old) && old.Crafts==crafts)return;
            drafts[name]=new Plan(crafts);
            Invalidate();
        }
        protected override void OnMouseDown(MouseEventArgs e){
            if(e.Button!=MouseButtons.Left)return;
            if(OnSlider(e.Location)){
                dragRecipe=detail;
                Capture=true;
                SetCrafts(dragRecipe,CraftSlider.At(e.X));
                return;
            }
            if(e.Y>=77 && e.Y<=115 && e.X<Split){query.Focus();return;}
            if(rows.Length<=Count || !Track.Contains(e.Location))return;
            if(Thumb.Contains(e.Location)){grab=e.Y-Thumb.Y;Capture=true;}
            else ScrollList(offset+(e.Y<Thumb.Y?-Count:Count));
        }
        protected override void OnMouseCaptureChanged(EventArgs e){
            if(!Capture){grab=-1;dragRecipe=null;}
            base.OnMouseCaptureChanged(e);
        }
        protected override void OnMouseMove(MouseEventArgs e){
            if(dragRecipe!=null){
                SetCrafts(dragRecipe,CraftSlider.At(e.X));
                return;
            }
            if(grab>=0 && rows.Length>Count){
                ScrollList((int)Math.Round((e.Y-grab-Track.Y)*(double)(rows.Length-Count)/(Track.Height-Thumb.Height)));
                return;
            }
            var hit=hits.Find(h=>h.rect.Contains(e.Location));
            Cursor=OnSlider(e.Location) || hit.open!=null || (rows.Length>Count && Track.Contains(e.Location))?Cursors.Hand:Cursors.Default;
            if(hit.rect!=hits.Find(h=>h.rect.Contains(mouse)).rect){
                hints.SetToolTip(this,hit.pin!=null && hit.rect.Width==27?
                    (wishes.ContainsKey(hit.pin)?"Remove from wishlist":"Add to wishlist"):
                    saved && !materials && hit.rect.Top==17 && hit.rect.Right==Width?
                    "Combined ingredients for your wishlist. Owned items are not deducted.":null);
                Invalidate();
            }
            mouse=e.Location;
        }
        protected override void OnMouseLeave(EventArgs e){mouse=new(-1,-1);Invalidate();base.OnMouseLeave(e);}
        protected override void OnMouseClick(MouseEventArgs e){
            if(dragRecipe!=null)return;
            var hit=hits.Find(h=>h.rect.Contains(e.Location));
            if(e.Button==MouseButtons.Left)hit.open?.Invoke();
            if(e.Button==MouseButtons.Right && hit.pin!=null)Wish(hit.pin,false);
        }
        void Jobs(Rectangle button){
            var menu=QuickMenu();
            foreach(var category in recipes.Select(n=>Catalog.Recipes[n].Job).Distinct().OrderBy(j=>j).Prepend(null)){
                menu.Items.Add(new ToolStripMenuItem(category??"All professions",null,delegate{
                    job=category;Reload(false);
                }){ForeColor=job==category?BookAccent:AtlasPaper,Padding=new Padding(8,5,8,5)});
            }
            menu.Closed+=delegate{if(IsHandleCreated)BeginInvoke(new Action(menu.Dispose));};
            menu.Show(this,new Point(button.Left,button.Bottom));
        }
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;
            hits.Clear();
            if(Width<400 || Height<300)return;
            int inset=Parent is Loot owner?owner.AtlasMargin:0;
            CompendiumSurface(g,new(-inset,0,Width+2*inset,Height),false);
            using var rule=new Pen(BookRule);
            void BookText(Graphics canvas,string text,Rectangle rect,int size,Color ink,bool centered=false){
                using var font=new Font(text.Any(char.IsDigit)?"Segoe UI":"Georgia",size,GraphicsUnit.Pixel);
                TextRenderer.DrawText(canvas,text,font,rect,ink,AtlasFlags|(centered?TextFormatFlags.HorizontalCenter:0));
            }
            void BookTitle(Graphics canvas,string text,Rectangle rect,int size)=>BookText(canvas,text,rect,size,AtlasPaper);
            using var hover=new SolidBrush(Color.FromArgb(49,48,44));
            using var scrollInk=new SolidBrush(AtlasSoft);
            int x=Split+25,w=Width-x-1,bottom=Height-29;
            bool small=w<420;
            void Button(Rectangle r,string text,Action action,bool primary=false){
                hits.Add((r,action,null));
                bool hot=r.Contains(mouse);
                if(r.Y==17)BookNavigation(g,r,hot);
                else DashBox(g,r,primary?(hot?Color.Wheat:BookAccent):hot?Color.FromArgb(55,53,49):AtlasRail,
                    primary||hot?BookAccent:Color.FromArgb(78,75,68));
                BookText(g,text,r,small?13:15,primary?AtlasRail:AtlasPaper,true);
            }
            void Money(long? value,Rectangle bounds,bool right=true){
                if(value.HasValue)CardMoney(g,Math.Abs(value.Value),right?bounds.Right:bounds.Left,bounds.Y+bounds.Height/2,small?14:16,bounds.Width,right?StringAlignment.Far:StringAlignment.Near,coinFirst:true);
                else DashText(g,"Unknown",bounds,13,AtlasSoft,false,false,right);
            }
            BookTitle(g,saved?"My wishlist":"Recipe book",new(0,7,Width-405,56),small?24:32);
            Button(new(Width-316,17,133,34),saved?"Recipe book":"My wishlist",()=>Open(!saved));
            var category=new Rectangle(Width-173,17,172,34);
            if(!saved)Button(category,(job??"All professions")+"   ▾",()=>Jobs(category));
            else Button(category,materials?"View wishlist":"Materials   "+targets.Count,()=>{
                materials=!materials;query.Clear();Reload(false);
            });
            if(back.Count>0)Button(new(Width-402,17,76,34),"‹   Back",()=>{
                detail=back.Pop();usageOffset=0;Invalidate();
            });
            g.DrawLine(rule,0,66,Width,66);
            DashBox(g,new(0,77,Split,38),query.BackColor,query.Focused?BookAccent:BookRule);
            using(var glass=new Pen(AtlasSoft,1.6f)){
                g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.DrawEllipse(glass,12,88,12,12);
                g.DrawLine(glass,22,98,28,104);
            }
            BookText(g,(materials?"Materials":saved?"Saved":job??"All recipes")+"   ·   "+rows.Length+(materials?"":" / "+recipes.Length),new(0,116,Split,28),14,BookAccent);
            g.DrawLine(rule,x-13,78,x-13,bottom);
            for(int i=offset;i<Math.Min(offset+Count,rows.Length);i++){
                string key=rows[i],item=Plain(key);
                int y=ListY+(i-offset)*Row;
                var area=new Rectangle(0,y,Split-12,Row);
                hits.Add((area,()=>SelectItem(key),key));
                if(key==detail || area.Contains(mouse))BookHighlight(g,area,key==detail);
                var tile=new Rectangle(9,y+7,Row-14,Row-14);
                Tile(g,tile,item);
                int start=tile.Right+9;
                BookText(g,item,new(start,y+3,area.Width-start-28,Row/2),small?13:15,key==detail?BookAccent:AtlasPaper);
                string hint=key==item?Catalog.Recipes[key].Job+" · Lv. "+Catalog.Recipes[key].Level:
                    materials?"Target × "+targets[item]:"Material";
                DashText(g,hint,new(start,y+Row/2,area.Width-start-24,Row/2-3),13,AtlasSoft);
                var star=new Rectangle(area.Right-27,y,27,Row);
                hits.Insert(hits.Count-1,(star,()=>Wish(key,false),key));
                WishStar(g,area.Right-14,y+Row/2,8,wishes.ContainsKey(key));
                g.DrawLine(rule,0,area.Bottom-1,area.Right,area.Bottom-1);
            }
            if(rows.Length>Count){g.FillRectangle(Brushes.DimGray,Track.X+4,Track.Y,2,Track.Height);g.FillRectangle(scrollInk,Thumb);}
            bool failed=saveFailed || wishReadError;
            if(failed || materials)DashText(g,failed?"Could not save your wishlist. Check local files.":"Wishlist totals exclude owned items",
                new(0,bottom,Width,28),13,failed?Color.LightSalmon:AtlasSoft);
            if(detail==null){
                BookTitle(g,query.TextLength>0?"No matches":saved?"Nothing saved here yet":"No recipes",new(x,100,w,45),23);
                DashText(g,query.TextLength>0?"Try another recipe or ingredient.":saved?"Right-click an item in the recipe book.":"Check your profession settings.",
                    new(x,145,w,35),14,AtlasSoft);
                if(saved && query.TextLength==0)Button(new(x,200,170,39),"Browse recipes",()=>Open(false),true);
                return;
            }
            string name=Plain(detail);
            bool pin=name!=detail;
            Tile(g,new(x,79,56,56),name);
            bool craftable=pin && recipes.Contains(name);
            if(craftable)hits.Add((new(x,79,w,56),()=>SelectItem(name,true),name));
            string type=pin?(craftable?"Material   ·   View recipe  ›":"Material"):Catalog.Recipes[name].Job+"   ·   Lv. "+Catalog.Recipes[name].Level;
            BookText(g,type.ToUpperInvariant(),new(x+69,78,w-70-(pin?0:small?111:148),22),13,BookAccent);
            int unitWidth=pin?0:small?0:148;
            BookTitle(g,name,new(x+69,100,w-70-unitWidth,37),small?18:22);
            if(!pin && small){
                Money(ValueOf(name),new(x+w-106,77,106,23));
            }else if(!pin){
                DashText(g,"Sell value each",new(x+w-unitWidth,78,unitWidth,22),13,AtlasSoft,false,false,true);
                Money(ValueOf(name),new(x+w-unitWidth,100,unitWidth,35));
            }
            var old=wishes.GetValueOrDefault(detail);
            var plan=drafts.GetValueOrDefault(detail)??old??new Plan();
            bool editing=!pin && old!=null && old!=plan;
            string action=pin?(old==null?"Add material to wishlist":"Remove material from wishlist"):CraftAction(old,plan);
            Button(new(x,WishY,editing?w*3/5-6:w,39),action,()=>Wish(detail,true),old==null);
            if(editing)Button(new(x+w*3/5,WishY,w-w*3/5,39),"Remove",()=>Wish(detail,false));
            if(pin){
                BookText(g,"Sell value each",new(x,146+BreathingRoom/2,w/2,32),14,AtlasSoft);
                Money(ValueOf(name),new(x+w/2,146+BreathingRoom/2,w/2,32));
                var uses=recipes.Where(n=>Catalog.Recipes[n].Parts.ContainsKey(name)).ToArray();
                int usageTop=220+BreathingRoom;
                int count=Math.Max(1,(WishY-usageTop-14)/50);
                usageOffset=Math.Min(usageOffset,Math.Max(0,uses.Length-count));
                BookText(g,"Used in   ·   "+uses.Length,new(x,usageTop-39,w-100,34),15,BookAccent);
                if(usageOffset>0)Button(new(x+w-82,usageTop-39,36,32),"‹",()=>{usageOffset=Math.Max(0,usageOffset-count);Invalidate();});
                if(usageOffset+count<uses.Length)Button(new(x+w-40,usageTop-39,36,32),"›",()=>{usageOffset+=count;Invalidate();});
                int top=usageTop;
                foreach(string item in uses.Skip(usageOffset).Take(count)){
                    var area=new Rectangle(x,top,w,50);
                    hits.Add((area,()=>SelectItem(item,true),item));
                    if(area.Contains(mouse))g.FillRectangle(hover,area);
                    Tile(g,new(x+4,top+5,40,40),item);
                    BookText(g,item,new(x+53,top,w-130,50),14,AtlasPaper);
                    BookText(g,"× "+Catalog.Recipes[item].Parts[name]+"   ›",new(x+w-75,top,75,50),14,BookAccent,true);
                    top+=50;
                }
                return;
            }
            var batch=CraftSlider;
            int by=batch.Bounds.Y;
            BookText(g,"Vendor estimate · Assumes 1 item per craft",new(x,WishY+42,w,25),12,AtlasSoft,true);
            BookText(g,"Crafts",new(x,by,65,32),15,AtlasSoft);
            Button(batch.Minus,"−",()=>SetCrafts(name,plan.Crafts-1));
            batch.Draw(g,plan.Crafts);
            BookText(g,plan.Crafts.ToString(),new(batch.Track.Right,by,54,32),16,BookAccent,true);
            Button(batch.Plus,"+",()=>SetCrafts(name,plan.Crafts+1));
            Button(batch.Max,"Max 50",()=>SetCrafts(name,50));
            int gap=BreathingRoom,gainTop=148+gap*2/3,bar=(w<460?54:62)+gap;
            int tableGap=6+gap/2;
            int tableY=gainTop+bar+tableGap+(w<460?22:28);
            int available=by-tableY-10-gap;
            int dataRows=Catalog.Recipes[name].Parts.Count+1;
            int rowH=Math.Min(76,Math.Max(available/(dataRows+1),(available-34)/dataRows));
            if(gap>=10)g.DrawLine(rule,x,by-gap,x+w,by-gap);
            PaintEstimate(g,name,plan,new(x,gainTop,w,bar),tableGap,Math.Max(16,rowH),recipes.Contains,(item,area)=>{
                hits.Add((area,()=>SelectItem(recipes.Contains(item)?item:Pin+item,true),Pin+item));
                return area.Contains(mouse);
            },Tile);
        }
    }
}
