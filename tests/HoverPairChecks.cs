using System;
using System.Drawing;

class HoverPairChecks {
    [STAThread] static void Main(){
        FixtureInput.GuardBenchmark();
        Loot.CheckHoverPair();
    }
}

partial class Loot {
    public static void CheckHoverPair(){
        Init();
        using var app=new Loot();
        var a=new Product();
        var b=new Product();
        var slot=new Rectangle(555,224,106,106);
        var bar=new Rectangle(667,413,657,60);
        app.SelectProbe(a,slot);
        if(app.WaitForGeometry(false,bar,0) || app.preparedBar!=Rectangle.Empty)
            throw new Exception("Bid before price");
        if(!app.WaitForGeometry(true,Rectangle.Empty,250) ||
           app.WaitForGeometry(true,bar,330) || app.preparedBar!=bar)
            throw new Exception("Price and bid not ready together");
        app.SelectProbe(b,slot);
        if(app.preparedBar!=Rectangle.Empty || !app.WaitForGeometry(true,Rectangle.Empty,400) ||
           app.WaitForGeometry(true,Rectangle.Empty,520))
            throw new Exception("Stale bid or blocked vendor price");
        app.ResetBidProbe();
        if(app.bidSlot!=Rectangle.Empty || app.priceDeadline!=0)throw new Exception("Exit");

        using var image=new Bitmap(106,106);
        using var g=Graphics.FromImage(image);
        void Draw(bool swap){
            g.Clear(Color.Black);
            for(int i=14;i<90;i+=12)
                g.FillRectangle(Brushes.White,swap?i:12,swap?12:i,swap?6:80,swap?80:6);
        }
        Draw(false);
        a.variants.Add(IconFeatures(image,0,0,false));
        Draw(true);
        b.variants.Add(IconFeatures(image,0,0,false));
        var old=new TagPrice{product=a,width=106};
        var cursor=new Point(74,65);
        if(MaskedHoverMatch(image,old,cursor,b))throw new Exception("Actual replacement retained");
        Draw(false);
        if(!MaskedHoverMatch(image,old,cursor,b))throw new Exception("Original lost");
        b.variants.Add(a.variants[0]);
        if(MaskedHoverMatch(image,old,cursor,b))throw new Exception("Ambiguous icon retained");
        Console.WriteLine("PASS paired display, timeout, reset, replacement and ambiguous artwork");
    }
}
