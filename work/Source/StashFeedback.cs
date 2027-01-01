// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Windows.Forms;

partial class Loot {
    sealed partial class BuddyPanel {
        ScanFeedback scan;
        public void ResetFeedback()=>scan=default;
    }

    // Advance on existing shortcut updates only. No timer, capture or extra window.
    struct ScanFeedback {
        int confirmed,used,capacity,added;
        long started;
        float from,fill,sweep;
        bool paused,done,saved;
        public bool Cached {get;private set;}
        public string Label {get;private set;}
        public bool Complete=>done;
        public int Added=>added;
        public string Hint {get;private set;}
        public static string ReadHint(string blocked,string source)=>blocked switch{
            // A missing thumb alone doesn't prove that a tooltip is covering it.
            "Uncover scrollbar"=>"Check scrollbar",
            "Check capacity badge" when source=="OCR unavailable"=>"Can't read badge · No OCR",
            _=>blocked
        };
        public bool Update(Storage s,bool verifying,long now,bool marked=false,bool weapons=false,bool reviewReady=false,bool conflict=false,string blocked=null){
            // A capture retry can start before a new storage frame arrives.
            verifying|=blocked!=null;
            bool restored=s.SavedScan && !verifying;
            int count=restored?s.Used:s.Slots.Count-s.Cached.Count;
            bool cached=s.Cached.Count>0;
            bool complete=s.Used>0 && s.Complete && !cached && !verifying;
            bool reset=capacity!=s.Capacity || used!=s.Used || count<confirmed || restored!=saved;
            string hint=blocked??(complete || restored || verifying || s.Used==0?null:
                conflict?"Price uncertain":!reviewReady?"Scroll to auto-scan":!marked?"Find red ! slots":
                weapons?"Hover or F8 review":"Hover to verify");
            if(hint=="Check capacity badge")hint="Check badge";
            if(hint=="Can't read badge · No OCR")hint="OCR unavailable";
            bool changed=reset || count!=confirmed || paused!=verifying || cached!=Cached || complete!=done || Hint!=hint;
            float target=s.Used>0?(float)count/s.Used:0;
            if(verifying || (reset && !complete)){
                added=0;
                fill=target;
            }else if(reset || count>confirmed){
                added=reset?count:count-confirmed;
                from=reset?0:fill;
                started=now;
            }
            if(added>0){
                float t=Math.Clamp((now-started)/420f,0,1);
                float next=target-(target-from)*(1-t)*(1-t);
                if(next!=fill){fill=next;changed=true;}
                if(complete){
                    float phase=Math.Clamp((now-started)/850f,0,1);
                    if(phase!=sweep){sweep=phase;changed=true;}
                }
                if(now-started>=(complete?850:1000)){added=0;changed=true;}
            }
            if(!changed)return false;
            confirmed=count;used=s.Used;capacity=s.Capacity;paused=verifying;Cached=cached;done=complete;
            Hint=hint;
            saved=restored;
            Label=saved?$"{used}/{used} saved":done?"Scan complete":paused?(used==0?"Checking…":$"{count} / {used} …"):used==0?"Empty":
                added>0?$"{used-count} left":$"{count}/{used}  ·  {used-count} left";
            return true;
        }

        public void Draw(Graphics g,Rectangle bounds,Font font,float scale){
            var green=Color.FromArgb(78,232,114);
            bool success=done || added>0;
            var ink=success?green:AtlasGold;
            int pad=Math.Max(1,(int)(6*scale));
            var text=bounds;
            text.Height-=pad;
            if(Hint!=null){
                text.Height=(int)(bounds.Height*.46f);
                var line=new Rectangle(bounds.Left,text.Bottom,bounds.Width,(int)(bounds.Height*.34f));
                if(Hint=="Hover to verify"){
                    int w=TextRenderer.MeasureText(g,Hint,font,Size.Empty,TextFormatFlags.NoPadding).Width;
                    int badge=line.Height;
                    line.X+=Math.Max(0,(line.Width-w-badge-pad)/2);
                    var alert=new Rectangle(line.Left,line.Top,badge,badge);
                    using var red=new SolidBrush(Color.FromArgb(179,49,41));
                    g.FillEllipse(red,alert);
                    TextRenderer.DrawText(g,"!",font,alert,Color.White,AtlasFlags|TextFormatFlags.HorizontalCenter);
                    line.X+=badge+pad;
                    line.Width=bounds.Right-line.X;
                    TextRenderer.DrawText(g,Hint,font,line,AtlasPaper,AtlasFlags);
                }else TextRenderer.DrawText(g,Hint,font,line,AtlasGold,AtlasFlags|TextFormatFlags.HorizontalCenter);
            }
            if(success){
                int left=bounds.Left+pad,mid=text.Height/2;
                using var pen=new Pen(green,Math.Max(1.5f,2.4f*scale));
                var old=g.SmoothingMode;
                g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.DrawLine(pen,left,mid,left+4*scale,mid+4*scale);
                g.DrawLine(pen,left+4*scale,mid+4*scale,left+13*scale,mid-6*scale);
                g.SmoothingMode=old;
                text.X+=4*pad;text.Width-=4*pad;
                if(!done){
                    TextRenderer.DrawText(g,"+"+added,font,text,green,AtlasFlags);
                    text.X+=7*pad;text.Width-=7*pad;
                }
            }
            TextRenderer.DrawText(g,Label,font,text,done?green:AtlasPaper,AtlasFlags|TextFormatFlags.HorizontalCenter);
            var rail=new Rectangle(bounds.Left,bounds.Bottom-(Hint==null?2*pad:pad+1),bounds.Width,Math.Max(2,(int)(3*scale)));
            using var track=new SolidBrush(Color.FromArgb(70,65,56));
            using var bar=new SolidBrush(ink);
            g.FillRectangle(track,rail);
            rail.Width=(int)Math.Round(rail.Width*fill);
            if(rail.Width>0)g.FillRectangle(bar,rail);
            if(done && added>0 && rail.Width>0){
                int width=Math.Max(4,bounds.Width/6);
                int x=rail.Left-width+(int)((bounds.Width+width)*sweep);
                var glint=Rectangle.Intersect(rail,new Rectangle(x,rail.Top,width,rail.Height));
                if(glint.Width>0)g.FillRectangle(Brushes.Honeydew,glint);
            }
        }
    }
}
