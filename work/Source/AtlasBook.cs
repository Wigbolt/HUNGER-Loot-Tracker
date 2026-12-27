// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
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
            atlasBook=new AtlasBook(this);
            Controls.Add(atlasBook);
            Activated+=delegate{if(atlasBook.Visible)atlasBook.Sync();};
        }
        atlasBook.Bounds=bounds;
        if(!atlasBook.Visible)atlasBook.OpenAssistant();
        else atlasBook.Sync();
        atlasBook.Show();
        atlasBook.BringToFront();
    }

    // Only the catalogue, pricing and persisted plans are shared with the F6 overlay.
    // The launcher page never takes game focus or registers a message filter.
    sealed partial class AtlasBook:UserControl {
        readonly TextBox query=new(){BorderStyle=BorderStyle.None,ForeColor=AtlasPaper,BackColor=Color.FromArgb(21,21,20),
            PlaceholderText="Recipe or ingredient",AccessibleName="Recipe or ingredient"};
        readonly Font searchFont=new("Segoe UI",15,GraphicsUnit.Pixel);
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
        bool Wide=>Assist && Width>=905 && Height>=650;
        int ListLeft=>Wide?Math.Clamp(Width/6,155,185):0;
        int Split=>Width*(Wide?47:39)/100;
        int SearchY=>Wide && assistant.HelpVisible?122:77;
        void LayoutQuery()=>query.SetBounds(ListLeft+39,SearchY+9,Math.Max(12,Split-ListLeft-52),24);
        int Row=>Height<620?49:60;
        readonly CraftAssistant assistant;
        bool Assist=>assistant.Active && !saved;
        Rectangle AssistToggle=>Wide?new(Width-403,15,116,34):new(0,120,Assist?Split-130:Split-1,31);
        Rectangle Intro=>Wide?new(0,72,Width-1,39):new(0,155,Split-1,42);
        Rectangle RefreshBox=>Wide?new(Width-509,15,100,34):new(Split-125,120,88,31);
        Rectangle HelpBox=>Wide?new(Width-36,15,35,34):new(Split-32,120,31,31);
        Rectangle Filters=>Wide?new(ListLeft,SearchY+44,Split-ListLeft+3,102):new(0,177+(assistant.HelpVisible?46:0),Split+3,64);
        int ListY=>Wide?(assistant.Scanned?Filters.Bottom+28:SearchY+70):saved?145:Assist?Filters.Y+(assistant.Scanned?88:4):178;
        int Count=>Math.Max(1,(Height-ListY-(Assist?42:30))/Row);
        Rectangle Track=>new(Split-10,ListY,10,Count*Row);
        Rectangle Thumb{
            get{
                int h=Math.Max(30,Track.Height*Count/Math.Max(Count,rows.Length));
                return new(Track.X+2,Track.Y+(Track.Height-h)*offset/Math.Max(1,rows.Length-Count),6,h);
            }
        }
        public AtlasBook(Loot owner){
            assistant=new CraftAssistant(owner,()=>Reload(true));
            VisibleChanged+=delegate{assistant.SetVisible(Visible);};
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
                assistant.Dispose();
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
        public void OpenAssistant(){
            if(!assistant.Active)assistant.Toggle();
            assistant.ResetSort();
            assistant.Filter=CraftFilter.Ready;
            job=null;
            query.Clear();
            Open(false);
            Reload(false);
        }
        public void Open(bool wishlist){
            if(snapshot!=wishes)drafts.Clear();
            assistant.Sync();
            if(saved!=wishlist || !Visible){
                saved=wishlist;
                materials=false;
                job=null;
                query.Clear();
                Reload(false);
            }else Sync();
        }
        public void Sync(){
            assistant.Sync();
            if(snapshot!=wishes || preferences!=setup){
                drafts.Clear();
                Reload(true);
            }
        }
        void Reload(bool preserve){
            LayoutQuery();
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
            rows=Assist?assistant.Apply(results):results.ToArray();
            if(!preserve || !rows.Contains(detail) && (!Assist || back.Count==0)){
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
                else targets=needed; // ChangeWish refreshed the totals. Keep the current recipe list intact.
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
            LayoutQuery();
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
        BatchSlider CraftSlider=>new(new Rectangle(Split+25,WishY-46-BreathingRoom,Width-Split-26,32),Assist?assistant.Preset(detail):0);
        string dragRecipe;
        readonly ToolTip hints=new();
        Rectangle PlanBox=>new(Width-113,78+SearchY-77,112,25);
        bool OnSlider(Point p)=>(!Assist || assistant.Scanned && assistant.Planning) && detail!=null && detail==Plain(detail) && CraftSlider.Track.Contains(p);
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
            if(e.Y>=SearchY && e.Y<=SearchY+38 && e.X>=ListLeft && e.X<Split){query.Focus();return;}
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
                hints.SetToolTip(this,Assist && hit.rect==RefreshBox?"Start a fresh scan the next time General Storage is visible.":
                    Assist && hit.rect==HelpBox?"Choose a profession, pick an item, then set the quantity.":
                    Assist && assistant.Tip(Filters,e.Location) is string tip?tip:hit.pin!=null && hit.rect.Width==27?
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
            var available=Assist && assistant.Scanned?assistant.Apply(recipes).Select(n=>Catalog.Recipes[n].Job).ToHashSet():null;
            foreach(var category in recipes.Select(n=>Catalog.Recipes[n].Job).Distinct().OrderBy(j=>j).Prepend(null)){
                menu.Items.Add(new ToolStripMenuItem(category??"All professions",null,delegate{
                    job=category;Reload(false);
                }){ForeColor=job==category?AtlasGold:available!=null && category!=null && !available.Contains(category)?Color.Gray:AtlasPaper,Padding=new Padding(8,5,8,5)});
            }
            menu.Closed+=delegate{if(IsHandleCreated)BeginInvoke(new Action(menu.Dispose));};
            menu.Show(this,new Point(button.Left,button.Bottom));
        }
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;
            hits.Clear();
            if(Width<400 || Height<300)return;
            g.Clear(AtlasInk);
            using var rule=new Pen(AtlasRule);
            void BookText(Graphics canvas,string text,Rectangle rect,int size,Color ink,bool centered=false,bool bold=false){
                using var font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
                TextRenderer.DrawText(canvas,text,font,rect,ink,AtlasFlags|(centered?TextFormatFlags.HorizontalCenter:0));
            }
            void BookTitle(Graphics canvas,string text,Rectangle rect,int size)=>BookText(canvas,text,rect,size,AtlasPaper,bold:true);
            using var scrollInk=new SolidBrush(AtlasGold);
            int x=Split+25,w=Width-x-1,bottom=Height-29;
            bool small=w<420;
            void Button(Rectangle r,string text,Action action,bool primary=false){
                hits.Add((r,action,null));
                bool hot=r.Contains(mouse);
                bool active=r.Y==17 && (r.X==Width-316?saved:materials || job!=null);
                DashBox(g,r,primary?(hot?Color.Wheat:AtlasGold):active?Color.FromArgb(56,46,31):hot?Color.FromArgb(47,46,42):AtlasRail,
                    primary||active?AtlasGold:hot?AtlasSoft:AtlasRule);
                BookText(g,text,r,small?13:15,primary?AtlasRail:active?AtlasGold:AtlasPaper,true,true);
            }
            void Money(long? value,Rectangle bounds,bool right=true){
                if(value.HasValue)CardMoney(g,Math.Abs(value.Value),right?bounds.Right:bounds.Left,bounds.Y+bounds.Height/2,small?14:16,bounds.Width,right?StringAlignment.Far:StringAlignment.Near,compact:true);
                else DashText(g,"Unknown",bounds,13,AtlasSoft,false,false,right);
            }
            if(Wide){
                BookTitle(g,"Crafting Assistant",new(0,0,320,40),26);
                BookText(g,"See what you can make from your stash.",new(0,38,320,23),13,AtlasSoft);
                if(back.Count>0)Button(new(Width-630,15,73,34),"‹ Back",()=>{detail=back.Pop();usageOffset=0;Invalidate();});
                else BookText(g,assistant.Updated,new(Width-715,15,161,34),12,AtlasSoft,centered:true);
                Button(new(Width-281,15,124,34),"☆ Wishlist "+wishes.Count,()=>Open(true));
                Button(new(Width-151,15,109,34),"Materials "+targets.Count,()=>{Open(true);materials=true;Reload(false);});
                g.DrawLine(rule,0,64,Width,64);
                int top=SearchY;
                var professions=recipes.Select(n=>Catalog.Recipes[n].Job).Distinct().OrderBy(j=>j).ToArray();
                var counts=assistant.Apply(recipes).GroupBy(n=>Catalog.Recipes[n].Job).ToDictionary(j=>j.Key,j=>j.Count());
                int jobHeight=Math.Min(42,(Height-top-115)/Math.Max(1,professions.Length));
                void Profession(string label,int count,int y,string key){
                    var rect=new Rectangle(0,y,ListLeft-15,jobHeight);
                    bool chosen=key==job && (key!=null || assistant.Filter==CraftFilter.All);
                    RecipeRow(g,rect,chosen,rect.Contains(mouse));
                    var ink=chosen?AtlasGold:count>0?AtlasPaper:Color.Gray;
                    BookText(g,label,new(8,y,rect.Width-41,jobHeight),13,ink,bold:true);
                    BookText(g,count.ToString(),new(rect.Right-35,y,35,jobHeight),12,ink,true);
                    hits.Add((rect,()=>{
                        job=key;
                        if(key==null){assistant.Filter=CraftFilter.All;assistant.ResetSort();}
                        query.Clear();Reload(false);
                    },null));
                }
                Profession("All recipes",recipes.Length,top,null);
                BookText(g,"PROFESSIONS",new(5,top+jobHeight+5,ListLeft-15,30),11,AtlasGold,true,true);
                for(int i=0;i<professions.Length;i++){
                    string j=professions[i];
                    Profession(j,counts.GetValueOrDefault(j),top+jobHeight*(i+1)+36,j);
                }
                g.DrawLine(rule,ListLeft-8,top,ListLeft-8,Height-48);
                g.DrawLine(rule,Split+9,top,Split+9,Height-48);
            }else{
                BookTitle(g,saved?"My wishlist":Assist?"Crafting Assistant":"Recipe book",new(0,7,Width-(back.Count>0?405:320),56),small?Assist && back.Count>0?18:23:29);
                Button(new(Width-316,17,133,34),saved?"‹   Back":"☆  Wishlist",()=>Open(!saved));
                var category=new Rectangle(Width-173,17,172,34);
                if(!saved)Button(category,(job??"All professions")+"   ▾",()=>Jobs(category));
                else Button(category,materials?"View wishlist":"Materials   "+targets.Count,()=>{
                    materials=!materials;query.Clear();Reload(false);
                });
                if(back.Count>0)Button(new(Width-402,17,76,34),"‹   Back",()=>{
                    detail=back.Pop();usageOffset=0;Invalidate();
                });
                g.DrawLine(rule,0,66,Width,66);
            }
            DashBox(g,new(ListLeft,SearchY,Split-ListLeft,38),query.BackColor,query.Focused?AtlasGold:AtlasRule);
            using(var glass=new Pen(AtlasSoft,1.6f)){
                g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.DrawEllipse(glass,ListLeft+12,SearchY+11,12,12);
                g.DrawLine(glass,ListLeft+22,SearchY+21,ListLeft+28,SearchY+27);
            }
            if(!saved){
                assistant.Controls(g,AssistToggle,Filters,Split<260?11:13);
                hits.Add((AssistToggle,()=>{
                    assistant.Toggle();
                    Reload(false);
                },null));
                if(Assist){
                    Button(HelpBox,"?",()=>{assistant.Help(Wide && assistant.HelpVisible);LayoutQuery();ScrollList(offset);});
                    if(assistant.HelpVisible)hits.Add((CraftAssistant.Dismiss(Intro),()=>{assistant.Help(true);LayoutQuery();ScrollList(offset);},null));
                    if(assistant.CanRefresh)Button(RefreshBox,"Rescan",assistant.RequestScan);
                    else BookText(g,setup.MyStash?"Pending":"Scan off",RefreshBox,12,AtlasSoft,true);
                    assistant.Explain(g,Intro,Split<270?11:13);
                    if(assistant.Scanned)
                        BookText(g,assistant.Status,new(0,Height-40,Split,36),Split<300?10:12,assistant.Estimated?AtlasGold:AtlasSoft);
                }
                if(Assist && assistant.Scanned)for(int i=0;i<4;i++){
                    int index=i;
                    hits.Add((CraftAssistant.Chip(Filters,i),()=>{assistant.Choose(index);Reload(false);},null));
                }
                if(Wide && assistant.Scanned){
                    var sort=new Rectangle(Split-139,ListY-28,137,28);
                    BookText(g,assistant.Results(rows.Length),new(ListLeft,ListY-28,sort.Left-ListLeft,28),12,AtlasSoft);
                    BookText(g,"Sort by "+assistant.SortLabel+" ↕",sort,12,AtlasGold,true);
                    hits.Add((sort,()=>{assistant.SortNext();Reload(false);},null));
                }else if(!Wide){
                    string title=Assist?$"{rows.Length} {(rows.Length==1?"result":"results")}":(job??"All recipes")+"  ·  "+rows.Length;
                    bool reset=Assist && assistant.Scanned && assistant.Filter!=CraftFilter.All;
                    BookText(g,title,new(0,ListY-26,Split-(reset?66:0),26),Split<270?11:13,AtlasGold);
                    if(reset){
                        var clear=new Rectangle(Split-66,ListY-26,63,26);
                        BookText(g,"Show all",clear,12,clear.Contains(mouse)?AtlasGold:AtlasPaper,true,true);
                        hits.Add((clear,()=>{assistant.Filter=CraftFilter.All;job=null;query.Clear();Reload(false);},null));
                    }
                }
            }else BookText(g,(materials?"Materials":saved?"Saved":job??"All recipes")+"   ·   "+rows.Length+(materials?"":" / "+recipes.Length),new(0,116,Split,28),14,AtlasGold);
            for(int i=offset;i<Math.Min(offset+Count,rows.Length);i++){
                string key=rows[i],item=Plain(key);
                int y=ListY+(i-offset)*Row;
                var area=new Rectangle(ListLeft,y,Split-ListLeft-12,Row);
                hits.Add((area,()=>SelectItem(key),key));
                RecipeRow(g,area,key==detail,area.Contains(mouse));
                var tile=new Rectangle(ListLeft+9,y+7,Row-14,Row-14);
                Tile(g,tile,item);
                int start=tile.Right+9;
                bool ready=Assist && assistant.Ready;
                bool tight=ready && area.Width<275;
                int badge=ready?(tight?73:area.Width<315?77:91):0;
                if(ready)assistant.DrawLimit(g,item,new(area.Right-27-badge,tight?y+Row-24:y+8,badge-4,tight?21:Row-16),key==detail);
                BookText(g,item,new(start,y+3,area.Right-start-28-(tight?0:badge),Row/2),tight || ready && area.Width<335?12:small?13:15,key==detail?AtlasGold:AtlasPaper,bold:true);
                string hint=key==item?Catalog.Recipes[key].Job+" · Lv. "+Catalog.Recipes[key].Level:
                    materials?"Target × "+targets[item]:"Material";
                if(ready && tight && area.Width<270)hint="Lv. "+Catalog.Recipes[key].Level;
                if(Assist && !ready)hint=assistant.RowHint(item)??hint;
                DashText(g,hint,new(start,y+Row/2,area.Right-start-24-badge,Row/2-3),small || tight || ready && area.Width<335?11:13,AtlasSoft);
                var star=new Rectangle(area.Right-27,y,27,Row);
                hits.Insert(hits.Count-1,(star,()=>Wish(key,false),key));
                WishStar(g,area.Right-14,y+Row/2,8,wishes.ContainsKey(key));
            }
            if(rows.Length>Count){g.FillRectangle(Brushes.DimGray,Track.X+4,Track.Y,2,Track.Height);g.FillRectangle(scrollInk,Thumb);}
            bool failed=saveFailed || wishReadError;
            if(failed || materials)DashText(g,failed?"Could not save your wishlist. Check local files.":"Wishlist totals exclude owned items",
                new(0,bottom,Width,28),13,failed?Color.LightSalmon:AtlasSoft);
            int shift=SearchY-77;
            if(Assist && (!assistant.Scanned || detail==null)){
                assistant.Draw(g,null,1,new(x,80+shift,w,60),0,0,WishY,Tile,null);
                return;
            }
            if(detail==null){
                BookTitle(g,query.TextLength>0?"No matches":saved?"Nothing saved here yet":"No recipes",new(x,100,w,45),23);
                DashText(g,query.TextLength>0?"Try another recipe or ingredient.":saved?"Right-click an item in the recipe book.":"Check your profession settings.",
                    new(x,145,w,35),14,AtlasSoft);
                if(saved && query.TextLength==0)Button(new(x,200,170,39),"Browse crafts",()=>Open(false),true);
                return;
            }
            string name=Plain(detail);
            bool pin=name!=detail;
            Tile(g,new(x,79+shift,56,56),name);
            bool craftable=pin && recipes.Contains(name);
            if(craftable)hits.Add((new(x,79+shift,w,56),()=>SelectItem(name,true),name));
            string type=pin?(craftable?"Material   ·   View recipe  ›":"Material"):Catalog.Recipes[name].Job+"   ·   Lv. "+Catalog.Recipes[name].Level;
            BookText(g,type,new(x+69,78+shift,w-70-(pin?0:small?111:148),22),13,AtlasGold);
            int unitWidth=pin?0:small?0:148;
            BookTitle(g,name,new(x+69,100+shift,w-70-unitWidth,37),small?18:22);
            if(!pin && Assist)Button(PlanBox,assistant.PlanLabel,()=>{assistant.Planning=!assistant.Planning;Invalidate();});
            else if(!pin && small){
                Money(ValueOf(name),new(x+w-106,77,106,23));
            }else if(!pin){
                DashText(g,Assist?"Vendor each":"Sell value each",new(x+w-unitWidth,78+shift,unitWidth,22),13,AtlasSoft,false,false,true);
                Money(ValueOf(name),new(x+w-unitWidth,100+shift,unitWidth,35));
            }
            var old=wishes.GetValueOrDefault(detail);
            var plan=drafts.GetValueOrDefault(detail)??old??new Plan();
            bool editing=!pin && old!=null && old!=plan;
            string action=pin?(old==null?"Add material to wishlist":"Remove material from wishlist"):CraftAction(old,plan);
            bool overview=Assist && !pin && !assistant.Planning;
            if(!overview)Button(new(x,WishY,editing?w*3/5-6:w,39),action,()=>Wish(detail,true),old==null);
            if(!overview && editing)Button(new(x+w*3/5,WishY,w-w*3/5,39),"Remove",()=>Wish(detail,false));
            if(pin){
                BookText(g,"Sell value each",new(x,146+shift+BreathingRoom/2,w/2,32),14,AtlasSoft);
                Money(ValueOf(name),new(x+w/2,146+shift+BreathingRoom/2,w/2,32));
                var uses=recipes.Where(n=>Catalog.Recipes[n].Parts.ContainsKey(name)).ToArray();
                int usageTop=220+shift+BreathingRoom;
                int count=Math.Max(1,(WishY-usageTop-14)/50);
                usageOffset=Math.Min(usageOffset,Math.Max(0,uses.Length-count));
                BookText(g,"Used in   ·   "+uses.Length,new(x,usageTop-39,w-100,34),15,AtlasGold);
                if(usageOffset>0)Button(new(x+w-82,usageTop-39,36,32),"‹",()=>{usageOffset=Math.Max(0,usageOffset-count);Invalidate();});
                if(usageOffset+count<uses.Length)Button(new(x+w-40,usageTop-39,36,32),"›",()=>{usageOffset+=count;Invalidate();});
                int top=usageTop;
                foreach(string item in uses.Skip(usageOffset).Take(count)){
                    var area=new Rectangle(x,top,w,50);
                    hits.Add((area,()=>SelectItem(item,true),item));
                    RecipeRow(g,area,false,area.Contains(mouse));
                    Tile(g,new(x+4,top+5,40,40),item);
                    BookText(g,item,new(x+53,top,w-130,50),14,AtlasPaper,bold:true);
                    BookText(g,"× "+Catalog.Recipes[item].Parts[name]+"   ›",new(x+w-75,top,75,50),14,AtlasGold,true);
                    top+=50;
                }
                return;
            }
            var batch=CraftSlider;
            int by=batch.Bounds.Y;
            if(!overview){
                BookText(g,"Wishlist saves your plan. Your stash stays unchanged.",new(x,WishY+42,w,25),small?11:12,AtlasSoft,true);
                BookText(g,"Quantity",new(x,by,65,32),13,AtlasSoft);
                Button(batch.Minus,"−",()=>SetCrafts(name,plan.Crafts-1));
                batch.Draw(g,plan.Crafts);
                BookText(g,plan.Crafts.ToString(),new(batch.Track.Right,by,54,32),16,AtlasGold,true);
                Button(batch.Plus,"+",()=>SetCrafts(name,plan.Crafts+1));
                Button(batch.Max,batch.Label,()=>SetCrafts(name,batch.Preset));
            }
            int gap=BreathingRoom,gainTop=148+shift+gap*2/3,bar=(w<460?54:62)+gap;
            int tableGap=6+gap/2;
            int tableY=gainTop+bar+tableGap+(w<460?22:28);
            int available=by-tableY-10-gap;
            int dataRows=Catalog.Recipes[name].Parts.Count+1;
            int rowH=Math.Min(76,Math.Max(available/(dataRows+1),(available-34)/dataRows));
            if(!Assist && gap>=10)g.DrawLine(rule,x,by-gap,x+w,by-gap);
            bool HoverPart(string item,Rectangle area){
                hits.Add((area,()=>SelectItem(recipes.Contains(item)?item:Pin+item,true),Pin+item));
                return area.Contains(mouse);
            }
            var panel=new Rectangle(x,gainTop,w,bar);
            if(Assist){
                int height=overview?Math.Clamp((by-tableY-10)/(dataRows-1),18,64):Math.Clamp((by-tableY-(by-tableY>=230?108:49))/(dataRows-1),18,58);
                assistant.Draw(g,name,plan.Crafts,panel,tableGap,height,overview?WishY:by-5,Tile,HoverPart);
            }else PaintEstimate(g,name,plan,panel,tableGap,Math.Max(16,rowH),recipes.Contains,HoverPart,Tile);
        }
    }
}
