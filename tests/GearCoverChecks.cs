using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

class GearCoverChecks {
    [STAThread] static void Main(){
        FixtureInput.GuardBenchmark();
        Loot.CheckGearCover();
    }
}

partial class Loot {
    [DllImport("user32.dll",EntryPoint="GetWindow")]
    static extern nint PreviousWindow(nint hwnd,uint command);

    public static void CheckGearCover(){
        Init();
        using var frame=new Bitmap(2560,1440);
        using(var g=Graphics.FromImage(frame)){
            for(int i=0;i<10;i++)g.DrawRectangle(Pens.Gray,1116+112*i,731,105,105);
            if(GearCoversBag(frame,20))throw new Exception("Clear row");
            g.FillRectangle(Brushes.DarkGray,1116,695,1100,18);
            g.FillRectangle(Brushes.Black,1228,715,552,94);
            if(GearCoversBag(frame,20))throw new Exception("Item tooltip");
            g.FillRectangle(Brushes.Black,1228,480,552,329);
            if(!GearCoversBag(frame,20))throw new Exception("Backpack tooltip");
        }
        using var app=new Loot();
        using var bid=app.market=new BuddyPanel();
        using var overlay=new Glass();
        var area=new Rectangle(SystemInformation.VirtualScreen.Left-3000,721,631,60);
        bid.Bounds=overlay.Bounds=area;
        bid.Show();
        overlay.Show();
        for(int i=0;i<3;i++){
            PositionBidWindow(overlay.Handle,-1,0,0,0,0,0x13);
            app.RaiseBid();
            if(bid.Bounds!=area)throw new Exception("Bid moved");
            nint w=overlay.Handle;
            for(int j=0;j<100 && w!=0 && w!=bid.Handle;j++)w=PreviousWindow(w,3);
            if(w!=bid.Handle)throw new Exception("Price covers bid");
        }
        Console.WriteLine("PASS gear cover, item tooltip and stationary bid above price windows");
    }
}
