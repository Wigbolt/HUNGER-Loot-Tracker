// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System.Drawing;

partial class Loot
{
    static int? ScaledTraderBadge(Bitmap frame,int left,int top,Product item)
    {
        // A reduced capture may still have the regular trader font. Only retry
        // an unread counter, never use a capacity or a key charge as a stack.
        if(item?.max>1)
            return TinyStack(frame,left,top,item.max,SmallBadge(frame,left,top));
        // A bag does not stack. Its capacity has the inventory grid immediately
        // before the digit. A two-digit badge places the grid farther left.
        for(int x=left-10;x<=left-5;x++)
            for(int y=top+3;y<=top+5;y++)
                if(BagGlyph(frame,x,y))
                    return SmallBadge(frame,left,top,bagGlyph:true) is int n && n is >=2 and <=9 ? n : null;
        return null;
    }

    static int? TraderQuantity(Bitmap frame, int x, int y, bool wide)
    {
        int width = wide ? 218 : 106;
        if (x < 0 || y < 0 || x > frame.Width - width || y > frame.Height - 106)
            return null;

        // The shop badge sits at the same inset from the right rim as a bag stack.
        int left = x + width - 32, top = y + 77;
        int amount = HoverAmount(frame, left, top);
        if (amount >= 10 || (amount > 1 && ScaledInput(frame))) return amount;
        if (amount < 0 && ScaledInput(frame)) {
            // A grid symbol may intrude at the left of the counter. Only take an
            // isolated digit after a clear gap, never split a two-digit badge.
            bool clear=true;
            for (int i=9; i<=12; i++)
                for (int j=0; j<23; j++)
                    if (Ink(frame,left+i,top+j)) clear=false;
            if (clear) {
                System.Span<Point> tail=stackalloc Point[13*23];
                int used=0;
                for (int i=13; i<26; i++)
                    for (int j=0; j<23; j++)
                        if (Ink(frame,left+i,top+j)) tail[used++]=new Point(i,j);
                if (used>=24 && StackDigits(tail[..used]) is int digit && digit is >=2 and <=9) return digit;
            }
        }
        if (amount < 1) return null;

        // StackPoints also returns 1 for fewer than four ink pixels. Only accept
        // an explicit one if the complete counter independently matches its glyph.
        System.Span<Point> points = stackalloc Point[26 * 23];
        int n = 0;
        for (int i = 0; i < 26; i++)
            for (int j = 0; j < 23; j++)
                if (Ink(frame, left + i, top + j)) points[n++] = new Point(i, j);
        if (amount > 1) {
            // StackPoints discards separated artwork. Recover a narrow leading
            // one only when both full glyphs agree with the original unit.
            int split = 0;
            while (split < n && points[split].X < 11) split++;
            if (split >= 20 && n - split >= 20 &&
                points[split].X - points[split - 1].X is 4 or 5 &&
                ReadPair(points[..n], split, .90) == 10 + amount) {
                int tensBase = 0, unitBase = 0;
                foreach (var p in points[..split]) tensBase = System.Math.Max(tensBase, p.Y);
                foreach (var p in points[split..n]) unitBase = System.Math.Max(unitBase, p.Y);
                if (System.Math.Abs(tensBase - unitBase) <= 1) return 10 + amount;
            }
            return amount;
        }
        return n >= 4 && Recognize(points[..n], false, true, .90) == 1 ? 1 : null;
    }
}
