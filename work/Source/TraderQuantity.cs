// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System.Drawing;

partial class Loot
{
    static int? TraderQuantity(Bitmap frame, int x, int y, bool wide)
    {
        int width = wide ? 218 : 106;
        if (x < 0 || y < 0 || x > frame.Width - width || y > frame.Height - 106)
            return null;

        // The shop badge sits at the same inset from the right rim as a bag stack.
        int left = x + width - 32, top = y + 77;
        int amount = HoverAmount(frame, left, top);
        if (amount > 1) return amount;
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
        if (amount != 1) return null;

        // StackPoints also returns 1 for fewer than four ink pixels. Only accept
        // an explicit one if the complete counter independently matches its glyph.
        System.Span<Point> points = stackalloc Point[26 * 23];
        int n = 0;
        for (int i = 0; i < 26; i++)
            for (int j = 0; j < 23; j++)
                if (Ink(frame, left + i, top + j)) points[n++] = new Point(i, j);
        return n >= 4 && Recognize(points[..n], false, true, .90) == 1 ? 1 : null;
    }
}
