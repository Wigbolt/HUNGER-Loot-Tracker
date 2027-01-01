// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

partial class Loot {
    // Use unmarked observations from each recording. The old overlay is baked
    // into the other frames, so count those separately as a negative control.
    internal static void CheckQuestFlicker(string root){
        Init();
        foreach(int n in new[]{0,1}){
            int cols=n==1?12:10;
            int baseline=0,misses=0,painted=0;
            foreach(var path in Directory.GetFiles(Path.Combine(root,"replay"+n),"*.png").Order()){
                using var raw=new Bitmap(path);
                scale=DisplayScale(raw.Size);
                using var b=NormalizeShot(raw);
                bool Correct(Bitmap source){
                    CachePixels(source);
                    ReadPanel(source,cols,out var bag);
                    return bag.valid && bag.slots.Any(e=>e.slot==2 && e.item?.name=="Dreg Head" && e.count==1) &&
                        bag.slots.Any(e=>e.slot==3 && e.item?.name=="Bone Char" && e.count==15) &&
                        (n==1 || Inspect(source).Any(t=>t.x==395 && t.y==533 && t.product?.name=="Pine Rosin" && t.qty==2));
                }
                bool oldIcon=false;
                int left=n==1?372:1383,top=n==1?228:735;
                for(int y=top;y<top+25 && !oldIcon;y++)
                    for(int x=left;x<left+22;x++){
                        var c=b.GetPixel(x,y);
                        if(c.B>175 && c.B-c.R>55 && c.G>150){oldIcon=true;break;}
                    }
                if(Correct(b)==oldIcon)throw new Exception("Unexpected original marker or slot "+path);
                if(oldIcon){misses++;continue;}
                baseline++;
                foreach(bool active in new[]{false,true}){
                    using var frame=(Bitmap)b.Clone();
                    using(var g=Graphics.FromImage(frame)){
                        int x=n==1?107:1116,y=n==1?224:731;
                        PaintMark(g,MarkBox(new(x+112,y,106,106),false),active);
                        PaintMark(g,MarkBox(new(x+224,y,106,106),false,true),active,true);
                        if(n==0)PaintMark(g,MarkBox(new(395,533,106,106),false,true),active,true);
                    }
                    if(!Correct(frame))
                        throw new Exception("Quest feedback changed a recognized slot "+path);
                    painted++;
                }
            }
            if(baseline==0 || misses==0)throw new Exception("Missing alternating observations");
            Console.WriteLine($"PASS {cols} columns, original {baseline} matches and {misses} misses, {painted} repaints");
        }
    }

    // Scope foreground checks to the fixture UI thread, leaving the desktop alone.
    [System.Runtime.InteropServices.DllImport("user32.dll",EntryPoint="GetActiveWindow")]
    static extern IntPtr FixtureActiveWindow();
    sealed partial class RecipeBook {
        public bool FixtureDesktop;
        IntPtr GetForegroundWindow()=>FixtureDesktop ? FixtureActiveWindow() : Loot.GetForegroundWindow();
    }

    internal static void CheckQuestHoverReplay(string root){
        Init();
        foreach(bool full in new[]{true,false}){
            Reading prior=null;
            int frames=0,misses=0,restored=0;
            foreach(var path in Directory.GetFiles(Path.Combine(root,full?"stone":"plate"),"*.png").Order()){
                using var raw=new Bitmap(path);
                scale=DisplayScale(raw.Size);
                using var frame=NormalizeShot(raw);
                if(scale==1 && ContainerOffset(raw.Size)==0)frame.Tag=null;
                CachePixels(frame);
                ReadPanel(frame,full?12:10,out var bag,full?(UInt128)3:5);
                prior??=bag;
                var cell=bag.slots.Single(e=>e.slot==(full?1:2));
                bool missing=cell.item==null;
                if(missing)misses++;
                var pointer=full?new Point(170,286):frames is >=5 and <=8?new Point(1306,811):new Point(1264,780);
                var confirmed=cell.item??HoveredBagIcon(frame,prior,bag,cell,pointer);
                if(confirmed?.name==(full?"Rottenstone":"Brass Plate"))restored++;
                else Console.WriteLine($"miss {path} qty={cell.count}");
                if(missing){
                    if(cell.item!=null || HoveredBagIcon(frame,prior,bag,cell,Point.Empty)!=null)
                        throw new Exception("Unverified hover "+path);
                    var old=prior.slots.Single(e=>e.slot==cell.slot);
                    var before=new Reading{valid=true,full=full,capacity=5,slots={old}};
                    var after=new Reading{valid=true,full=full,capacity=5,slots={cell}};
                    if(!ObscuredBagIcon(frame,before,after,pointer))throw new Exception("Hover hold "+path);
                    before.cachedBox=before.cachedSling=true;
                    before.slots.Add(new Entry{slot=100});
                    before.slots.Add(new Entry{slot=101});
                    if(!ObscuredBagIcon(frame,before,after,pointer))throw new Exception("Cached gear");
                    after.slingVisible=true;
                    if(ObscuredBagIcon(frame,before,after,pointer))throw new Exception("Visible gear held");
                    after.slingVisible=false;
                    after.coins[0]=1;
                    if(ObscuredBagIcon(frame,before,after,pointer))throw new Exception("Coin change held");
                    after.coins[0]=before.coins[0];
                    cell.item=prior.slots.First(e=>e.slot!=cell.slot).item;
                    if(cell.item==null || ObscuredBagIcon(frame,before,after,pointer) ||
                        HoveredBagIcon(frame,prior,bag,cell,pointer)!=null)throw new Exception("Replacement held");
                    after.slots.Clear();
                    if(ObscuredBagIcon(frame,before,after,pointer))throw new Exception("Empty cell held");
                }
                frames++;
            }
            Console.WriteLine($"full={full} frames={frames} misses={misses} verified={restored}");
            if(misses==0 || frames!=restored)throw new Exception("Incomplete hover replay");
        }
    }

