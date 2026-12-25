// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Windows.Forms;

partial class Loot {
    sealed partial class TraderPanel {
        Form searchWindow;
        public bool Searching=>searchWindow!=null;

        void CancelSearch(){
            var window=searchWindow;
            searchWindow=null;
            window?.Dispose();
        }

        void BeginSearch(Rectangle screenBounds){
            if(Searching || Disposing || IsDisposed || screenBounds.Width<12 || screenBounds.Height<8)return;
            var game=GetForegroundWindow();
            if(!HungerFocused(game))return;
            GetWindowThreadProcessId(game,out var pid);
            var window=new Form {
                FormBorderStyle=FormBorderStyle.None,StartPosition=FormStartPosition.Manual,
                AutoScaleMode=AutoScaleMode.None,ShowInTaskbar=false,TopMost=true,
                Bounds=screenBounds,BackColor=Color.FromArgb(32,31,28)
            };
            var font=new Font("Segoe UI",Math.Clamp(screenBounds.Height*.48f,8,36),GraphicsUnit.Pixel);
            var input=new TextBox {
                BorderStyle=BorderStyle.None,BackColor=window.BackColor,ForeColor=Color.FromArgb(240,235,222),
                Font=font,Text=search,PlaceholderText="Find an item..."
            };
            int pad=Math.Max(4,screenBounds.Height/4);
            input.SetBounds(pad,(screenBounds.Height-input.PreferredHeight)/2,
                Math.Max(1,screenBounds.Width-2*pad),input.PreferredHeight);
            window.Controls.Add(input);
            window.Paint+=(_,e)=>{
                using var edge=new Pen(Color.FromArgb(239,180,94));
                e.Graphics.DrawRectangle(edge,0,0,window.ClientSize.Width-1,window.ClientSize.Height-1);
            };
            void PanelClosed(object sender,EventArgs e)=>CancelSearch();
            Disposed+=PanelClosed;
            window.Disposed+=(_,_)=>{
                Disposed-=PanelClosed;
                if(searchWindow==window)searchWindow=null;
                font.Dispose();
            };
            bool finishing=false;
            window.Deactivate+=(_,_)=>{
                if(!finishing && searchWindow==window)CancelSearch();
            };
            input.KeyDown+=(_,e)=>{
                if(e.KeyCode!=Keys.Enter && e.KeyCode!=Keys.Escape)return;
                e.SuppressKeyPress=true;
                if(finishing || searchWindow!=window)return;
                finishing=true;
                string text=input.Text.Trim();
                if(GetForegroundWindow()==window.Handle)ReturnToGame(game,pid);
                CancelSearch();
                if(e.KeyCode==Keys.Enter && !IsDisposed && !Disposing)ApplySearch(text);
            };
            searchWindow=window;
            window.ActiveControl=input;
            input.SelectAll();
            if(GetForegroundWindow()!=game){CancelSearch();return;}
            window.Show();
            if(searchWindow==window && !window.ContainsFocus)CancelSearch();
        }
    }
}
