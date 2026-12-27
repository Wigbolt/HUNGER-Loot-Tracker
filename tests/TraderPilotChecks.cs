// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

partial class Loot {
    sealed class PilotFixture:HttpMessageHandler {
        public int Reads,Writes;
        public string Last,Alias;
        public bool Offline;
        public HttpStatusCode? Failure;
        public string Response;
        public TaskCompletionSource<HttpResponseMessage> Hold;
        public int Attempts;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken cancel){
            if(req.Headers.Authorization!=null||req.RequestUri.AbsolutePath!="/v2/quotes")
                throw new Exception("Expected public v2 client without credentials");
            bool identified=req.Headers.Contains("X-Buddy-Source");
            if(identified!=(req.Method==HttpMethod.Post))throw new Exception("Only posts may include a source");
            if(identified)Alias=req.Headers.GetValues("X-Buddy-Source").Single();
            if(identified)Attempts++;
            if(Hold!=null)return Hold.Task;
            if(Offline)throw new HttpRequestException();
            if(Failure is HttpStatusCode code){
                var response=new HttpResponseMessage(code);
                if(code==HttpStatusCode.TooManyRequests)
                    response.Headers.RetryAfter=new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromMinutes(4));
                return Task.FromResult(response);
            }
            if(req.Method==HttpMethod.Post){
                Writes++;
                Last=req.Content.ReadAsStringAsync(cancel).GetAwaiter().GetResult();
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Created));
            }
            Reads++;
            var json=JsonSerializer.Serialize(new[]{new PilotResult("Louis",4,DateTimeOffset.UtcNow.AddMinutes(12).ToUnixTimeSeconds(),
                110,2,[new(PilotItem("Gold Key"),5,8887,2)])},JsonSerializerOptions.Web);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(Response??json)});
        }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll",EntryPoint="SendMessageW")]
    static extern IntPtr SendIntroCommand(IntPtr window,int message,IntPtr command,IntPtr data);

    [System.Runtime.InteropServices.DllImport("user32.dll",EntryPoint="WindowFromPoint")]
    static extern IntPtr CommunityHit(Point point);

    // Exercise WinForms dialog processing locally, without sending input to the desktop.
    static void CheckCommunityKeys(Form options,TraderPilot client,string folder,bool cancel){
        bool Key(Keys key){
            var control=options.ActiveControl;
            var message=Message.Create(control.Handle,0x100,(IntPtr)key,IntPtr.Zero);
            return control.PreProcessMessage(ref message);
        }
        var radios=options.Controls.OfType<RadioButton>().OrderBy(b=>b.Top).ToArray();
        int target=cancel?2:1;
        for(int i=1;i<=target;i++)
            if(!Key(Keys.Down) || options.ActiveControl!=radios[i] || !radios[i].Checked || client.Mode!=0)
                throw new Exception("Arrow must change only the displayed choice");
        if(!Key(cancel?Keys.Escape:Keys.Enter) ||
            options.DialogResult!=(cancel?DialogResult.Cancel:DialogResult.OK))
            throw new Exception("Community keyboard dismissal");
        using var reopened=new TraderPilot(folder,new HttpClient(new PilotFixture()));
        if(client.Mode!=(cancel?0:1) || reopened.Mode!=client.Mode)
            throw new Exception("Community choice after keyboard dismissal");
    }

    static void CheckCommunitySettings(){
        string folder=Directory.CreateTempSubdirectory("buddy-settings-").FullName;
        using var app=new Loot();
        using var client=app.pilot=new TraderPilot(folder,new HttpClient(new PilotFixture()));
        using var settings=app.SettingsWindow();
        CheckSetupViewport(settings,724);
        using var timer=new System.Windows.Forms.Timer{Interval=80};
        int step=0;
        string error=null;
        timer.Tick+=delegate{
            timer.Stop();
            try{
                var editor=settings.OwnedForms.Single();
                if(editor.OwnedForms.Length==0){
                    var link=editor.Controls.OfType<Button>().Single(b=>b.Text=="Community prices");
                    if(!link.CanSelect)throw new Exception("Community prices button blocked");
                    timer.Start();
                    link.PerformClick();
                    return;
                }
                var options=editor.OwnedForms.Single();
                var selected=options.Controls.OfType<RadioButton>().OrderBy(b=>b.Top).ElementAt(client.Mode);
                if(options.ActiveControl!=selected || !selected.Checked)
                    throw new Exception("Community focus must start on the current choice");
                if(step>=4)CheckCommunityKeys(options,client,folder,step==4);
                else{
                    var apply=options.Controls.OfType<Button>().Single(b=>b.Text=="Apply");
                    var radio=options.Controls.OfType<RadioButton>().OrderBy(b=>b.Top).ElementAt(new[]{2,1,0,2}[step]);
                    foreach(Control c in new Control[]{radio,apply})
                        if(CommunityHit(c.PointToScreen(new Point(12,c.Height/2)))!=c.Handle)
                            throw new Exception("Community prices covered at "+c.Text);
                    radio.PerformClick();
                    if(step==3)options.Close();else apply.PerformClick();
                    if(client.Mode!=new[]{2,1,0,0}[step])throw new Exception("Apply or cancel lost choice");
                }
                if(++step<6){timer.Start();return;}
            }catch(Exception e){error=e.Message;}
            foreach(var editor in settings.OwnedForms){
                foreach(var child in editor.OwnedForms)child.Close();
                editor.Close();
            }
            settings.Close();
        };
        settings.Shown+=delegate{
            timer.Start();
            settings.Controls.OfType<Button>().Single(b=>b.Text=="Trading Post").PerformClick();
        };
        settings.ShowDialog();
        Directory.Delete(folder,true);
        if(error!=null || step!=6)throw new Exception(error??"Skipped community settings");
        Console.WriteLine("PASS Settings > Trading Post > Community prices hit testing, Apply, cancel and keyboard");
    }

    // Synthetic snapshots and in-process HTTP handlers only. No user overrides or dialogs.
    internal static void CheckCommunityOffline(){
        Init();
        var visit=new TraderSnapshot(DateTimeOffset.Now,"Recording","Louis",4,null,
            [new("Items",1,"Bronze Key",5,582),new("Items",2,"Silver Key",5,1594),new("Items",3,"Gold Key",5,3238)],
            [new("Stock",1,"Gold Key",5,10957)]);
        CheckTraderPilot([visit]);
        CheckSyncRecovery(visit);
        CheckLockedWithdrawal();
        CheckPendingUpgrades(visit);
        CheckLockedOutbox(visit);
        CheckLegacyOutbox(visit);
    }

    static void CheckLockedOutbox(TraderSnapshot sample){
        foreach(var scenario in new[]{"write","read","dispose","revoke","expired"}){
            using var wire=new PilotFixture{Failure=HttpStatusCode.TooManyRequests};
            var clock=new SyncClock();
            var tmp=Directory.CreateTempSubdirectory("buddy-locked-queue-").FullName;
            string path=Path.Combine(tmp,"pending.json");
            TraderPilot Open()=>new(tmp,new HttpClient(wire,false),clock);
            TraderSnapshot Visit(string vendor)=>sample with {Vendor=vendor,Source="Live",
                Seen=clock.GetUtcNow(),Restock=clock.GetUtcNow().AddSeconds(vendor=="Louis" && scenario=="expired"?60:1800)};
            void Check(bool ok,string detail){
                if(!ok)throw new Exception($"Locked outbox ({scenario}): {detail}");
            }
            try{
                using(var start=Open()){
                    start.Configure(2);
                    start.Offer(Visit("Louis")).GetAwaiter().GetResult();
                }
                Check(wire.Attempts==1 && File.Exists(path),"missing initial 429");
                string preference=Path.Combine(tmp,"participation.txt");
                var originalTime=File.GetLastWriteTimeUtc(preference);
                wire.Failure=null;
                var writing=scenario is "write" or "dispose";
                using(var locked=File.Open(path,FileMode.Open,FileAccess.Read,writing?FileShare.Read:
                    scenario=="revoke"?FileShare.None:FileShare.Delete))
                using(var client=Open()){
                    clock.Advance(1);
                    client.Offer(Visit("Piro")).GetAwaiter().GetResult();
                    Check(wire.Attempts==1,"lost Retry-After while locked");
                    if(scenario=="revoke"){
                        client.Configure(1);
                        client.Configure(2);
                        // Windows can give both opt-ins the same file timestamp.
                        File.SetLastWriteTimeUtc(preference,originalTime);
                    }else locked.Dispose();
                    clock.Advance(60);
                    if(scenario!="dispose")client.Retry().GetAwaiter().GetResult();
                    Check(wire.Attempts==1,"lost Retry-After during recovery");
                }
                using(var recovered=Open()){
                    Check(recovered.Mode==2,"did not restore the sharing choice");
                    clock.Advance(178);
                    recovered.Retry().GetAwaiter().GetResult();
                    Check(wire.Attempts==1,"lost Retry-After on next startup");
                    clock.Advance(1);
                    recovered.Retry().GetAwaiter().GetResult();
                    if(scenario=="revoke"){
                        Check(wire.Attempts==1 && wire.Writes==0 && !File.Exists(path),"revived old consent");
                        continue;
                    }
                    if(scenario!="expired"){
                        Check(wire.Writes==1 && wire.Last.Contains("Louis"),"lost earlier report");
                        clock.Advance(2);
                        recovered.Retry().GetAwaiter().GetResult();
                    }
                    Check(wire.Writes==(scenario=="expired"?1:2) && wire.Last.Contains("Piro") &&
                        !File.Exists(path),"lost new report or revived expired data");
                }
            }finally{Directory.Delete(tmp,true);}
        }
        Console.WriteLine("PASS locked outbox read, write, close, expiry, consent and Retry-After");
    }

    static void CheckLegacyOutbox(TraderSnapshot sample){
        foreach(bool different in new[]{true,false}){
            using var wire=new PilotFixture{Failure=HttpStatusCode.TooManyRequests};
            var clock=new SyncClock();
            var tmp=Directory.CreateTempSubdirectory("buddy-legacy-queue-").FullName;
            string path=Path.Combine(tmp,"pending.json");
            TraderPilot Open()=>new(tmp,new HttpClient(wire,false),clock);
            var end=clock.GetUtcNow().AddHours(1);
            var old=sample with {Seen=clock.GetUtcNow(),Source="Live",Restock=end,Inventory=[]};
            try{
                using(var start=Open()){
                    start.Configure(2);
                    start.Offer(old).GetAwaiter().GetResult();
                }
                var legacy=System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path));
                // RC192 queues predate the separate sharing session ID.
                File.Delete(Path.Combine(tmp,"sharing-session.id"));
                string id=File.ReadAllText(Path.Combine(tmp,"installation.id"));
                legacy["Consent"]=PilotItem(id+":"+File.GetLastWriteTimeUtc(Path.Combine(tmp,"participation.txt")).Ticks);
                var entry=legacy["Entries"][0];
                entry.AsObject().Remove("UntilRestock");
                entry["Seen"]=clock.GetUtcNow().AddMinutes(-29);
                File.WriteAllText(path,legacy.ToJsonString());
                wire.Failure=null;
                using(var locked=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.None))
                using(var client=Open()){
                    var visit=old with {Seen=clock.GetUtcNow(),Stock=different?
                        [new("Stock",1,"Silver Key",1,412)]:old.Stock};
                    client.Offer(visit).GetAwaiter().GetResult();
                    locked.Dispose();
                    clock.Advance(10);
                    client.Retry().GetAwaiter().GetResult();
                }
                using var recovered=Open();
                if(wire.Attempts!=1)throw new Exception("Legacy outbox skipped the server delay");
                clock.Advance(230);
                recovered.Retry().GetAwaiter().GetResult();
                if(different?(wire.Writes!=1 || !wire.Last.Contains(PilotItem("Silver Key")) ||
                    wire.Last.Contains(PilotItem("Gold Key"))):wire.Writes!=0)
                    throw new Exception("Lost a different item or extended a legacy report");
            }finally{Directory.Delete(tmp,true);}
        }
        Console.WriteLine("PASS same trader after locked legacy queue, separate stock and expiry");
    }

    public static int CheckCommunityClient(string output){
        CheckCommunityOffline();
        LoadDigits();
        Directory.CreateDirectory(output);
        CheckCommunitySettings();
        using var app=new Loot();
        foreach(var choice in new[]{"close-share","close-local","local","share","existing-off"}){
            string folder=Directory.CreateTempSubdirectory("buddy-dialog-").FullName;
            var fixture=new PilotFixture();
            using var client=new TraderPilot(folder,new HttpClient(fixture));
            if(choice=="existing-off")client.Configure(0);
            using var intro=app.TraderIntroduction(client);
            CheckSetupViewport(intro,714);
            intro.Opacity=0;
            intro.ShowInTaskbar=false;
            intro.Shown+=delegate{
                var box=intro.Controls.OfType<CheckBox>().Single();
                if(!box.Checked)throw new Exception("Missing sharing default");
                if(client.Mode!=0 || client.Configured!=(choice=="existing-off") || File.Exists(Path.Combine(folder,"installation.id")))
                    throw new Exception("Introduction activated sharing before a choice");
                if(choice.EndsWith("local"))box.Checked=false;
                if(choice.StartsWith("close") || choice=="existing-off"){
                    SendIntroCommand(intro.Handle,0x0112,0xf060,0); // WM_SYSCOMMAND / SC_CLOSE
                    return;
                }
                using var image=new Bitmap(intro.Width,intro.Height);
                intro.DrawToBitmap(image,new Rectangle(Point.Empty,image.Size));
                image.Save(Path.Combine(output,choice+".png"),System.Drawing.Imaging.ImageFormat.Png);
                intro.Controls.OfType<Button>().Single().PerformClick();
            };
            intro.ShowDialog();
            bool sharing=choice.EndsWith("share");
            using var reopened=new TraderPilot(folder,new HttpClient(fixture));
            if(!client.Configured||client.Mode!=(sharing?2:0)||reopened.Mode!=client.Mode||fixture.Writes+fixture.Reads!=0||
               File.Exists(Path.Combine(folder,"installation.id"))!=sharing)
                throw new Exception("Unexpected introduction result: "+choice);
            Directory.Delete(folder,true);
        }
        string temp=Directory.CreateTempSubdirectory("buddy-interrupted-").FullName;
        using(var client=new TraderPilot(temp,new HttpClient(new PilotFixture()))){
            using(var intro=app.TraderIntroduction(client)){
                var closing=typeof(Form).GetMethod("OnFormClosing",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
                foreach(var reason in new[]{CloseReason.None,CloseReason.WindowsShutDown,CloseReason.ApplicationExitCall,
                    CloseReason.FormOwnerClosing,CloseReason.TaskManagerClosing})
                    closing.Invoke(intro,[new FormClosingEventArgs(reason,false)]);
            }
            if(client.Configured||Directory.EnumerateFileSystemEntries(temp).Any())throw new Exception("Interrupted intro persisted");
            Directory.CreateDirectory(Path.Combine(temp,"participation.txt"));
            try{client.Configure(2);throw new Exception("Expected a failed preference write");}
            catch(Exception e)when(e is IOException or UnauthorizedAccessException){}
            using var reopened=new TraderPilot(temp,new HttpClient(new PilotFixture()));
            if(client.Mode!=0||reopened.Mode!=0||reopened.Configured)throw new Exception("Failed save activated sharing");
        }
        Directory.Delete(temp,true);
        Console.WriteLine("PASS checked and unchecked Continue and X, restart, existing Off, interrupted intro and failed save");
        return 0;
    }

    static void CheckPendingUpgrades(TraderSnapshot sample){
        static void Check(bool ok,string message){if(!ok)throw new Exception("Queue: "+message);}
        var tmp=Directory.CreateTempSubdirectory("buddy-queue-").FullName;
        var wire=new PilotFixture();
        var clock=new SyncClock();
        var end=clock.GetUtcNow().AddHours(1);
        string pending=Path.Combine(tmp,"pending.json");
        TraderPilot Open()=>new(tmp,new HttpClient(wire,false),clock);
        TraderSnapshot Visit()=>sample with {Seen=clock.GetUtcNow(),Source="Live",Restock=end};
        TraderQuote extra=new("Stock",2,"Silver Key",1,412);
        using(var client=Open()){
            client.Configure(2);
            wire.Hold=new();
            var first=client.Offer(Visit());
            clock.Advance(1);
            client.Offer(Visit() with {Inventory=[],Stock=[..sample.Stock,extra]}).GetAwaiter().GetResult();
            wire.Hold.SetResult(new HttpResponseMessage(HttpStatusCode.Created));
            first.GetAwaiter().GetResult();
            wire.Hold=null;
            Check(File.Exists(pending),"first acknowledgement discarded the richer second scan");
        }
        using(var client=Open()){
            clock.Advance(5);
            client.Retry().GetAwaiter().GetResult();
            Check(wire.Attempts==1,"pending upgrade bypassed cooldown on restart");
            client.Offer(Visit() with {Vendor="Piro"}).GetAwaiter().GetResult();
            Check(wire.Writes==1 && wire.Last.Contains("Piro"),"deferred upgrade blocked another trader");
            clock.Advance(295);
            client.Retry().GetAwaiter().GetResult();
            var final=JsonSerializer.Deserialize<PublicReport>(wire.Last,JsonSerializerOptions.Web);
            Check(wire.Writes==2 && final.Vendor=="Louis" && final.Stock.Length==2 && final.Roll!=null &&
                !File.Exists(pending),"upgrade lost stock or multiplier");
            client.Offer(Visit() with {Vendor="Piro",Stock=[..sample.Stock,extra]}).GetAwaiter().GetResult();
            Check(File.Exists(pending),"better scan during cooldown dropped");
            client.Configure(1);
            Check(!File.Exists(pending),"revoked deferred upgrade");
            client.Configure(2);
            client.Offer(Visit() with {Vendor="Savant",Inventory=[],Stock=sample.Inventory}).GetAwaiter().GetResult();
            Check(wire.Writes==2,"an inventory row escaped through the stock channel");
            client.Offer(Visit() with {Vendor="arbitrary local text"}).GetAwaiter().GetResult();
            Check(wire.Writes==2,"free-form vendor name transmitted");
            wire.Offline=true;
            client.Offer(Visit() with {Vendor="Henriette"}).GetAwaiter().GetResult();
            Check(File.Exists(pending),"no offline sample");
            using(var locked=File.Open(Path.Combine(tmp,"participation.txt"),FileMode.Open,FileAccess.Read,FileShare.Read)){
                try{client.Configure(0);throw new Exception("expected write failure");}
                catch(Exception e)when(e is IOException or UnauthorizedAccessException){}
            }
            wire.Offline=false;
            clock.Advance(301);
            client.Retry().GetAwaiter().GetResult();
            Check(client.Mode==0 && !File.Exists(pending) && wire.Writes==2,"failed opt-out continued sharing");
            using(var restart=Open())Check(restart.Mode==0,"locked preference re-enabled sharing on restart");
            client.Configure(0);
            client.Configure(2);
            wire.Failure=HttpStatusCode.OK;
            client.Offer(Visit() with {Vendor="Henriette"}).GetAwaiter().GetResult();
            Check(File.Exists(pending),"unexpected 200 treated as upload acknowledgement");
            clock.Advance(21);
            wire.Failure=HttpStatusCode.NotFound;
            client.Retry().GetAwaiter().GetResult();
            Check(File.Exists(pending),"unavailable route discarded report");
            clock.Advance(41);
            wire.Failure=null;
            client.Retry().GetAwaiter().GetResult();
            Check(!File.Exists(pending) && wire.Writes==3,"failed to resume valid session");
        }
        Directory.Delete(tmp,true);
        Console.WriteLine("PASS pending upgrades, independent cooldowns, inventory isolation and failed opt-out");
    }

    sealed class SyncClock:TimeProvider{
        DateTimeOffset now=DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow()=>now;
        public void Advance(int seconds)=>now=now.AddSeconds(seconds);
    }
    static void CheckLockedWithdrawal(){
        foreach(bool partial in new[]{false,true}){
            var tmp=Directory.CreateTempSubdirectory("buddy-withdraw-").FullName;
            using var wire=new PilotFixture();
            var clock=new SyncClock();
            TraderPilot Open()=>new(tmp,new HttpClient(wire,false),clock);
            var row=new PilotResult("Louis",1,clock.GetUtcNow().AddHours(1).ToUnixTimeSeconds(),102,2,
                partial?[new(PilotItem("Gold Key"),5,321,2)]:[]);
            string cache=Path.Combine(tmp,"quotes.json");
            void Committed(bool stock,string step){
                if(File.Exists(cache+".next") || File.Exists(cache)!=stock)
                    throw new Exception($"Unfinished quote correction after {step}");
                if(stock){
                    using var disk=Open();
                    Check(disk,step);
                }
            }
            void Reply(PilotResult update)=>wire.Response=JsonSerializer.Serialize(new[]{update},JsonSerializerOptions.Web);
            void Check(TraderPilot client,string step){
                if(partial?client.Prices is not [{Roll:null,Stock:[{Copper:321}]}]:client.Prices.Length!=0)
                    throw new Exception($"Withdrawal ({partial}, {step}) restored a rate or lost unrelated stock");
            }
            using(var client=Open()){
                client.Configure(1);
                Reply(row);
                client.Refresh().GetAwaiter().GetResult();
                if(client.Prices is not [{Roll:102}])throw new Exception("Missing original rate");
                clock.Advance(301);
                Reply(row with {Roll=null,Votes=0,Stock=[],Withdrawn=["roll"]});
                using(var held=File.Open(cache,FileMode.Open,FileAccess.Read,FileShare.Read)){
                    client.Refresh().GetAwaiter().GetResult();
                    Check(client,"locked");
                    if(!File.Exists(cache+".next"))throw new Exception("Missing durable correction");
                    wire.Offline=true;
                    using var stillLocked=Open();
                    Check(stillLocked,"restart during lock");
                }
                // Retry from memory after unlocking, even if the network is down.
                if(partial){
                    clock.Advance(301);
                    File.WriteAllText(cache+".next","{");
                    client.Refresh().GetAwaiter().GetResult();
                    Committed(true,"offline refresh");
                }
            }
            Committed(partial,"shutdown");
            wire.Offline=true;
            using(var offline=Open()){
                offline.Refresh().GetAwaiter().GetResult();
                Check(offline,"offline restart");
            }
            wire.Offline=false;
            wire.Failure=HttpStatusCode.TooManyRequests;
            using(var retry=Open()){
                retry.Refresh().GetAwaiter().GetResult();
                Check(retry,"429 restart");
                wire.Failure=null;
                clock.Advance(301);
                Reply(row with {Roll=97,Stock=[]});
                retry.Refresh().GetAwaiter().GetResult();
            }
            wire.Offline=true;
            using(var recovered=Open()){
                recovered.Refresh().GetAwaiter().GetResult();
                if(recovered.Prices is not [{Roll:97}] || recovered.Prices[0].Stock.Length!=(partial?1:0))
                    throw new Exception("Offline restart lost a confirmed update after withdrawal");
                using(var held=File.Open(cache,FileMode.Open,FileAccess.Read,FileShare.Read))
                    recovered.Configure(0);
                if(recovered.Mode!=0 || recovered.Prices.Length!=0)throw new Exception("Off kept live prices");
                recovered.Configure(1);
                Committed(false,"re-enabling Read");
            }
            using(var restart=Open()){
                restart.Refresh().GetAwaiter().GetResult();
                if(restart.Mode!=1 || restart.Prices.Length!=0)throw new Exception("Off revived locked prices on offline restart");
                wire.Offline=false;
                clock.Advance(301);
                Reply(row);
                restart.Refresh().GetAwaiter().GetResult();
            }
            using(var updated=Open()){
                if(updated.Prices is not [{Roll:102}])throw new Exception("Off suppressed new prices after re-enabling");
                string original=File.ReadAllText(cache);
                File.WriteAllText(cache+".next","{");
                using(var damaged=Open())
                    if(damaged.Prices.Length!=0)throw new Exception("Broken correction exposed older prices");
                if(File.ReadAllText(cache)!=original || !File.Exists(cache+".next"))
                    throw new Exception("Promoted an invalid correction");
                // Simulate exit while locked, including a failed last retry at shutdown.
                using(var held=File.Open(cache,FileMode.Open,FileAccess.Read,FileShare.Read))
                using(var last=Open()){
                    last.Configure(0);
                    if(partial)last.Configure(1);
                }
                if(!File.Exists(cache+".next"))throw new Exception("Shutdown lost the pending reset");
                using var fresh=Open();
                if(!partial){
                    if(fresh.Mode!=0)throw new Exception("Restart re-enabled Community Prices");
                    fresh.Configure(1);
                }
                if(fresh.Prices.Length!=0)throw new Exception("Startup revived withdrawn prices");
                Committed(false,"startup before any request");
            }
            Directory.Delete(tmp,true);
        }
        Console.WriteLine("PASS locked cache, damaged recovery, withdrawals, offline and 429 restarts, shutdown and reuse");
    }
    static void CheckSyncRecovery(TraderSnapshot visit){
        void Check(bool success,string detail){if(!success)throw new Exception("Recovery: "+detail);}
        string tmp=Directory.CreateTempSubdirectory("buddy-offline-").FullName;
        var wire=new PilotFixture();
        var clock=new SyncClock();
        TraderPilot Open()=>new(tmp,new HttpClient(wire,false),clock);
        TraderSnapshot Live(string vendor,int seconds=2400)=>visit with {Seen=clock.GetUtcNow(),Vendor=vendor,
            Source="Live",Restock=clock.GetUtcNow().AddSeconds(seconds)};
        var pending=Path.Combine(tmp,"pending.json");
        var cache=Path.Combine(tmp,"quotes.json");
        using(var client=Open()){
            client.Configure(2);
            client.Refresh().GetAwaiter().GetResult();
            Check(client.Prices.Length==1,"fetch");
            wire.Offline=true;
            client.Offer(Live("Louis")).GetAwaiter().GetResult();
            client.Offer(Live("Louis")).GetAwaiter().GetResult();
            client.Offer(Live("Eloise",18)).GetAwaiter().GetResult();
            var stored=File.ReadAllText(pending);
            Check(wire.Attempts==1 && !stored.Contains("Inventory") && !stored.Contains("Gold Key") &&
                !stored.Contains(File.ReadAllText(Path.Combine(tmp,"installation.id"))),"private or duplicate report");
        }
        using(var reopened=Open()){
            reopened.Refresh().GetAwaiter().GetResult();
            Check(reopened.Prices.Length==1,"offline restart lost valid prices");
            wire.Offline=false;
            reopened.Retry().GetAwaiter().GetResult();
            Check(wire.Attempts==1,"restart bypassed backoff");
            clock.Advance(21);
            reopened.Retry().GetAwaiter().GetResult();
            Check(wire.Writes==1 && wire.Last.Contains("Louis") && !File.Exists(pending),"recovery or expired offer");
            wire.Failure=HttpStatusCode.TooManyRequests;
            reopened.Offer(Live("Piro")).GetAwaiter().GetResult();
            var tries=wire.Attempts;
            reopened.Offer(Live("Henriette")).GetAwaiter().GetResult();
            clock.Advance(239);
            reopened.Retry().GetAwaiter().GetResult();
            Check(wire.Attempts==tries,"ignored Retry-After");
            clock.Advance(1);
            wire.Failure=HttpStatusCode.ServiceUnavailable;
            reopened.Retry().GetAwaiter().GetResult();
            Check(wire.Attempts==tries+1 && File.Exists(pending),"503 lost report");
            clock.Advance(45);
            wire.Failure=null;
            reopened.Retry().GetAwaiter().GetResult();
            clock.Advance(3);
            reopened.Retry().GetAwaiter().GetResult();
            Check(wire.Writes==3 && !File.Exists(pending),"lost trader while service busy");
            wire.Response="{";
            reopened.Refresh().GetAwaiter().GetResult();
            Check(reopened.Prices.Length==1,"bad JSON evicted valid price");
            wire.Response="[]";
            clock.Advance(301);
            reopened.Refresh().GetAwaiter().GetResult();
            Check(reopened.Prices.Length==1 && File.Exists(cache),"empty response lost valid price");
            wire.Failure=HttpStatusCode.BadRequest;
            reopened.Offer(Live("Reynauld")).GetAwaiter().GetResult();
            Check(!File.Exists(pending),"permanent error retried");
            wire.Failure=null;
            wire.Offline=true;
            reopened.Offer(Live("Hector",1200)).GetAwaiter().GetResult();
            clock.Advance(1201);
            reopened.Retry().GetAwaiter().GetResult();
            Check(!File.Exists(pending),"stale queued data");
            reopened.Offer(Live("Savant")).GetAwaiter().GetResult();
            Check(File.Exists(pending),"expected pending upload");
            reopened.Configure(1);
            Check(!File.Exists(pending),"read-only kept queue");
            using(var readOnly=Open()){
                int attempts=wire.Attempts;
                readOnly.Retry().GetAwaiter().GetResult();
                readOnly.Offer(Live("Louis")).GetAwaiter().GetResult();
                Check(readOnly.Mode==1 && wire.Attempts==attempts && !File.Exists(pending),"restart resumed sharing");
            }
            reopened.Configure(2);
            wire.Offline=false;
            clock.Advance(301);
            reopened.Retry().GetAwaiter().GetResult();
            Check(wire.Writes==3,"opt-out resurrected reports");
        }
        File.WriteAllText(pending,"{");
        File.WriteAllText(cache,"null");
        using(var fresh=Open()){
            Check(fresh.Mode==2 && fresh.Prices.Length==0,"corrupt storage broke startup");
            wire.Response=JsonSerializer.Serialize(new[]{new PilotResult("Louis",4,clock.GetUtcNow().AddHours(1).ToUnixTimeSeconds(),
                110,2,[])},JsonSerializerOptions.Web);
            fresh.Refresh().GetAwaiter().GetResult();
            Check(fresh.Prices.Length==1,"could not recover cache");
            var synced=clock.GetUtcNow();
            Check(fresh.Prices.Single().RollReceived==synced,"Missing price sync time");
            clock.Advance(901);
            Check(fresh.Prices.Length==1,"15 minutes is not a restock");
            using(var restart=Open())Check(restart.Prices.Length==1,"price lost on restart after 15 minutes");
            var until=fresh.Prices.Single().Until;
            void Update(string json){
                wire.Response=json;
                clock.Advance(301);
                fresh.Refresh().GetAwaiter().GetResult();
            }
            void Replace(params PilotResult[] rows)=>Update(JsonSerializer.Serialize(rows,JsonSerializerOptions.Web));
            var ask=new PilotAsk(PilotItem("Gold Key"),5,321,2);
            var add=new PilotResult("Louis",4,until,null,0,[ask]);
            var other=new PilotResult("Louis",1,until,89,2,[]);
            Replace(add,other);
            Check(fresh.Prices.Length==2 && fresh.Prices.Single(x=>x.Rank==4).Roll==110,"lost roll during stock update");
            Replace(add with {Stock=[ask with {Copper=412}]});
            Check(fresh.Prices.Single(x=>x.Rank==4).Stock.Single().Copper==412 &&
                fresh.Prices.Any(x=>x.Rank==1 && x.Roll==89),"partial rank update");
            int reads=wire.Reads;
            string saved=File.ReadAllText(cache);
            Update("");
            Update("[]");
            Check(wire.Reads==reads+2 && fresh.Prices.Length==2 && File.ReadAllText(cache)==saved,
                "empty response replaced cache or test never fetched");
            using(var restart=Open())Check(restart.Prices.Length==2 &&
                restart.Prices.Single(x=>x.Rank==4).RollReceived==synced&&
                restart.Prices.Single(x=>x.Rank==1).RollReceived>synced,"Partial update or restart reset price age");
            Update("[{\"vendor\":\"Louis\",\"rank\":4,\"until\":"+until+",\"stock\":[],\"withdrawn\":[\"roll\"]}]");
            var corrected=fresh.Prices.Single(x=>x.Rank==4);
            Check(corrected.Roll==null && corrected.Stock.Single().Copper==412,"conflict removed wrong field");
            Replace(add with {Until=until+3600,Roll=91,Votes=2,Stock=[]});
            Check(fresh.Prices.Single(x=>x.Rank==4).Stock.Length==0,"stock crossed restock");
            Replace(add with {Roll=93,Votes=2});
            Check(fresh.Prices.Single(x=>x.Rank==4).Roll==91,"old cycle overwrote recent data");
            wire.Hold=new();
            var sending=fresh.Offer(Live("Louis"));
            Check(!sending.IsCompleted && File.Exists(pending),"persist before request");
            fresh.Configure(0);
            wire.Hold.SetResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
            sending.GetAwaiter().GetResult();
            wire.Hold=null;
            Check(!File.Exists(pending) && fresh.Status=="Off","late completion reactivated upload");
            Check(!File.Exists(cache),"off kept cache");
            fresh.Configure(2);
            wire.Response=JsonSerializer.Serialize(new[]{new PilotResult("Louis",4,clock.GetUtcNow().AddMinutes(6).ToUnixTimeSeconds(),
                110,2,[])},JsonSerializerOptions.Web);
            fresh.Refresh().GetAwaiter().GetResult();
            clock.Advance(301);
            wire.Failure=HttpStatusCode.ServiceUnavailable;
            fresh.Refresh().GetAwaiter().GetResult();
            Check(fresh.Prices.Length==1,"503 lost current offer");
            clock.Advance(60);
            Check(fresh.Prices.Length==0,"cached prices outlived restock");
            wire.Failure=null;
            // Replace and Update each advance the simulated clock by 301 seconds.
            long refreshedAt=clock.GetUtcNow().ToUnixTimeSeconds()+2*301;
            Replace(other with {Until=refreshedAt+10}, add with {Until=refreshedAt+11});
            Update("[]");
            Check(fresh.Prices is [{Rank:4}] && fresh.Status=="Using saved prices",
                "Empty success retained an uncertain deadline or dropped a valid neighbor");
            using(var restart=Open())Check(restart.Prices is [{Rank:4}],"Reopened uncertain price after restart");
            refreshedAt+=2*301;
            Replace(other with {Until=refreshedAt+10},add with {Until=refreshedAt+10});
            Replace(add with {Until=refreshedAt+10});
            Check(fresh.Prices is [{Rank:4}],"Partial refresh hid a confirmed price or kept an uncertain one");
            refreshedAt+=2*301;
            Replace(other with {Until=refreshedAt+10});
            wire.Failure=HttpStatusCode.ServiceUnavailable;
            Update("[]");
            Check(fresh.Prices is [{Rank:1}],"Outage shortened the local timer");
            wire.Failure=null;
            Directory.CreateDirectory(pending);
            fresh.Offer(Live("Piro")).GetAwaiter().GetResult();
            Check(wire.Writes==4,"disk error stopped network");
            Directory.Delete(pending);
            wire.Hold=new();
            var inflight=fresh.Offer(Live("Henriette"));
            fresh.Offer(Live("Eloise")).GetAwaiter().GetResult();
            wire.Hold.SetResult(new HttpResponseMessage(HttpStatusCode.Created));
            inflight.GetAwaiter().GetResult();
            wire.Hold=null;
            clock.Advance(3);
            fresh.Retry().GetAwaiter().GetResult();
            Check(wire.Writes==5 && wire.Last.Contains("Eloise"),"lost scan during pending upload");
        }
        Directory.Delete(tmp,true);
        using(var client=Open()){
            client.Configure(2);
            wire.Offline=true;
            client.Offer(Live("Louis")).GetAwaiter().GetResult();
            client.ResetProfile();
            var other=Live("Louis") with {Rank=1};
            Check(CreateReport(other,clock.GetUtcNow())==null,"rank IV bids accepted as rank I");
            other=other with {Inventory=other.Inventory.Select(q=>q with {Copper=TraderPrediction(q.Name,1,100)}).ToArray()};
            Check(TraderRoll(other)==100,"second profile needs consistent bids");
            client.Offer(other).GetAwaiter().GetResult();
            client.Offer(Live("Piro")).GetAwaiter().GetResult();
        }
        clock.Advance(1860);
        wire.Offline=false;
        using(var client=Open()){
            var before=wire.Writes;
            var recovered=new System.Collections.Generic.HashSet<string>();
            for(int i=0;i<3;i++){
                client.Retry().GetAwaiter().GetResult();
                client.Retry().GetAwaiter().GetResult();
                Check(wire.Writes==before+i+1,"backlog pacing");
                using var message=JsonDocument.Parse(wire.Last);
                var root=message.RootElement;
                recovered.Add(root.GetProperty("vendor").GetString()+root.GetProperty("rank").GetInt32());
                clock.Advance(3);
            }
            Check(recovered.SetEquals(["Louis4","Louis1","Piro4"]) && !File.Exists(pending),"offline rankings");
            wire.Failure=HttpStatusCode.TooManyRequests;
            client.Offer(Live("Eloise",45)).GetAwaiter().GetResult();
            clock.Advance(50);
            client.Retry().GetAwaiter().GetResult();
            Check(!File.Exists(pending),"expired while rate limited");
        }
        Directory.Delete(tmp,true);
        Console.WriteLine("PASS offline restart, throttling, retry, expiry, corrupt data and withdrawal");
    }

    static void CheckTraderPilot(TraderSnapshot[] recordings){
        void Check(bool good,string reason){if(!good)throw new Exception("Pilot "+reason);}
        var tmp=Directory.CreateTempSubdirectory("buddy-sync-").FullName;
        var transport=new PilotFixture();
        using var pilot=new TraderPilot(tmp,new HttpClient(transport));
        var visit=recordings.First(s=>s.Vendor=="Louis" && s.InventorySeen);
        TraderSnapshot Fresh()=>visit with {Seen=DateTimeOffset.UtcNow,Source="Live",Restock=DateTimeOffset.UtcNow.AddMinutes(12)};
        string idPath=Path.Combine(tmp,"installation.id");
        Check(!pilot.Configured&&!File.Exists(idPath),"fresh installation");
        pilot.Refresh().GetAwaiter().GetResult();
        pilot.Offer(Fresh()).GetAwaiter().GetResult();
        Check(transport.Reads+transport.Writes==0,"default off");
        pilot.Configure(1);
        pilot.Refresh().GetAwaiter().GetResult();
        pilot.Refresh().GetAwaiter().GetResult();
        pilot.Offer(Fresh()).GetAwaiter().GetResult();
        Check(pilot.Configured&&!File.Exists(idPath),"read without an ID");
        Check(transport.Reads==1 && transport.Writes==0,"read-only and throttling");
        Check(pilot.Hint("Gold Key")==null,"unknown rank");
        pilot.History=Task.FromResult(new BestQuotes());
        pilot.History.Result.Add(visit);
        Check(pilot.Hint("Gold Key")==null,"recording is not a personal rank");
        var local=Fresh();
        Check(!CommunityPrices([local with {Source="Recording"}],[],true,"Gold Key",local.Seen).Any(),"Recording as live estimate");
        Check(CommunityPrices([local],[],true,"Gold Key",local.Seen).Single().Inventory.Single().Copper==3238,"Local estimate");
        var laterBag=local with {Seen=local.Seen.AddSeconds(1),Inventory=[local.Inventory[0]]};
        Check(CommunityPrices([laterBag,local],[],true,"Gold Key",laterBag.Seen).Single().Inventory.Single().Copper==3238,
            "Retained rate after smaller bag");
        Check(!CommunityPrices([local,local with {Rank=local.Rank==1?2:1}],[],true,"Gold Key",local.Seen).Any(),
            "Ambiguous history rate");
        pilot.History.Result.Add(local);
        Check(pilot.Hint("Gold Key")?.Contains("32s 38c")==true,"loot estimate");
        pilot.History.Result.Add(local with {Rank=1,Seen=local.Seen.AddSeconds(1)});
        pilot.History.Result.Add(local);
        Check(pilot.Hint("Gold Key")==null,"other reputation");
        var display=CommunityPrices(recordings,pilot.Prices,false,"Gold Key",DateTimeOffset.UtcNow).Single();
        Check(display.Inventory.Single(x=>x.Name=="Gold Key").Copper==3238 &&
            display.Stock.Single().Name=="Gold Key" && display.Stock.Single().Copper==8887,"direction");
        Check(!CommunityPrices(recordings,pilot.Prices,false,"",DateTimeOffset.UtcNow.AddHours(1)).Any(),"past restock");
        var old=Fresh() with {Seen=DateTimeOffset.UtcNow.AddSeconds(-1)};
        pilot.Configure(2);
        pilot.Offer(old).GetAwaiter().GetResult();
        pilot.Offer(Fresh() with {Source="Recording"}).GetAwaiter().GetResult();
        pilot.Offer(Fresh() with {Restock=null}).GetAwaiter().GetResult();
        Check(transport.Writes==0,"backfill blocked");
        pilot.Offer(Fresh()).GetAwaiter().GetResult();
        pilot.Offer(Fresh()).GetAwaiter().GetResult();
        Check(transport.Writes==1 && !transport.Last.Contains("Key") && !transport.Last.Contains("Inventory"),"minimal payload");
        using var json=JsonDocument.Parse(transport.Last);
        Check(json.RootElement.EnumerateObject().Select(x=>x.Name).Order().SequenceEqual(new[]{"rank","roll","stock","until","vendor"}) &&
            json.RootElement.GetProperty("stock").GetArrayLength()>0,"report allowlist");
        string id=File.ReadAllText(idPath);
        Check(Guid.TryParseExact(id,"N",out _) && transport.Alias?.Length==32 &&
            transport.Alias!=id&&!transport.Last.Contains(id),"pseudonymous report");
        var second=new PilotFixture();
        using(var reopen=new TraderPilot(tmp,new HttpClient(second))){
            Check(reopen.Mode==2,"preference survives restart");
            reopen.Offer(Fresh()).GetAwaiter().GetResult();
            Check(second.Alias==transport.Alias,"stable source after restart");
            reopen.Offer(Fresh() with {Vendor="Piro"}).GetAwaiter().GetResult();
            Check(second.Writes==2&&second.Alias!=transport.Alias,"separate sources for each trader");
        }
        transport.Offline=true;
        pilot.Refresh().GetAwaiter().GetResult();
        Check(pilot.Status=="Using saved prices" && pilot.Prices.Length==1,"offline fallback");
        pilot.Configure(0);
        Check(pilot.Prices.Length==0,"opt out");
        var stopped=new PilotFixture();
        using(var reopen=new TraderPilot(tmp,new HttpClient(stopped))){
            reopen.Refresh().GetAwaiter().GetResult();
            reopen.Offer(Fresh()).GetAwaiter().GetResult();
            Check(reopen.Configured&&reopen.Mode==0&&stopped.Reads+stopped.Writes==0,"persistent opt out");
        }
        var clock=new SyncClock();
        var now=clock.GetUtcNow();
        var small=new TraderSnapshot(now,"Live","Eloise",1,now.AddMinutes(15),[new("Items",1,"Gold Key",1,2048)],[]);
        var other=small with {Vendor="Louis",Inventory=[new("Items",1,"Gold Key",1,2560)]};
        var high=new PilotResult("Eloise",1,now.AddMinutes(30).ToUnixTimeSeconds(),120,2,[]);
        var wire=new PilotFixture();
        TraderPilot OpenHints()=>new(Path.Combine(tmp,"hints"),new HttpClient(wire,false),clock);
        using(var hints=OpenHints()){
            hints.Configure(1);
            hints.History=Task.FromResult(new BestQuotes());
            hints.History.Result.Add(small);
            void Update(params PilotResult[] rows){
                wire.Response=JsonSerializer.Serialize(rows,JsonSerializerOptions.Web);
                hints.Refresh().GetAwaiter().GetResult();
            }
            Update(high);
            Check(hints.Hint("Gold Key")==null,"contradictory hint");
            clock.Advance(301);
            Update(high with {Roll=80});
            Check(hints.Hint("Gold Key")?.Contains("20s 48c")==true,"corrected hint after refresh");
            hints.History.Result.Add(other);
            clock.Advance(301);
            Update(high,high with {Vendor="Louis",Roll=100});
            Check(hints.Hint("Silver Key")?.Contains("Louis R1")==true,"best compatible hint after refresh");
        }
        using(var hints=OpenHints()){
            hints.History=Task.FromResult(new BestQuotes());
            hints.History.Result.Add(small);
            hints.History.Result.Add(other);
            Check(hints.Hint("Gold Key")?.Contains("Louis R1")==true,"conflicting hint after reload");
            clock.Advance(301);
            Check(hints.Hint("Gold Key")?.Contains("Eloise R1")==true,"expired bid still blocks hint");
            Check(wire.Reads==3 && wire.Writes==0,"unexpected hint traffic");
        }
        Directory.Delete(tmp,true);
        Console.WriteLine("PASS pilot consent, deduplication, historical isolation, expiry, rank, directions and offline fallback");
    }
}
