// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.IO;

partial class Loot
{
    // Render the report PNGs, not the classifier's normalized reference vectors.
    static int CheckIconPixels()
    {
        string[] names={
            "Grubber's Purse","Miser's Purse","Bronze Key","Silver Key","Gold Key","Basic Ampoule",
            "Polished Handle","Ebony","Delicate Chain","Fougasse Bread","Machinist Tongs","Journeyman Tongs",
            "Cloth Armour Plate","Ceramic Armour Plate","Leather Armour Plate","Spiced Bread",
            "Raw Peppercorn","Rusty Tongs","Crude Ampoule","Muriel's Box","Torn Damask"
        };
        int cases=0,unknown=0,errors=0;
        using(var reader=new BinaryReader(Resource("finds")))
        using(var tile=new Bitmap(106,106))
        foreach(string name in names) {
            reader.BaseStream.Position=findOffsets.Value[name];
            using(var bytes=new MemoryStream(reader.ReadBytes(reader.ReadInt32())))
            using(var icon=new Bitmap(bytes))
            foreach(var tint in new[]{Color.Transparent,Color.Black,Color.White,Color.Goldenrod})
            foreach(int alpha in new[]{32,96})
            foreach(int opacity in new[]{192,255})
            foreach(int cover in new[]{-1,0,23,46,69,92}) {
                if((cover<0 && opacity!=255) || (tint==Color.Transparent && alpha==96)) continue;
                using(var g=Graphics.FromImage(tile)) {
                    g.Clear(Color.FromArgb(30,30,30));
                    g.DrawImage(icon,0,0,106,106);
                    if(tint!=Color.Transparent)
                        using(var wash=new SolidBrush(Color.FromArgb(alpha,tint))) g.FillRectangle(wash,0,0,106,106);
                    if(cover>=0) using(var edge=new SolidBrush(Color.FromArgb(opacity,25,22,20))) g.FillRectangle(edge,cover,33,14,40);
                }
                string score="";
                var item=Identify(tile,0,0,IconFeatures(tile,0,0,false),s=>score=s,container:true);
                // Rejecting an obscured icon is safer than quoting a different item's price.
                if(item==null && cover>=0) unknown++;
                else if(item==null || item.name!=name) {
                    if(++errors<=5) Console.Error.WriteLine(name+" tint="+tint.Name+" alpha="+alpha+
                        " cover="+cover+" opacity="+opacity+" got "+(item==null?"unknown":item.name)+" "+score);
                }
                cases++;
            }
        }
        Console.WriteLine("Icon pixels: {0} exact, {1} obscured and inconclusive, {2} errors",cases-unknown-errors,unknown,errors);
        if(errors>0) throw new Exception("Incorrect or missing icon results: "+errors);
        return cases;
    }
}