    internal static void CheckInventoryHover(string dir){
        Init();
        Reading prior=null;
        bool previousMiss=false;
        int seen=0,shortRows=0,wood=0,corrected=0,misses=0;
        foreach(var path in Directory.GetFiles(dir,"f*.png").Order()){
            using var raw=new Bitmap(path);
            scale=DisplayScale(raw.Size);
            using var frame=NormalizeShot(raw);
            if(scale==1 && ContainerOffset(raw.Size)==0)frame.Tag=null;
            CachePixels(frame);
            ReadPanel(frame,12,out var bag);
            if(!bag.valid)throw new Exception(path);
            prior??=bag;
            seen++;
            if(bag.capacity<5)shortRows++;
            var bread=bag.slots.Single(e=>e.slot==1 && e.item?.name=="Fresh Baguette");
            if(!RepeatQuestCell(prior,bag,bread))throw new Exception("Bread "+path);
            var e=bag.slots.Find(e=>e.slot==4);
            if(e==null)continue;
            if(e.item?.name!="Woodchips" || !RepeatQuestCell(prior,bag,e))throw new Exception("Wood "+path);
            wood++;
            var previous=prior.slots.Single(v=>v.slot==4);
            var cursor=seen switch {
                >=6 and <=16=>new Point(519,293),
                33=>new Point(528,301),
                >=34 and <=45=>new Point(504,292),
                >=74 and <=77=>new Point(538,306),
                >=103 and <=107=>new Point(500,303),
                _=>Point.Empty
            };
            if(PointerStack(frame,e,previous,cursor)){
                if(PointerStack(frame,e,previous,Point.Empty))throw new Exception("Off-slot retry");
                e.count=previous.count;
                e.counter=StackFoot(frame,e.bounds);
                corrected++;
            }
            if(e.count>0 && e.count!=16)throw new Exception("Wrong quantity "+path);
            if(e.count<1){
                misses++;
                if(previous.count<1 || previousMiss)prior=bag;
            }
            else prior=bag;
            previousMiss=e.count<1;
        }
        if(seen!=122 || shortRows!=35 || wood!=87 || corrected==0)throw new Exception("Incomplete hover replay");
        CheckStackChange(prior.slots.Single(e=>e.slot==4));
        Console.WriteLine($"bread {seen}, truncated {shortRows}, wood {wood}, corrected {corrected}, misses {misses}");
    }

    static void CheckStackChange(Entry previous){
        using var tile=PriceTile("Woodchips",106);
        using var frame=new Bitmap(2560,1440);
        var r=previous.bounds;
        DrawPriceStack(frame,tile,r,10,255,false);
        frame.SetPixel(r.X+75,r.Y+77,Color.White);
        CachePixels(frame);
        var next=new Entry{slot=previous.slot,item=previous.item,bounds=r,count=10};
        if(RaidAmount(frame,next.item,r.X+74,r.Y+77)!=10 ||
            PointerStack(frame,next,previous,new(504,292)))throw new Exception("Real stack change 16 to 10");
        var header=new Rectangle(88,168,36,36);
        for(int row=0;row<5;row++)
            for(int uses=1;uses<=4;uses++)
                if(QuestCardBounds(new(107,224+112*row,106,106),new(0,0,2560,1440),uses,header).IntersectsWith(header))
                    throw new Exception("Quest card covers header");
    }

