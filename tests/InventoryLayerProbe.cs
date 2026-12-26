// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
class InventoryLayerChecks
{
    [STAThread] static void Main(string[] args)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Loot.CheckInventoryLayer(args);
    }
}
partial class Loot
{
    [DllImport("dwmapi.dll")] static extern int DwmFlush();
    [DllImport("user32.dll")] static extern bool GetWindowDisplayAffinity(IntPtr window,out uint flag);
    static void CheckPriceAnchors(InventoryLayer layer,Bitmap frame){
        var product=new Product{name="Silver Key",price=1260,max=5};
        foreach(var display in new Size[]{new(1920,1080),new(2304,1440),new(1680,1050),
            new(2560,720),new(3840,1080),new(5120,1440),new(3200,1800),new(1920,1080)}){
            float ratio=DisplayScale(display);
            int Px(int v)=>(int)Math.Round(v*ratio);
            var origin=new Point(ViewLeft(display,ratio)+2,-1);
            foreach(bool full in new[]{false,true}){
                int columns=full?12:10;
                var bag=new Reading{valid=true,full=full,capacity=columns*4};
                var entry=new Entry{item=product,count=1};
                bag.slots.Add(entry);
                for(int i=0;i<bag.capacity;i++){
                    var cell=new Rectangle((full?107:1116)+112*(i%columns),(full?224:731)+112*(i/columns),106,106);
                    entry.slot=i+1;
                    entry.bounds=cell;
                    int x=origin.X+Px(cell.Left+4),bottom=origin.Y+Px(cell.Bottom-4);
                    bool Shown(int dx,int dy){
                        layer.Present(frame,bag,origin,ratio,i%3,Point.Empty,false,new Rectangle(x+dx,bottom+dy,1,1),true);
                        return layer.PriceSlots!=0;
                    }
                    if(Shown(0,-1)||!Shown(-1,-1)||!Shown(0,0))
                        throw new Exception($"Label edge {display} full={full} slot={entry.slot}");
                }
            }
        }
    }
    public static void CheckInventoryLayer(string[] args)
    {
        Init();
        using var app=new Loot();
        using var layer=new InventoryLayer();
        using var dual=new Bitmap(Path.Combine(args[0],"dual.png"));
        using var tab=new Bitmap(Path.Combine(args[0],"f3.png"));
        CheckPriceAnchors(layer,dual);
        string[] sizes={"Small","Medium","Large"};
        foreach(var (input,expected) in new (long,long)[]{(99,99),(100,100),(9999,9999),(10000,10000),
            (10099,10000),(14332,14300),(19999,19900),(20001,20000),(100102,100100)})
            if(InventoryLayer.LabelAmount(input)!=expected)throw new Exception("Currency boundary "+input);
        Console.WriteLine("PASS currency display boundaries");
        var styles=InventoryLayer.Styles;
        using var board=new Bitmap(1200,876);
        using var sheet=Graphics.FromImage(board);
        sheet.Clear(Color.FromArgb(21,20,18));
        sheet.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        using var title=new Font("Georgia",24,FontStyle.Regular,GraphicsUnit.Pixel);
        using var sub=new Font("Segoe UI",15,FontStyle.Bold,GraphicsUnit.Pixel);
        using var gold=new SolidBrush(Color.FromArgb(219,184,121));
        using var ivory=new SolidBrush(Color.FromArgb(244,235,215));
        using var rule=new Pen(Color.FromArgb(96,80,54));
        sheet.DrawString("H U N G E R   /   B U D D Y",sub,gold,32,20);
        sheet.DrawString("Inventory prices",title,ivory,30,45);
        sheet.DrawString("SLOT 03     /     1 G   43 S   32 C",sub,gold,926,47);
        sheet.DrawLine(rule,34,90,1166,90);
        for(int variant=0;variant<styles.Length;variant++)
        foreach(bool full in new[]{false,true}) {
            setup.InventoryPriceStyle=variant;
            var name=(char)('A'+variant)+"-"+styles[variant];
            var b=full?tab:dual;
            CachePixels(b);
            Scan(b,full?12:10);
            if(!data.valid)throw new Exception("Invalid baseline");
            var first=data;
            if(!full) {
                var demo=first.slots[2];
                var saved=demo.item;
                demo.item=new Product{name="Demo",price=14332,max=1};
                int col=variant%2,row=variant/2;
                int x=34+col*578,y=108+row*191;
                sheet.DrawString(((char)('A'+variant)).ToString(),sub,gold,x-2,y+7);
                sheet.DrawString(styles[variant],title,ivory,x+25,y);
                sheet.DrawLine(rule,x,y+164,x+554,y+164);
                var state=sheet.Save();
                sheet.TranslateTransform(x,y+41);
                sheet.SetClip(new Rectangle(0,0,554,106));
                sheet.DrawImage(b,new Rectangle(0,0,554,106),1116,731,554,106,GraphicsUnit.Pixel);
                layer.Present(b,first,Point.Empty,1,1,Point.Empty,false,Rectangle.Empty,true);
                layer.PaintLabels(sheet);
                sheet.Restore(state);
                if(demo.item.UnitPrice!=14332)throw new Exception("Amount mutated");
                demo.item=saved;
            }
            foreach(float ratio in new[]{.75f,1f,1.5f})for(int i=0;i<3;i++) {
                layer.Present(b,first,Point.Empty,ratio,i,Point.Empty,false,Rectangle.Empty,true);
                using var crop=new Bitmap(layer.Width, (int)Math.Round((full?112:224)*ratio));
                using(var g=Graphics.FromImage(crop)) {
                    g.DrawImage(b,new Rectangle(Point.Empty,crop.Size),full?107:1116,full?224:731,
                        full?1344:1120,full?112:224,GraphicsUnit.Pixel);
                    layer.PaintLabels(g);
                }
                string id=name+"-"+(full?"Inventory":"Loot")+"-"+(1440*ratio)+"-"+sizes[i];
                crop.Save(Path.Combine(args[1],id+".png"),ImageFormat.Png);
            }
        }
        board.Save(Path.Combine(args[1],"Designs.png"),ImageFormat.Png);
        setup.InventoryPriceStyle=Array.IndexOf(styles,"Tinted Fade");
        if(args.Length<3 || args[2]!="--capture")return;
        var item=data.slots[0];
        var single=new Reading{valid=true,full=true,capacity=1};
        single.slots.Add(item);
        // Render the same Silver Keys stack in both panels, including small and large settings.
        var keys=new Product{name="Silver Key",price=1260,max=5};
        var keyBag=new Reading{valid=true,full=true,capacity=1};
        keyBag.slots.Add(new Entry{slot=1,bounds=new Rectangle(107,224,106,106),item=keys,count=4});
        foreach(float ratio in new[]{.75f,1f,1.5f})for(int i=0;i<3;i++) {
            setup.InventoryPriceSize=i;
            layer.Present(tab,keyBag,Point.Empty,ratio,i,Point.Empty,false,Rectangle.Empty,true);
            using var bagImage=new Bitmap((int)(112*ratio),(int)(112*ratio));
            using(var g=Graphics.FromImage(bagImage))layer.PaintLabels(g);
            var lootKeys=new TagPrice{x=0,y=70,width=106,product=keys,qty=4};
            layer.PresentLoot(new(){lootKeys},new Point(0,-(int)Math.Round(70*ratio)),ratio,true);
            using var lootImage=new Bitmap(bagImage.Width,bagImage.Height);
            using(var g=Graphics.FromImage(lootImage))layer.PaintLabels(g);
            int pixels=0;
            for(int y=0;y<bagImage.Height;y++)for(int x=0;x<bagImage.Width;x++){
                var pixel=bagImage.GetPixel(x,y);
                if(pixel.A>0)pixels++;
                if(pixel!=lootImage.GetPixel(x,y))throw new Exception("Different key labels");
            }
            if(pixels<100)throw new Exception("Missing key price");
        }
        setup.InventoryPriceSize=1;
        Console.WriteLine("PASS identical Silver Key price at 1080p, 1440p and 2160p in all sizes");
        var size=Screen.PrimaryScreen.Bounds.Size;
        using var dx=new Duplication(size);
        var buf=new int[size.Width*size.Height];
        using var game=new Glass{Bounds=new Rectangle(50,60,106,106),BackColor=Color.DarkSlateBlue};
        using var control=new Glass{Bounds=game.Bounds,BackColor=Color.Goldenrod};
        var rect=new Rectangle(56,143,54,16);
        game.Show();
        game.Refresh();
        void Test(string name,Color expected,bool label=false)
        {
            DwmFlush();
            System.Threading.Thread.Sleep(60);
            DwmFlush();
            using var b=new Bitmap(rect.Width,rect.Height);
            using(var g=Graphics.FromImage(b))g.CopyFromScreen(rect.Location,Point.Empty,b.Size);
            var status=dx.Capture(buf,150,new[]{rect});
            if(status!=Duplication.Status.Copied)throw new Exception(name+" DXGI "+status);
            int changed=0;
            for(int y=0;y<rect.Height;y++)for(int x=0;x<rect.Width;x++) {
                int gpu=buf[(rect.Y+y)*size.Width+rect.X+x],cpu=b.GetPixel(x,y).ToArgb();
                if(cpu!=expected.ToArgb())changed++;
                if((gpu|unchecked((int)0xff000000))!=cpu)
                    throw new Exception($"{name} unexpected GDI={cpu:X8} DXGI={gpu:X8}");
            }
            if(label?changed<15:changed!=0)throw new Exception(name+" unexpected label coverage "+changed);
            Console.WriteLine($"PASS {name} GDI and DXGI {rect.Width*rect.Height} pixels {expected.Name}");
        }
        Test("base",game.BackColor);
        control.Show();control.Refresh();
        Test("control",control.BackColor);
        control.Hide();
        for(int i=0;i<3;i++) {
            game.BackColor=i%2==0?Color.DarkGreen:Color.DarkSlateBlue;
            game.Refresh();
            layer.Present(tab,single,new Point(-57,-164),1,i,Point.Empty,false,Rectangle.Empty);
            layer.Refresh();
            if(!layer.Visible || !GetWindowDisplayAffinity(layer.Handle,out var policy) || policy!=0 || layer.Location!=game.Location)throw new Exception("No verified overlay");
            using var painted=new Bitmap(layer.Width,layer.Height);
            using(var g=Graphics.FromImage(painted))layer.PaintLabels(g);
            if(painted.GetPixel(11,91).A<100 || painted.GetPixel(88,95).A!=0 ||
                painted.GetPixel(10,9).A!=0)throw new Exception("Wrong strip width, alpha or position");
            // Compare only the synthetic label on our own solid-color test surface.
            Test(sizes[i],game.BackColor,true);
            if(i==1) {
                app.inventoryLayer=layer;
                setup.InventoryPrices=true;
                var point=item.bounds.Location;
                int probes=0;
                app.hover.WaitForBid=(_,_,due)=>{if(due)probes++;return false;};
                app.hover.Follow(item,null,true,point);
                System.Threading.Thread.Sleep(240);
                app.hover.Follow(item,item,true,point);
                if(probes==0 || app.hover.Visible || !app.hover.Active || app.hover.ActiveItem!=item.item ||
                    app.hover.ActiveSlot!=item.bounds)throw new Exception("Lost bid or duplicate vendor window");
                app.hover.Opacity=0;
                setup.InventoryPrices=false;
                app.hover.Follow(item,item,true,point);
                if(!app.hover.Visible)throw new Exception("Missing ordinary hover");
                setup.InventoryPrices=true;
                app.hover.Follow(item,item,true,point);
                if(app.hover.Visible || !app.hover.Active)throw new Exception("Duplicate vendor price on re-enable");
                app.hover.Clear();
                if(app.hover.Active)throw new Exception("Stale hover");
                app.inventoryLayer=null;
                Console.WriteLine("PASS inline hover, bid probe, current slot, disabled fallback and reset");
            }
            DwmFlush();
            System.Threading.Thread.Sleep(60);
            DwmFlush();
            using var visible=new Bitmap(rect.Width,rect.Height);
            using(var g=Graphics.FromImage(visible))g.CopyFromScreen(rect.Location,Point.Empty,rect.Size);
            var actual=visible.GetPixel(1,6);
            int ink=0;
            for(int y=0;y<visible.Height;y++)for(int x=0;x<visible.Width;x++)
                if(visible.GetPixel(x,y).R>190)ink++;
            var pixel=painted.GetPixel(7,89);
            int expected=(pixel.G*pixel.A+game.BackColor.G*(255-pixel.A))/255;
            Console.WriteLine($"Visible {sizes[i]} green={actual.G}, expected={expected}, light pixels={ink}");
            if(Math.Abs(actual.G-expected)>4 || ink<15)throw new Exception("Missing translucent strip or amount");
            layer.Present(tab,single,new Point(-57,-164),1,i,Point.Empty,false,game.Bounds);
            if(layer.Visible)throw new Exception("Covered slot was not hidden");
        }
        var tag=new TagPrice{x=227,y=365,width=106,product=item.item,qty=item.count};
        var origin=new Point(50-tag.x,60-tag.y);
        layer.PresentLoot(new(){tag},origin,1);
        if(!layer.Visible || !GetWindowDisplayAffinity(layer.Handle,out var lootPolicy) || lootPolicy!=0)throw new Exception("Player layer unavailable");
        Test("player",game.BackColor,true);
        tag.behindTooltip=true;
        layer.PresentLoot(new(){tag},origin,1);
        if(layer.Visible)throw new Exception("Player price leaked through tooltip");
        Test("closed",game.BackColor);
    }
}
