// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

partial class Loot {
    const string SharingLabel="Share trader prices to help Buddy recommend where to sell";
    const string SharingDetails="New reports include shop offers, trader, rank, restock, a price factor and a per-trader code. Uploads retry until just before restock. Turning sharing off clears the queue. Inventory, screenshots and visits before opt-in stay private.";

    static bool SaveCommunityChoice(Form owner,TraderPilot community,int mode){
        try{
            community.Configure(mode);
            return true;
        }catch(Exception e)when(e is IOException or UnauthorizedAccessException or InvalidDataException){
            MessageBox.Show(owner,"Could not save your sharing preference. Check your local data folder.",
                "Community prices",MessageBoxButtons.OK,MessageBoxIcon.Warning);
            return false;
        }
    }

    // Render a fixed example with the same renderer as the live overlay. No scan or requests.
    sealed partial class TraderPanel {
        public static Bitmap IntroExample(){
            var now=DateTimeOffset.UtcNow;
            var end=now.AddMinutes(5);
            TraderQuote[] rows=[
                new("Items",1,"Bag of Maratha",18,5843),
                new("Items",2,"Burgundy Ragout",1,3591),
                new("Items",3,"Drooler Jaw",1,91),
                new("Items",4,"Gold Key",5,2337)
            ];
            using var example=new TraderPanel{
                factor=1/Unit,selected=3,sell=rows,visibleRows=rows,
                stock=[new("Stock",1,"Fresh Baguette",5,910)],
                view=new(new("Eloise",3,TimeSpan.FromMinutes(5),[]),[]),
                bag=new(now,"Example","Eloise",3,end,rows,[]),
                ranks=[new("Louis",4,110,end),new("Eloise",3,83,end)]
            };
            example.players["Gold Key"]=new("Gold Key",4500,2,end,now);
            example.players["Burgundy Ragout"]=new("Burgundy Ragout",7300,1,end,now);
            foreach(var item in rows){
                var tile=example.icons[item]=new Bitmap(106,106);
                using var ink=Graphics.FromImage(tile);
                PriceLayer.Tile(ink,new Rectangle(0,0,106,106),item.Name);
            }
            var image=new Bitmap(PanelWidth,First+rows.Length*Line);
            using var g=Graphics.FromImage(image);
            g.ScaleTransform(example.factor,example.factor);
            example.PaintVizier(g);
            return image;
        }
    }

    Form TraderIntroduction(TraderPilot community){
        const int width=714,height=614;
        const string first="Keep the timer and one item price visible. Three values help price the bag.";
        const string second="Bring the same item before restock. Select Compare to see both offers.";
        const string choice="Continue or close (×) to save your choice. If checked, sharing starts then.";
        var area=Screen.FromControl(this).WorkingArea;
        var form=ReportWindow(Brand+"  /  What's new",Math.Min(width,area.Width-32),Math.Min(height,area.Height-54));
        form.AutoScroll=true;
        form.AutoScrollMinSize=new Size(width-28,height);
        form.AccessibleDescription=$"First shop: {first} Next shop: {second}";
        var image=TraderPanel.IntroExample();
        form.Disposed+=delegate{image.Dispose();};
        var share=new PanelCheck{Text=SharingLabel,Checked=true,Bounds=new(32,407,650,32),
            AccessibleDescription=choice+" "+SharingDetails};
        form.Controls.Add(share);
        var next=ReportButton(form,"Continue",540,554,142,true);
        form.AcceptButton=next;
        next.Click+=delegate{form.DialogResult=DialogResult.OK;};
        form.FormClosing+=(_,e)=>{
            // Modal Continue sets DialogResult without WM_CLOSE. Ignore shutdown and teardown.
            if(e.Cancel || community.Configured || (e.CloseReason!=CloseReason.UserClosing &&
                !(e.CloseReason==CloseReason.None && form.DialogResult==DialogResult.OK)))return;
            if(!SaveCommunityChoice(form,community,share.Checked?2:0) && share.Checked)e.Cancel=true;
        };
        form.Paint+=(_,e)=>{
            var g=e.Graphics;
            g.TranslateTransform(form.AutoScrollPosition.X,form.AutoScrollPosition.Y);
            DashText(g,"NEW IN HUNGER BUDDY",new(32,13,650,22),13,BookAccent,true);
            AtlasTitle(g,"Trading Assistant",new(31,35,650,41),30);
            DashText(g,"First shop",new(32,79,88,26),15,BookAccent,true);
            DashText(g,first,new(122,79,560,26),15,AtlasPaper);
            DashText(g,"Next shop",new(32,105,88,26),15,BookAccent,true);
            DashText(g,second,new(122,105,560,26),15,AtlasPaper);
            g.DrawImageUnscaled(image,32,144);
            DashText(g,"Example   ·   Blue shop icons mark higher player offers. Community prices may take time.",new(32,368,650,25),14,AtlasSoft);
            using var rule=new Pen(AtlasRule);
            g.DrawLine(rule,32,401,682,401);
            DashText(g,choice,new(56,438,628,22),14,BookAccent,true);
            DashText(g,"Buddy saves prices and reputation on this PC. Inventory and screenshots stay private.",new(56,462,628,22),14,AtlasSoft);
            DashText(g,"Shared reports include new shop offers, trader, rank, restock time and a price factor.",new(56,484,628,22),14,AtlasSoft);
            DashText(g,"A code per trader prevents duplicates. Uploads retry until just before restock.",new(56,506,628,22),14,AtlasSoft);
            g.DrawLine(rule,32,538,682,538);
            DashText(g,"Change later in Settings → Trading Post → Community prices",new(32,554,496,38),14,AtlasSoft);
        };
        return form;
    }
}
