// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
// Copyright (C) 2026 Wigbolt
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using System.Collections.Generic;
partial class Loot {
    static string FormatMoney(long amount)
    {
        return InventoryValuation.FormatMoney(amount);
    }
    static string DisplayLabel(Size size)
    {
        float s=DisplayScale(size);
        string status=s==0?"Unsupported":size==new Size(2560,1440)?"Native":
            size==new Size(1920,1080)||size==new Size(3840,2160)?"Beta":"Experimental";
        return size.Width+" × "+size.Height+"   /   "+status;
    }
    static string PartyLabel(int size)
    {
        return size==1?"Solo":size==2?"Duo":size==3?"Trio":"";
    }
    static string RunStamp(Expedition run,bool detailed=false)
    {
        DateTime date;
        return run.id.Length>=19 && DateTime.TryParseExact(run.id.Substring(4,15),"yyyyMMdd-HHmmss",
            System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out date)
            ?date.ToString(detailed?"dd MMM yyyy   HH:mm:ss":"dd MMM   HH:mm",System.Globalization.CultureInfo.InvariantCulture):run.id;
    }
}
