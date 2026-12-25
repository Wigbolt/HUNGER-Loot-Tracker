// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
// Copyright (C) 2026 Wigbolt
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using System.Collections.Generic;
partial class Loot {
    static void LoadDigits()
    {
        for (int i = 0; i < 10; i++)
            try
            {
                string path = Path.Combine(CoinFolder, i + ".bin");
                if (!File.Exists(path))
                    continue;
                byte[] raw = File.ReadAllBytes(path);
                if (raw.Length < 40 || raw.Length > 700 || raw.Length % 2 != 0)
                    continue;
                var pts = new List<Point>();
                for (int j = 0; j < raw.Length; j += 2)
                    pts.Add(new Point(raw[j], raw[j + 1]));
                glyphs[100 + i] = pts;
            }
            catch(Exception e) when(e is IOException or UnauthorizedAccessException)
            {
                WarnOnce("Optional digit override",e);
            }
        PrepareDigits();
    }
}
