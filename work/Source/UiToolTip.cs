// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System.Drawing;
using System.Windows.Forms;

sealed class UiToolTip : ToolTip
{
    const TextFormatFlags Flags=TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|TextFormatFlags.WordBreak;

    public UiToolTip()
    {
        OwnerDraw=true;
        Popup+=Measure;
        Draw+=Paint;
    }

    static int Scale(int pixels,Control control)=>control.LogicalToDeviceUnits(pixels);
    static Font Face(Control control)=>UiFont.Pixels(Control.DefaultFont.SizeInPoints*control.DeviceDpi/72f);

    void Measure(object sender,PopupEventArgs e)
    {
        var target=e.AssociatedControl;
        if(target==null)return;
        using var graphics=target.CreateGraphics();
        using var font=Face(target);
        Size text=TextRenderer.MeasureText(graphics,GetToolTip(target),font,new Size(Scale(390,target),0),Flags);
        e.ToolTipSize=text+new Size(Scale(12,target),Scale(6,target));
    }

    static void Paint(object sender,DrawToolTipEventArgs e)
    {
        e.DrawBackground();
        e.DrawBorder();
        var target=e.AssociatedControl;
        if(target==null){e.DrawText(Flags);return;}
        using var font=Face(target);
        var text=Rectangle.Inflate(e.Bounds,-Scale(6,target),-Scale(3,target));
        TextRenderer.DrawText(e.Graphics,e.ToolTipText,font,text,SystemColors.InfoText,Flags);
    }
}
