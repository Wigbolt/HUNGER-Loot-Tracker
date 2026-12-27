// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
// Copyright (C) 2026 Wigbolt
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using System.Collections.Generic;
partial class Loot {
    Form DeletePrompt(Expedition run)
    {
        var dialog=ReportWindow("Delete expedition",560,264);
        dialog.Paint+=delegate(object sender,PaintEventArgs e) {
            var g=e.Graphics;
            AtlasTitle(g,"Delete this expedition?",new(24,16,512,41),28);
            DashBox(g,new(24,68,512,54),AtlasRail,AtlasRule);
            AtlasText(g,RunStamp(run,true)+"   ·   "+run.result,new(38,68,275,54),15,AtlasPaper);
            AtlasMoney(g,run.value,new(315,68,205,54),17,true);
            DashText(g,"This removes the raid, its PNG and saved loot details.",new(24,134,512,26),16,AtlasPaper);
            DashText(g,"Stats will update. Diagnostic logs stay on disk.",new(24,160,512,25),15,AtlasSoft);
        };
        var cancel=ReportButton(dialog,"Cancel",209,205,145,true);
        cancel.DialogResult=DialogResult.Cancel;
        dialog.CancelButton=cancel;
        dialog.AcceptButton=cancel;
        dialog.ActiveControl=cancel;
        ReportButton(dialog,"Delete raid",366,205,170).DialogResult=DialogResult.Yes;
        return dialog;
    }
    void DeleteExpedition(Form owner,Expedition run)
    {
        if(ending || !journal.Contains(run))return;
        if(journalError){
            // The old selection must never authorize deletion from the refreshed list.
            RefreshJournal();
            if(owner?.Visible==true)MessageBox.Show(owner,journalError?
                "History is still unavailable. Nothing was deleted. Try again later.":
                "History refreshed. Nothing was deleted. Select the expedition again to delete it.",
                "Expedition history");
            return;
        }
        using(var prompt=DeletePrompt(run))
            if(prompt.ShowDialog(owner)!=DialogResult.Yes) return;
        try { RemoveSavedRun(run); }
        catch(Exception ex) { MessageBox.Show(owner,ex.Message,"Could not delete expedition"); }
        finally { RefreshJournal(); }
    }
    void PreviewGains()
    {
        if(!hud.Visible) hud.Show();
        gain.Stop();
        gain.Pop(hud,23,"Coins",true);
        gain.Pop(hud,50,"Shambler Hand",true);
    }
}
