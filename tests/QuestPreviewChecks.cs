// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;

partial class Loot {
    // Called after Init by --quest-hints. No player profile or game capture is used.
    static void QuestPreviews(string dir){
        var goals=StoryGoals().Select(q=>q.Id is "making-dough" or "where-the-rye-still-grows"
            ?q with {State=QuestState.Tracking}:q);
        var index=new QuestIndex(goals);
        var stash=new Storage{Capacity=60,Used=2};
        stash.Slots[1]=new("Flour",4,1);
        stash.Slots[2]=new("Rye",8,1);
        var weapons=new Storage{Capacity=20};
        using var image=new Bitmap(868,608,PixelFormat.Format24bppRgb);
        using(var g=Graphics.FromImage(image)){
            g.Clear(Color.FromArgb(15,15,14));
            using var rule=new Pen(AtlasRule);
            DashText(g,"HUNGER Buddy",new(36,12,240,54),24,AtlasGold,true);
            DashText(g,"SIMULATED LOOT PREVIEW",new(286,12,546,54),17,AtlasSoft,true,false,true);
            g.DrawLine(rule,36,77,832,77);
            void Example(int y,string item,bool daily){
                var hint=index.Describe(item,stash,weapons);
                if(!hint.Active || hint.Daily!=daily || hint.Uses.Length!=1 || PreviewBytes(item)==null)
                    throw new InvalidDataException("Unexpected quest preview binding or missing artwork for "+item);
                var slot=new Rectangle(36,y+33,159,159);
                PriceLayer.Tile(g,slot,item);
                PaintMark(g,MarkBox(slot,false,index.Daily(item)),index.Active(item),index.Daily(item));
                DrawHint(g,new Rectangle(235,y,597,225),hint,0);
            }
            Example(102,"Flour",false);
            Example(355,"Rye",true);
        }
        Directory.CreateDirectory(dir);
        image.Save(Path.Combine(dir,"quest-loot-en.png"),ImageFormat.Png);
    }
}
