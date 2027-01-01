// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
// Copyright (C) 2026 Wigbolt
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using System.Collections.Generic;
partial class Loot {
    static void SaveStyle(HudStyle style)
    {
        UserData.Write(StylePath,style.Encode());
    }
    void ShowSettings()
    {
        using(var dialog=SettingsWindow()) {
            if(dialog.ShowDialog(this)==DialogResult.Retry) SetDeveloper(true);
        }
    }
}
