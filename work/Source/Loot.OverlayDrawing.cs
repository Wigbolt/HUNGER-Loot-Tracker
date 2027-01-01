// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
// Copyright (C) 2026 Wigbolt
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using System.Collections.Generic;
partial class Loot {
    static void OverlayText(Graphics g, string text, Font font, Rectangle rect,bool embolden=false,Brush ink=null)
    {
        var state = g.Save();
        // The composition bitmap supports smooth alpha edges. Legacy windows use a color key.
        if(g.TextRenderingHint!=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit)
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.SingleBitPerPixelGridFit;
        using (var format =
                   new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center,
                                      FormatFlags = StringFormatFlags.NoWrap })
        {
            // Reserve GDI+ overhang outside the measured column, including on two-digit values.
            rect.Inflate(Math.Max(6,(int)Math.Ceiling(font.Size*.40f)),0);
            ink??=Brushes.WhiteSmoke;
            g.DrawString(text, font, ink, rect, format);
            if(embolden) {
                rect.Offset(1,0);
                g.DrawString(text,font,ink,rect,format);
            }
        }
        g.Restore(state);
    }
    static void OverlayShadow(Graphics g,string text,Font font,Rectangle bounds,bool bold,bool alpha)
    {
        using var shadow=new SolidBrush(Color.FromArgb(alpha?180:255,0,0,0));
        for(int i=0;i<4;i++){
            var edge=bounds;
            edge.Offset(i==0?-1:i==1?1:0,i==2?-1:i==3?2:0);
            OverlayText(g,text,font,edge,bold,shadow);
        }
    }
    static void CounterBackground(Graphics g,Rectangle bounds,HudStyle style,bool alpha=true)
    {
        if(!style.frame)return;
        if(style.mode==0)Hud.StatusShade(g,bounds,alpha);
        else SlotFrame(g,bounds);
    }
    static void DrawMoney(Graphics g, long value, bool popup, int width, int height, HudStyle style = null,bool alpha=true)
    {
        style = style ?? standard;
        int px = popup ? style.gains : style.counter;
        bool loss=popup && value<0;
        if(loss)value=-value;
        Brush ink=loss?Brushes.LightSalmon:Brushes.WhiteSmoke;
        long[] parts = { value / 10000, value / 100 % 100, value % 100 };
        using (var font = style.Face(px))
        {
            int icon = popup ? px-2 : style.IconSize;
            int digit = (int)Math.Ceiling(px*.72);
            int[] widths=new int[3];
            int gap=style.spacing;
            int total=3*(icon+3)+2*gap;
            if(!popup)
            {
                var state=g.Save();
                g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.SingleBitPerPixelGridFit;
                using(var format=StringFormat.GenericTypographic)
                for(int i=0;i<3;i++)
                {
                    widths[i]=(int)Math.Ceiling(g.MeasureString(parts[i].ToString(),font,PointF.Empty,format).Width);
                    total+=widths[i];
                }
                g.Restore(state);
            }
            var fit=g.Save();
            if(!popup && total>width-80) {
                g.TranslateTransform(width/2f,0);
                g.ScaleTransform((width-80f)/total,1);
                g.TranslateTransform(-width/2f,0);
            }
            int x = (width - (popup ? GainWidth(value,px) : total)) / 2;
            if (popup)
            {
                OverlayText(g, loss?"−":"+", font, new Rectangle(x, 0, px, height),style.Embolden,ink);
                x += px;
            }
            for (int i = 0; i < 3; i++)
            {
                if (popup && parts[i] == 0) continue;
                string digits = parts[i].ToString();
                int number = popup ? digit*digits.Length : widths[i];
                var box=new Rectangle(x,0,number,height);
                if(!popup && style.mode==0)OverlayShadow(g,digits,font,box,style.Embolden,alpha);
                OverlayText(g,digits,font,box,style.Embolden,ink);
                Coin(g, i, x+number+3, (height - icon + 1) / 2, icon);
                x += icon + number + (popup ? 9 : gap+3);
            }
            g.Restore(fit);
        }
    }
}
