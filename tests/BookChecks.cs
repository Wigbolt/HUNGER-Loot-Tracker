// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;
using System.Linq;
using System.IO;
using System.Windows.Forms;

partial class Loot {
    public static int CheckBook(string path){
        Init();LoadDigits();
        using(var shade=new BookShade())shade.CheckShield();
        var handle=products.First(p=>p.name=="Sturdy Axe Handle");
        using(var book=new RecipeBook(handle))book.CheckPage(path);
        using(var book=new RecipeBook(null))book.CheckPlanner(path);
        setup.Hidden=new[]{"Gunsmith"};
        visibleRecipes=FilterRecipes(setup);
        using(var book=new RecipeBook(null))book.CheckFilter();
        return 0;
    }
    sealed partial class BookShade {
        public void CheckShield(){
            var click=Message.Create(Handle,0x21,IntPtr.Zero,IntPtr.Zero);
            WndProc(ref click);
            if(click.Result!=(IntPtr)4 || (CreateParams.ExStyle & 0x20)!=0 ||
                !Bounds.Contains(Screen.PrimaryScreen.Bounds) || Opacity<=0)
                throw new Exception("Click shield");
            Console.WriteLine("PASS full-screen shade rejects mouse activation and click-through style");
        }
    }
    sealed partial class RecipeBook {
        public void CheckPage(string path){
            CheckCloseKeys();
            foreach(var size in new[]{new Size(1920,1080),new Size(2560,1440),new Size(2304,1440),new Size(5120,1440)}){
                float factor=BookScale(size);
                if(Math.Abs(factor/Math.Min(size.Width/1600f,size.Height/900f)-.7f)>.001f)
                    throw new Exception("Book scale "+size);
                var center=new Point((int)((JobBox(2).X+40)*factor),(int)((JobBox(2).Y+20)*factor));
                if(!JobBox(2).Contains((int)(center.X/factor),(int)(center.Y/factor)))
                    throw new Exception("Scaled profession hit area");
            }
            if(names.Length!=4 || !scoped)throw new Exception("Handle recipes");
            ClickAt(new Point(420,TopRow+Row*Array.IndexOf(names,"Jager")+10));
            if(names[selected]!="Jager")throw new Exception("Row selection");
            using var bmp=new Bitmap(ClientSize.Width,ClientSize.Height);
            DrawToBitmap(bmp,ClientRectangle);
            int total=0;
            for(int j=0;j<jobs.Length;j++){
                ClickAt(JobBox(j).Location);
                total+=names.Length;
                if(names.Length==0 || names.Any(n=>Catalog.Recipes[n].Job!=jobs[j]) ||
                    !names.SequenceEqual(names.OrderBy(n=>Catalog.Recipes[n].Level).ThenBy(n=>n,StringComparer.OrdinalIgnoreCase)))
                    throw new Exception("Level order "+jobs[j]);
                if(jobs[j]=="Cook"){
                    if(names[0]!="Stewed Apple" || names[^1]!="Remy of Barbados")throw new Exception("Cook order");
                    DrawToBitmap(bmp,ClientRectangle);
                    bmp.Save(path,System.Drawing.Imaging.ImageFormat.Png);
                    ScrollRows(7);
                    if(first!=7 || selected!=0)throw new Exception("Scrolling changed selection");
                }
            }
            if(total!=all.Length)throw new Exception("Missing profession");
            ClickAt(ItemBox.Location);
            if(!scoped || names.Length!=4)throw new Exception("Return to source");
            Console.WriteLine($"PASS {jobs.Length} professions sorted by level, {total} recipes");
            ClickAt(AllBox.Location);
            if(names.Length!=Catalog.Recipes.Count)throw new Exception("All recipes");
            SelectRow(names.Length-1);
            if(first+PageSize!=names.Length)throw new Exception("Paging");
            search.Text="axe handle";
            if(names.Length!=4)throw new Exception("Ingredient search");
            search.Text="ceramic armour plate";
            if(!names.Contains("Ceramic Armour Plate"))throw new Exception("Output search");
            search.Text="xyzzy";
            if(names.Length!=0)throw new Exception("Empty search");
            DrawToBitmap(bmp,ClientRectangle);
            Console.WriteLine($"PASS {all.Length} recipes, selection, paging, empty and filtered search");
        }
        public void CheckPlanner(string path){
            var dir=Path.GetDirectoryName(Path.GetFullPath(path));
            savePath=Path.Combine(dir,"test-"+Guid.NewGuid()+".json");
            int links=0,priced=0,profits=0,losses=0;
            foreach(string name in all){
                var r=Catalog.Recipes[name];
                Navigate(r.Job);
                SelectRow(Array.IndexOf(names,name));
                if(PartY+PartH*(r.Parts.Count+1)+34>batch.Bounds.Top-12 || TrackBox.Bottom>718-30)
                    throw new Exception("F6 spacing "+name);
                var quote=Estimate(name,new Plan(3));
                if(quote.Difference>0)profits++;
                if(quote.Difference<0)losses++;
                if(quote.Difference!=null)priced++;
                else Console.WriteLine("Incomplete prices "+name);
                if(quote.Output!=ValueOf(name)*3 || quote.Cost!=Estimate(name,new Plan()).Cost*3)
                    throw new Exception("Plan units "+name);
                foreach(var k in r.Parts.Keys.Where(all.Contains)){
                    Navigate(r.Job);
                    SelectRow(Array.IndexOf(names,name));
                    ClickAt(new Point(930,PartY+PartH*Array.IndexOf(r.Parts.Keys.ToArray(),k)+10));
                    if(names[selected]!=k)throw new Exception("Link "+k);
                    ClickAt(BackBox.Location);
                    if(names[selected]!=name)throw new Exception("Back "+name);
                    links++;
                }
            }
            Console.WriteLine($"Vendor estimates: {profits} profitable, {losses} losses, {priced-profits-losses} break-even");
            if(ValueOf("missing product")!=null || links==0)throw new Exception("Catalog");
            Navigate("Cook");
            SelectRow(Array.IndexOf(names,"Apple Pie"));
            ClickAt(batch.Plus.Location);
            ClickAt(TrackBox.Location);
            ClickAt(new Point(900,PartY+2));
            if(names[selected]!="Fine Cinnamon")throw new Exception("Apple Pie link");
            ClickAt(BackBox.Location);
            if(Current(names[selected]).Crafts!=2)throw new Exception("Batch lost");
            SelectRow(Array.IndexOf(names,"Fresh Baguette"));
            ClickAt(TrackBox.Location);
            wishes.Clear();
            LoadWishlist(savePath);
            if(needed["Flour"]!=12 || wishes.Count!=2)throw new Exception("Wishlist aggregation");
            ClickAt(MaterialTab.Location);
            if(!names.Contains("Flour"))throw new Exception("Materials");
            using var bmp=new Bitmap(ClientSize.Width,ClientSize.Height);
            DrawToBitmap(bmp,ClientRectangle);
            bmp.Save(Path.Combine(dir,"materials.png"),System.Drawing.Imaging.ImageFormat.Png);
            ClickAt(WishTab.Location);
            SelectRow(Array.IndexOf(names,"Apple Pie"));
            DrawToBitmap(bmp,ClientRectangle);
            bmp.Save(Path.Combine(dir,"calculator.png"),System.Drawing.Imaging.ImageFormat.Png);
            int sx=(int)Math.Round(batch.Center(15)*zoom),sy=(int)Math.Round((batch.Bounds.Y+17)*zoom);
            OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,sx,sy,0));
            Capture=false;
            var fifteen=Current("Apple Pie");
            if(fifteen.Crafts!=15 || Estimate("Apple Pie",fifteen).Difference!=15*Estimate("Apple Pie",new Plan()).Difference)
                throw new Exception("Batch slider totals");
            DrawToBitmap(bmp,ClientRectangle);
            bmp.Save(Path.Combine(dir,"batch15.png"),System.Drawing.Imaging.ImageFormat.Png);
            ClickAt(batch.Max.Location);
            if(Current("Apple Pie").Crafts!=50)throw new Exception("Max batch");
            if(Estimate("Apple Pie",fifteen).Difference!=2475 || Estimate("Spoiled Rum",fifteen).Difference!=-15)
                throw new Exception("Unexpected recipe prices");
            SetCrafts("Apple Pie",2);
            ClickAt(batch.Plus.Location);
            ClickAt(TrackBox.Location);
            if(needed["Flour"]!=16 || wishes["Apple Pie"]!=new Plan(3))throw new Exception("Update plan");
            ClickAt(TrackBox.Location);
            if(needed["Flour"]!=4 || names.Length!=1)throw new Exception("Remove plan");
            ClickAt(TrackBox.Location);
            if(needed.Count!=0 || wishes.Count!=0)throw new Exception("Stale star");
            Navigate("Cook");
            SelectRow(Array.IndexOf(names,"Spoiled Rum"));
            SetCrafts("Spoiled Rum",15);
            DrawToBitmap(bmp,ClientRectangle);
            bmp.Save(Path.Combine(dir,"loss15.png"),System.Drawing.Imaging.ImageFormat.Png);
            ClickAt(new Point(751,TopRow+(selected-first)*Row+Row/2));
            if(!wishes.ContainsKey("Spoiled Rum"))throw new Exception("Click star");
            ClickAt(batch.Max.Location);
            ClickAt(RemoveBox.Location);
            if(wishes.Count!=0)throw new Exception("Remove modified plan");
            var large=all.First(k=>Catalog.Recipes[k].Parts.Count==5);
            Navigate(Catalog.Recipes[large].Job);
            SelectRow(Array.IndexOf(names,large));
            SetCrafts(large,50);
            if(PartY+PartH*6+34>batch.Bounds.Top)throw new Exception("Batch overlaps output");
            DrawToBitmap(bmp,ClientRectangle);
            bmp.Save(Path.Combine(dir,"five.png"),System.Drawing.Imaging.ImageFormat.Png);
            Navigate("Outfitter");
            SelectRow(Array.IndexOf(names,"Ludwig's Drumcase"));
            DrawToBitmap(bmp,ClientRectangle);
            bmp.Save(Path.Combine(dir,"Drumcase-F6.png"),System.Drawing.Imaging.ImageFormat.Png);
            CheckIngredientActions(dir,bmp);
            File.Delete(savePath);
            Console.WriteLine($"PASS {links} links, {priced}/{all.Length} priced, wishlist saved, updated and removed");
        }
        void CheckIngredientActions(string dir,Bitmap bmp){
            int count=0;
            foreach(string n in all){
                Navigate(Catalog.Recipes[n].Job);
                SelectRow(Array.IndexOf(names,n));
                int y=PartY;
                foreach(string part in Catalog.Recipes[n].Parts.Keys){
                    var point=new Point(925,y+20);
                    if(TargetKey(point)!=Pin+part)throw new Exception("Right-click "+part);
                    ClickAt(point);
                    if((Detail??names[selected])!=part)throw new Exception("Ingredient "+part);
                    ClickAt(BackBox.Location);
                    if(names[selected]!=n || Detail!=null)throw new Exception("Restore "+n);
                    y+=PartH;
                    count++;
                }
            }
            Navigate("Artificer");
            SelectRow(Array.IndexOf(names,"Cloth Armour Plate"));
            var cabinet=new Point(940,PartY+PartH+20);
            void Right(Point p)=>OnMouseClick(new MouseEventArgs(MouseButtons.Right,1,
                (int)Math.Round(p.X*zoom),(int)Math.Round(p.Y*zoom),0));
            void Confirm()=>ClickAt(new Point(popup.X+90,popup.Y+64));
            Right(cabinet);
            if(menuKey!=Pin+"Cabinet Handle")throw new Exception("Wrong material menu");
            DrawToBitmap(bmp,ClientRectangle);
            bmp.Save(Path.Combine(dir,"menu.png"),System.Drawing.Imaging.ImageFormat.Png);
            ClickAt(TrackBox.Location);
            if(menuKey!=null || wishes.Count!=0)throw new Exception("Outside click leaked");
            Right(cabinet);Confirm();
            LoadWishlist(savePath);
            if(needed["Cabinet Handle"]!=1)throw new Exception("Persistence");
            ClickAt(cabinet);
            if(Detail!="Cabinet Handle")throw new Exception("Cabinet Handle");
            DrawToBitmap(bmp,ClientRectangle);
            bmp.Save(Path.Combine(dir,"uses.png"),System.Drawing.Imaging.ImageFormat.Png);
            ClickAt(new Point(960,320));
            if(Detail!=null || names[selected]!="Cloth Armour Plate")throw new Exception("Reverse link");
            ClickAt(BackBox.Location);ClickAt(BackBox.Location);
            Right(new Point(417,TopRow+24));Confirm();
            if(wishes.Count!=2 || needed["Cabinet Handle"]!=1)throw new Exception("Duplicate demand");
            Right(cabinet);Confirm();
            if(wishes.Count!=1 || needed["Cabinet Handle"]!=1)throw new Exception("Lost recipe material");
            Right(TitleBox.Location+new Size(30,30));Confirm();
            if(needed.Count!=0)throw new Exception("Remove recipe");
            Right(new Point(936,PartY+20));Confirm();
            ClickAt(WishTab.Location);
            if(Detail!="Copper Filament" || wishes.ContainsKey("Copper Filament"))throw new Exception("Material vs recipe");
            ClickAt(TrackBox.Location);
            if(wishes.Count!=0 || needed.Count!=0)throw new Exception("Stale pin");
            Console.WriteLine($"PASS {count} ingredient rows, context actions, reverse link, overlapping wishes");
        }
        void CheckCloseKeys(){
            // Opening F6 may still be held when the search field takes focus.
            if(CloseOnRelease(Keys.F6,true,true) || CloseOnRelease(Keys.F6,false,true))
                throw new Exception("Opening F6 closed book");
            foreach(Keys key in new[]{Keys.Escape,Keys.F6}){
                if(CloseOnRelease(key,true,false) || CloseOnRelease(key,true,true) ||
                    !CloseOnRelease(key,false,true) || CloseOnRelease(key,false,true))
                    throw new Exception("Key release "+key);
            }
            bool Process(IntPtr target,Keys key,int msg){
                var input=Message.Create(target,msg,(IntPtr)key,IntPtr.Zero);
                return PreFilterMessage(ref input);
            }
            foreach(var target in new[]{Handle,search.Handle}){
                if(Process(target,Keys.A,0x100) || Process(IntPtr.Zero,Keys.Escape,0x100) ||
                    !Process(target,Keys.Escape,0x100) || !Process(target,Keys.Escape,0x101) ||
                    closingKey!=Keys.None || ReturnFocus)
                    throw new Exception("Recipe book keyboard routing");
            }
            Console.WriteLine("PASS book and search Escape routing, held keys, F6 release, unrelated input");
        }
        public void CheckFilter(){
            if(scoped || names.Length==0 || names.Any(n=>Catalog.Recipes[n].Job=="Gunsmith"))
                throw new Exception("Profession filter");
            Console.WriteLine("PASS unscoped lookup and hidden professions");
        }
    }
}
