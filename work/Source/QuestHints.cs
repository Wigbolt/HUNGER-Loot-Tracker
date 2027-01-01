// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

partial class Loot {
    readonly record struct QuestSlot(Rectangle Bounds,string Name);
    sealed record QuestUse(string Title,string Kind,int Units,bool Active);
    sealed record QuestHint(string Item,QuestUse[] Uses,long Owned,bool Partial){
        public bool Active=>Uses[0].Active;
        public bool Daily=>Uses[0].Kind=="daily";
        public long Required=>Uses.Where(u=>u.Active==Active).Sum(u=>(long)u.Units);
    }
    sealed class QuestIndex {
        readonly Dictionary<string,QuestUse[]> uses;
        public QuestIndex(IEnumerable<QuestGoal> goals,SetupOptions options=null){
            uses=goals.Where(q=>q.State!=QuestState.Done && (q.Id!=null || q.State==QuestState.Tracking))
                .SelectMany(q=>q.Items.Select(i=>(i.Key,use:new QuestUse(q.Name,
                    questIds.Value.GetValueOrDefault(q.Id??"")?.Kind,i.Value,q.State==QuestState.Tracking))))
                .Where(p=>options==null || options.ShowQuestKind(p.use.Kind))
                .GroupBy(p=>p.Key).ToDictionary(g=>g.Key,g=>g.Select(p=>p.use).OrderByDescending(u=>u.Active).ThenByDescending(u=>u.Kind=="daily").ToArray());
        }
        public bool Contains(string key)=>key!=null && uses.ContainsKey(key);
        public bool Daily(string key)=>uses[key][0].Kind=="daily";
        public bool Active(string key)=>uses[key][0].Active;
        public QuestHint Describe(string name,Storage general,Storage weapons){
            long total=0;
            foreach(var store in new[]{general,weapons})
                foreach(var (id,stock) in store.Slots)
                    if(store.Confirmed(id) && !store.Manual.Contains(id) && stock.Name==name)total+=stock.Units;
            return new(name,uses[name],total,!general.Complete || !weapons.Complete || general.Cached.Count+weapons.Cached.Count+general.Manual.Count+weapons.Manual.Count!=0);
        }
    }

    QuestIndex questHints;
    QuestIndicators questLayer;
    string hintProfile;
    long nextQuestLoad;
    bool QuestMarkersActive=>setup.AnyQuestIcons && QuestTrackingActive;
    bool QuestTrackingActive=>setup.QuestTracking && overlayEnabled && hud is {locked:true} && !NeedsCharacter &&
        !questDialog && !ending && !IsDisposed && Enabled && automatic.Checked;
    void SetQuestSlots(bool stash,IEnumerable<QuestSlot> slots){
        if(MarkersPaused || !QuestMarkersActive || gameWindow==IntPtr.Zero || GetForegroundWindow()!=gameWindow){
            questLayer?.Clear();
            return;
        }
        if(slots is ICollection<QuestSlot> {Count:0}){
            questLayer?.ClearSource(stash);
            return;
        }
        if(hintProfile!=CharacterRoot){
            hintProfile=CharacterRoot;
            questLayer?.Clear();
            questHints=null;
            nextQuestLoad=0;
        }
        if(questHints==null){
            if(Environment.TickCount64<nextQuestLoad)return;
            try{questHints=new QuestIndex(ReadGoals(Path.Combine(hintProfile,"quests.json")),setup);}
            catch(Exception e) when(e is IOException or UnauthorizedAccessException or InvalidDataException or System.Text.Json.JsonException){
                nextQuestLoad=Environment.TickCount64+10000;
                questLayer?.Clear();
                WriteLog("Quest hints unavailable "+e.GetType().Name);
                return;
            }
        }
        var visible=slots.Where(s=>questHints.Contains(s.Name)).Distinct().ToArray();
        if(visible.Length==0){questLayer?.ClearSource(stash);return;}
        ListenForWheel(true);
        questLayer??=new(this);
        questLayer.UpdateSlots(stash,visible,questHints);
    }

    static bool SameStashTarget(QuestSlot before,QuestSlot next)=>
        before.Name==next.Name && before.Bounds.Left==next.Bounds.Left &&
        before.Bounds.Width==next.Bounds.Width &&
        Math.Abs(before.Bounds.Top-next.Bounds.Top)<=Math.Ceiling(before.Bounds.Height/106d) &&
        Math.Abs(before.Bounds.Bottom-next.Bounds.Bottom)<=Math.Ceiling(before.Bounds.Height/106d);