    internal static void CheckQuestFocus(string tmp){
        Init();
        using var host=new Form{Text="Buddy focus test",StartPosition=FormStartPosition.CenterScreen};
        host.Show();
        host.Activate();
        foreach(var close in new[]{Keys.F4,Keys.Escape,Keys.None}){
            using var shade=new BookShade();
            shade.CheckShield();
            using var panel=new QuestHelper();
            panel.Open(tmp,Screen.PrimaryScreen.Bounds);
            using var window=new RecipeBook(null,quests:panel){FixtureDesktop=true};
            shade.Show();
            window.Show(shade);
            window.Activate();
            bool focus=window.TakeFocus(host.Handle);
            if(window.CanFocusFrom(host.Handle,(nint)(-1)))throw new Exception("Unrelated window");
            if(!focus || !panel.ContainsFocus || window.ShouldDismiss ||
                panel.ClientSize!=window.ClientSize || FixtureActiveWindow()!=window.Handle)
                throw new Exception($"F4 focus or layout {focus}, {panel.ContainsFocus}, {window.ShouldDismiss}, {panel.ClientSize}, {window.ClientSize}, {Form.ActiveForm?.Text}");
            var point=panel.PointToScreen(new Point(24,24));
            if(HintAt(point)!=panel.Handle)throw new Exception("F4 click through");
            bool Key(Keys key,bool down){
                var msg=Message.Create(panel.Handle,down?0x100:0x101,(IntPtr)key,IntPtr.Zero);
                return window.PreFilterMessage(ref msg);
            }
            if(!Key(Keys.F4,false) || !window.Visible || Key(Keys.F7,true))throw new Exception("F4 opening key");
            if(close==Keys.Escape){
                using var map=QuestMap("seeing-clearly",()=>{},()=>throw new Exception("Premature map exit"));
                panel.Controls.Add(map);
                map.BringToFront();
                var escape=Message.Create(panel.Handle,0x100,(IntPtr)Keys.Escape,IntPtr.Zero);
                if(map.PreFilterMessage(ref escape) || !Key(close,true) || !window.Visible ||
                    !Key(close,false) || !window.ReturnFocus || window.Visible)
                    throw new Exception("F4 map Escape");
            }else if(close==Keys.None){
                host.Activate();
                Application.DoEvents();
                if(window.ReturnFocus || !window.IsDisposed && !window.ShouldDismiss)throw new Exception("F4 focus loss");
            }else{
                if(!Key(close,true) || !window.Visible || !Key(close,false) || !window.ReturnFocus || window.Visible)
                    throw new Exception("F4 close "+close);
            }
            host.Activate();
            Application.DoEvents();
        }
        Console.WriteLine("PASS F4 fixture focus, shield, click target, held key, Escape and focus loss");
    }

    static void CheckMarkerGeometry(){
        foreach(var h in new[]{53,71,80,89,106,127,159,212})
        foreach(bool stash in new[]{false,true})
        foreach(bool daily in new[]{false,true})
        foreach(bool wide in new[]{false,true}){
            var box=MarkBox(new(0,0,(int)Math.Round((wide?218:106)*h/106d),h),stash,daily);
            foreach(int i in Batch.Active){
                int x=(i%20)*(wide?218:106)/20+(wide?4:2),y=(i/20)*106/20+2;
                foreach(int dx in new[]{0,2})foreach(int dy in new[]{0,2})
                    if(box.Contains((int)((x+dx)*h/106d),(int)((y+dy)*h/106d)))
                        throw new Exception("A quest icon covers a classifier sample");
            }
        }
        QuestSlot a=new(new(67,275,106,106),"A"),b=new(new(179,275,106,106),"B");
        QuestSlot[] slots=[b with {Bounds=b.Bounds with {Y=276}},a];
        StabilizeStash([a,b],slots);
        if(!slots.SequenceEqual(new[]{a,b}))throw new Exception("Unstable stash positions");
        slots=[a with {Name="C"},b with {Bounds=b.Bounds with {Y=280}}];
        StabilizeStash([a,b],slots);
        if(slots[0].Name!="C" || slots[1].Bounds.Y!=280)throw new Exception("Stale stash targets");
    }
}
