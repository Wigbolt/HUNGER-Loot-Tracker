// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.IO;
using System.Linq;

partial class Loot {
    public static void CheckWishlistPanel(){
        if(products.Count==0)Init();
        if(!Path.GetFullPath(WishlistPath).StartsWith(AppContext.BaseDirectory,StringComparison.OrdinalIgnoreCase)
            || File.Exists(WishlistPath))throw new Exception("Fresh isolated wishlist required");
        var prior=(wishes,needed,wishReadError,setup.MyStash,setup.Market,setup.Hidden);
        try{
            setup.MyStash=true;setup.Market=false;setup.Hidden=[];
            int failed=0;
            foreach(bool materials in new[]{false,true}){
                wishes=new();needed=new();wishReadError=false;
                using var book=new RecipeBook(products.First(p=>p.name=="Sturdy Axe Handle"));
                try{book.CheckEmptyPin(materials);}
                catch(IndexOutOfRangeException){Console.WriteLine($"FAIL empty material menu, Materials={materials}");failed++;}
            }
            wishes=new();needed=new();
            using var owner=new PreviewLauncher();
            owner.storage=new Storage{Capacity=255,Seen=DateTime.Now};
            using var atlas=new AtlasBook(owner){Size=new Size(1100,750)};
            failed+=atlas.CheckMaterialCount();
            if(failed!=0)throw new Exception($"Wishlist failures: {failed}");
        }finally{
            (wishes,needed,wishReadError,setup.MyStash,setup.Market,setup.Hidden)=prior;
            File.Delete(WishlistPath);
        }
    }

    sealed partial class RecipeBook {
        public void CheckEmptyPin(bool materials){
            ClickAt((materials?MaterialTab:WishTab).Location);
            if(names.Length!=0||material==null)throw new Exception("Expected empty source list");
            void Toggle(){
                ShowMenu(ItemBox.Location);
                if(menuKey!=Pin+material)throw new Exception("Missing material action");
                ClickAt(new Point(popup.X+20,popup.Y+60));
            }
            Toggle();
            if(names.Length!=1||Detail!=material||selected!=0)throw new Exception("First pin not selected");
            Toggle();
            if(names.Length!=0||Detail!=null||wishes.Count!=0)throw new Exception("Last pin not removed");
            SelectRow(1);
            ClickAt(TrackBox.Location);
            using(var frame=new Bitmap(1430,802))
            using(var g=Graphics.FromImage(frame))PaintPage(g);
            search.Text="unmatched-query";
            foreach(bool added in new[]{true,false}){
                Toggle();
                if(names.Length!=0||search.Text!="unmatched-query"||wishes.ContainsKey(Pin+material)!=added)
                    throw new Exception("Empty filtered list changed");
            }
            Console.WriteLine($"PASS empty pin add/remove, Materials={materials}");
        }
    }

    sealed partial class AtlasBook {
        public int CheckMaterialCount(){
            OpenAssistant();
            assistant.Filter=CraftFilter.All;
            query.Text="a";
            ScrollList(2);
            if(!Wide||offset!=2)throw new Exception("Expected scrolled wide list");
            SelectItem(rows[offset+1]);
            var before=(query.Text,detail,offset);
            int failed=0;
            foreach(bool added in new[]{true,false}){
                // Start removal with a populated counter even if adding failed to refresh it.
                if(!added)Reload(true);
                Wish(detail,false);
                Sync();
                if(saveFailed||wishes.ContainsKey(detail)!=added||before!=(query.Text,detail,offset))
                    throw new Exception("Wide wishlist navigation changed");
                if(targets.Count!=needed.Count||added!=(targets.Count>0))failed++;
                Console.WriteLine($"Wide added={added} Materials={targets.Count} expected={needed.Count}");
            }
            return failed;
        }
    }
}
