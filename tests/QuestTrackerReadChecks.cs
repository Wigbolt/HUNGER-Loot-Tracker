// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

partial class Loot {
    public static void CheckQuestTrackerRead(){
        var titles=QuestCatalog().ToDictionary(q=>q.English,q=>q.Id);
        if(PinTextMatch("22h 44m · daily quest: cobbler’s request",titles)!="cobblers-request" ||
            PinTextMatch("daily quest: nveet nothings",titles)!="sweet-nothings" ||
            PinTextMatch("Find clean water in a barrel",titles)!=null ||
            PinTextMatch("daily quest: sweet",titles)!=null)
            throw new Exception("Pinned title filtering");
        var aliases=new Dictionary<string,string>{{"Water","water"},{"Wa ter","other"}};
        if(PinTextMatch("Water",aliases)!=null)throw new Exception("Ambiguous pinned title");
        using var frame=new Bitmap(850,1080);
        using var g=Graphics.FromImage(frame);
        g.Clear(Color.Black);
        g.FillRectangle(Brushes.White,760,55,50,12);
        if(MayHavePinned(frame))throw new Exception("Text without a tracker rule");
        g.DrawLine(Pens.Gray,600,75,849,75);
        if(!MayHavePinned(frame))throw new Exception("Missing tracker header");
        g.Clear(Color.Black);
        g.FillRectangle(Brushes.White,760,155,50,12);
        g.DrawLine(Pens.Gray,600,175,849,175);
        if(MayHavePinned(frame))throw new Exception("Missing first title must reject the panel");
    }
}
