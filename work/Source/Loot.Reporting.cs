// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
// Copyright (C) 2026 Wigbolt
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using System.Collections.Generic;

partial class Loot
{
    static string ValueReason(Expedition r)
    {
        return r.note ?? "Estimated value. No further details were saved.";
    }
    static List<ValueMark> ReportMarks(Expedition run,ExtractionStats stats)
    {
        var marks=new List<ValueMark>();
        if(run.partial) marks.Add(new ValueMark(run.result=="Extracted"?683:724,193,ValueReason(run)));
        if(stats.previous!=null && stats.previous.partial)
            marks.Add(new ValueMark(550,617,ValueReason(stats.previous)));
        if(stats.partial>0) marks.Add(new ValueMark(923,617,stats.partial+" of "+stats.wins+" prior extractions used estimated values."));
        return marks;
    }
}