    static void StabilizeStash(QuestSlot[] before,QuestSlot[] next){
        // Normalize the whole visible page, not just the hovered cell. A new
        // name or a genuine scroll must never inherit the old coordinates.
        for(int i=0;i<next.Length;i++){
            foreach(var prior in before){
                if(!SameStashTarget(prior,next[i]))continue;
                next[i]=prior;
                break;
            }
        }
        Array.Sort(next,(a,b)=>a.Bounds.Top!=b.Bounds.Top?a.Bounds.Top.CompareTo(b.Bounds.Top):
            a.Bounds.Left.CompareTo(b.Bounds.Left));
    }

    sealed class QuestIndicators:Glass {
        readonly Loot owner;
        readonly QuestCard card=new();
        readonly Timer hoverTimer=new(){Interval=40};
        QuestIndex index;
        QuestSlot[] slots=[];
        QuestSlot target;
        bool stash;
        long since,leftAt;
        Storage lastGeneral,lastWeapons;
        public QuestIndicators(Loot owner){
            this.owner=owner;
            hoverTimer.Tick+=(_,_)=>Follow();
        }
        long lostAt;
        public bool ScrollCard(Point p)=>card.Visible && card.CanScroll && card.Bounds.Contains(p);
        public Rectangle Cover=>card.Visible?card.Bounds:Rectangle.Empty;
        public bool Following(Rectangle slot,Point pointer)=>!stash && card.Visible && target.Bounds==slot &&
            (card.Bounds.Contains(pointer) || (!slot.Contains(pointer) && (leftAt==0 || Environment.TickCount64-leftAt<320)));
        public void ClearSource(bool storage){
            if(stash!=storage)return;
            if(card.Visible){
                if(lostAt==0)lostAt=Environment.TickCount64;
                if(Visible)Hide();
                return;
            }
            Clear();
        }
        public void Clear(){
            hoverTimer.Stop();
            lostAt=leftAt=0;
            target=default;slots=[];
            if(card.Visible)card.Hide();
            if(Visible)Hide();
        }
        public void UpdateSlots(bool storage,QuestSlot[] next,QuestIndex hints){
            if(card.Pressed)return;
            lostAt=0;
            if(storage)StabilizeStash(stash && index==hints?slots:[],next);
            if(Visible && index==hints && storage==stash && slots.SequenceEqual(next))return;
            if(index!=hints || stash!=storage || !next.Contains(target)){
                if(card.Visible)card.Hide();
                target=default;
            }
            index=hints;stash=storage;slots=next;
            var bounds=slots.Select(s=>MarkBox(s.Bounds,stash,index.Daily(s.Name))).Aggregate(Rectangle.Union);
            var region=new Region();
            region.MakeEmpty();
            foreach(var slot in slots){
                var r=MarkBox(slot.Bounds,stash,index.Daily(slot.Name));
                r.Offset(-bounds.Left,-bounds.Top);
                region.Union(r);
            }
            Region=region;
            PresentTraderLayer(this,bounds);
            hoverTimer.Start();
        }
        void Follow(){
            if(!owner.QuestMarkersActive || owner.gameWindow==0 || GetForegroundWindow()!=owner.gameWindow ||
                owner.hintProfile!=CharacterRoot || owner.questHints!=index){Clear();return;}
            var cursor=Cursor.Position;
            long now=Environment.TickCount64;
            if(card.Pressed)return;
            if(lostAt!=0){
                if(now-lostAt>=320)Clear();
                return;
            }
            if(card.Visible && card.Bounds.Contains(cursor)){leftAt=0;return;}
            var hit=Array.Find(slots,s=>s.Bounds.Contains(cursor));
            if(Control.MouseButtons!=MouseButtons.None){
                target=default;card.Hide();return;
            }
            if(hit!=target && card.Visible){
                if(leftAt==0)leftAt=now;
                if(now-leftAt<320)return;
            }
            leftAt=0;
            if(hit!=target){
                target=hit;since=now;
                card.Hide();
            }
            if(hit==default){if(card.Visible)card.Hide();return;}
            if(now-since<240)return;
            if(card.Visible && lastGeneral==owner.storage && lastWeapons==owner.weaponStorage)return;
            lastGeneral=owner.storage;
            lastWeapons=owner.weaponStorage;
            card.Place(target.Bounds,index.Describe(target.Name,lastGeneral,lastWeapons),Screen.FromPoint(cursor).Bounds,
                stash?Rectangle.Empty:QuestLootBounds(new(88,168,36,36)));
        }
        protected override void OnPaint(PaintEventArgs e){
            foreach(var slot in slots){
                var r=MarkBox(slot.Bounds,stash,index.Daily(slot.Name));
                r.Offset(-Left,-Top);
                PaintMark(e.Graphics,r,index.Active(slot.Name),index.Daily(slot.Name));
            }
        }
        protected override void Dispose(bool disposing){
            if(disposing){hoverTimer.Dispose();card.Dispose();}
            base.Dispose(disposing);
        }
    }
}
