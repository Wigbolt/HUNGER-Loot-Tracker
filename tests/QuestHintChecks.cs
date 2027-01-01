// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

partial class Loot {
    [DllImport("user32.dll",EntryPoint="WindowFromPoint")]
    static extern IntPtr HintAt(Point point);
    [DllImport("user32.dll",EntryPoint="SendMessageW")]
    static extern IntPtr HintMessage(IntPtr handle,int message,IntPtr key,IntPtr point);
    internal static void CheckQuestHints(string folder){
        Init();
        Directory.CreateDirectory(folder);
        CheckMarkerGeometry();
        QuestPreviews(folder);
        PreviewQuestHelper(Path.Combine(folder,"helper.png"),["sweet-nothings","where-the-rye-still-grows"]);
        PreviewQuestHelper(Path.Combine(folder,"rye.png"),["where-the-rye-still-grows"]);
        foreach(var name in guides.Values.SelectMany(q=>q.Prizes).Select(p=>p.Art).Where(n=>n!=null).Distinct())
            if(PreviewBytes(name)==null)throw new Exception("Missing reward artwork: "+name);
        void Require(bool ok,string reason){if(!ok)throw new Exception(reason);}
        var goals=ReadGoals(Path.Combine(folder,Guid.NewGuid()+".json"));
        var mixed=new[]{"making-dough","where-the-rye-still-grows","soft-mercy","the-extractors-cache"}
            .Select((id,i)=>goals.Single(g=>g.Id==id) with {
                State=i%2==0?QuestState.Tracking:QuestState.Available,
                Items=new(){{"Shared",1<<i},{id,1}}}).ToArray();
        for(int mask=0;mask<16;mask++){
            var prefs=new SetupOptions{StoryIcons=(mask&1)!=0,DailyIcons=(mask&2)!=0,
                WeeklyIcons=(mask&4)!=0,MonthlyIcons=(mask&8)!=0};
            var filtered=new QuestIndex(mixed,prefs);
            Require(filtered.Contains("Shared")==prefs.AnyQuestIcons,"shared marker");
            for(int i=0;i<4;i++)Require(filtered.Contains(mixed[i].Id)==((mask&(1<<i))!=0),"category "+i);
            if(mask!=0){
                var info=filtered.Describe("Shared",new(),new());
                Require(info.Uses.Sum(u=>u.Units)==mask && info.Active==((mask&5)!=0) &&
                    info.Required==((mask&5)!=0?(mask&5):mask),"filtered hover "+mask);
            }
            prefs.QuestIcons=false;
            Require(!new QuestIndex(mixed,prefs).Contains("Shared"),"marker master");
        }
        var first=goals.First(g=>g.Items.Any());
        string item=first.Items.Keys.First();
        var later=goals.First(g=>g.Id!=first.Id && g.Items.Any());
        var index=new QuestIndex([later with {Items=new(){{item,3},{"Later",2}}},
            first with {State=QuestState.Tracking},new("Done",new(){{"Done",1}},QuestState.Done),
            new("Off",new(){{"Off",1}}),new("User",new(){{"User",1}},QuestState.Tracking)]);
        var store=new Storage();
        for(int i=1;i<=3;i++)store.Slots[i]=new(item,i,1);
        store.Cached.Add(2);store.Manual.Add(3);
        var hint=index.Describe(item,store,new());
        Require(hint.Active && hint.Owned==1 && hint.Partial && hint.Required==first.Items[item] &&
            hint.Uses.Length==2 && !hint.Uses.Last().Active && !index.Active("Later") &&
            !index.Contains("Done") && !index.Contains("Off") && index.Active("User"),"quest priority or counts");
        foreach(int height in new[]{1080,1440,2160}){
            int P(int n)=>(int)Math.Round(n*height/1440d);
            var screen=new Rectangle(-P(2560),0,P(2560),height);
            foreach(int x in new[]{67,510,1230,1780,2250})
            foreach(int y in new[]{85,275,720,1210})
            foreach(int width in new[]{106,218})
            foreach(int uses in new[]{1,4}){
                var cell=new Rectangle(screen.Left+P(x),P(y),P(width),P(106));
                var r=QuestCardBounds(cell,screen,uses);
                var tooltip=new Rectangle(cell.Right+P(28),cell.Top+P(53),P(540),P(520));
                if(cell.Right+P(620)>screen.Right)tooltip.X=cell.Left-P(568);
                Require(screen.Contains(r) && !cell.IntersectsWith(r) && !r.IntersectsWith(tooltip) &&
                    cell.Contains(MarkBox(cell,true)) && cell.Contains(MarkBox(cell,false)), $"position {cell} {r}");
            }
        }
        using(var image=new Bitmap(398,204)){
            using var g=Graphics.FromImage(image);
            DrawHint(g,new(0,0,398,204),hint,0);
            image.Save(Path.Combine(folder,"quest-card.png"));
        }
        scale=.75f;gridOffset=new(2,-3);viewLeft=320;inventorySpan=0;
        Require(QuestLootBounds(new(116,204,218,106))==new Rectangle(409,150,163,79),"loot grid");
        foreach(int span in new[]{880,2560}){
            scale=1;inventorySpan=span;
            var bag=new Entry{bounds=new(1339,224,106,106)};
            var gear=new Entry{bounds=new(1888,972,218,106)};
            var empty=new Reading();
            var prior=new Reading{slots={bag,gear}};
            Require(CoveredSlotChanged(prior,empty,new(1340,226,398,180),true),"left inventory under card");
            Require(CoveredSlotChanged(prior,empty,new(1890+span,970,398,180),true),"right inventory under card");
            Require(!CoveredSlotChanged(prior,empty,new(1888,972,218,106),true),"empty ultrawide gap");
            Require(!CoveredSlotChanged(prior,prior,new(1340,226,398,180),true),"unchanged covered slot");
        }
        scale=1;inventorySpan=720;
        Require(QuestLootBounds(new(1888,972,218,106))==new Rectangle(2610,969,218,106),"wide bag");
        using var host=new Form{StartPosition=FormStartPosition.Manual,FormBorderStyle=FormBorderStyle.None,ShowInTaskbar=false,TopMost=true};
        using var button=new Button{Dock=DockStyle.Fill};
        int clicks=0;
        button.Click+=(_,_)=>clicks++;
        host.Controls.Add(button);
        using var card=new QuestCard();
        var area=Screen.PrimaryScreen.Bounds;
        var slot=new Rectangle(area.Left+area.Width/2,area.Top+area.Height/2,106,106);
        var box=QuestCardBounds(slot,area,2);
        host.Bounds=box;
        host.Show();
        host.Refresh();
        host.TopMost=false;
        host.TopMost=true;
        host.BringToFront();
        var point=button.PointToScreen(new Point(18,18));
        void CheckTarget(Control expected){
            for(int i=0;i<50;i++){
                Application.DoEvents();
                if(HintAt(point)==expected.Handle)return;
                System.Threading.Thread.Sleep(10);
            }
            throw new Exception($"Hit {HintAt(point)} expected {expected.Handle} host {host.Handle} button {button.Handle} card {card.Handle} point {point}");
        }
        CheckTarget(button);
        card.Place(slot,hint,area);
        Application.DoEvents();
        CheckTarget(card);
        Require(HintMessage(card.Handle,0x21,host.Handle,0x2010001)==3,"activation");
        HintMessage(card.Handle,0x201,1,0x120012);
        Require(card.Pressed && card.Capture,"mouse capture");
        HintMessage(card.Handle,0x202,0,0x120012);
        Require(!card.Pressed && clicks==0,"card click leaked");
        card.Hide();
        Application.DoEvents();
        CheckTarget(button);
        button.PerformClick();
        Require(clicks==1,"button disabled");
        Console.WriteLine("OK quest hints, geometry, Windows hit test and mouse capture");
    }
}
