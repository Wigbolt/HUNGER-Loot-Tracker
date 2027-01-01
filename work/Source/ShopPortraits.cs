// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Drawing.Drawing2D;

static class ShopPortraits {
    const int CellSize=48,Columns=5;
    // Row-major positions in the generated prototype portrait sheet.
    static readonly string[] vendors=[
        "Eloise","Piro","Louis","Henriette","Jean Fondeur",
        "Mr Sweet","Octave de Villiers","Reynauld","Filthy François","Claude",
        "Doctor Lucien Moreau","Grillard","Hector","Heinrich Voss","Henri",
        "Savant","Sirène","White Hat Crone","Voyant the Rifleman"
    ];
    static readonly Bitmap atlas=LoadAtlas();

    static Bitmap LoadAtlas(){
        using var stream=typeof(ShopPortraits).Assembly.GetManifestResourceStream("shop-portraits");
        if(stream==null)return null;
        using var decoded=Image.FromStream(stream);
        return new Bitmap(decoded);
    }

    internal static bool TryDraw(Graphics g,string vendor,Rectangle bounds){
        if(vendor=="The White Hat Crone")vendor="White Hat Crone";
        int index=Array.IndexOf(vendors,vendor);
        if(index<0 || atlas==null || bounds.Width<=0 || bounds.Height<=0)return false;
        var cell=new Rectangle(index%Columns*CellSize,index/Columns*CellSize,CellSize,CellSize);
        using var portrait=new TextureBrush(atlas,WrapMode.TileFlipXY,cell);
        portrait.ScaleTransform(bounds.Width/(float)CellSize,bounds.Height/(float)CellSize,MatrixOrder.Append);
        portrait.TranslateTransform(bounds.X,bounds.Y,MatrixOrder.Append);
        var state=g.Save();
        try {
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.FillEllipse(portrait,bounds);
        } finally { g.Restore(state); }
        return true;
    }
}
