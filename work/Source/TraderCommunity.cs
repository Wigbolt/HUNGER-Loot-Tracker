// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Drawing;
using System.Windows.Forms;

partial class Loot {
    // Only public shop rows and an optional common multiplier cross the wire.
    sealed record PilotAsk(string Item,int? Badge,int Copper,int Votes);
    sealed record PublicPrice(string Item,int? Badge,int Copper);
    sealed record PublicReport(string Vendor,int Rank,long Until,int? Roll,PublicPrice[] Stock);
    sealed record PilotResult(string Vendor,int Rank,long Until,int? Roll,int Votes,PilotAsk[] Stock,
        string[] Withdrawn=null,DateTimeOffset? RollReceived=null);
    enum CommunityReadState { Off, Ready, Loading, Current, Saved, Offline }
    static string PilotItem(string name)=>Convert.ToHexString(SHA256.HashData(
        Encoding.UTF8.GetBytes(name))).Substring(0,32).ToLowerInvariant();
    static Dictionary<string,string> CommunityItemNames()=>products.Where(p=>!p.skin)
        .Select(p=>p.name).Distinct().ToDictionary(PilotItem);
    static PublicReport CreateReport(TraderSnapshot s,DateTimeOffset now){
        if(s is not {Source:"Live",Rank:>=1 and <=4} || s.Restock is not DateTimeOffset end ||
            end<=now.AddSeconds(10) || end>now.AddDays(7) || s.Seen>now || now-s.Seen>TimeSpan.FromMinutes(2))return null;
        var stock=s.Stock.Where(q=>q is {Section:"Stock",Name:not null} && q.Copper>0 && q.Copper<=10000000 &&
                products.Any(p=>p.name==q.Name && !p.skin))
            .GroupBy(q=>(q.Name,q.Badge)).Where(g=>g.Select(q=>q.Copper).Distinct().Count()==1)
            .Select(g=>new PublicPrice(PilotItem(g.Key.Name),g.Key.Badge,g.First().Copper.Value)).ToArray();
        int? roll=TraderRoll(s);
        if(roll==null && (stock.Length==0 || ConflictingRank(s)))return null;
        return new(s.Vendor,s.Rank,end.ToUnixTimeSeconds(),roll,stock);
    }
    static byte[] PilotReport(TraderSnapshot s,DateTimeOffset now)=>CreateReport(s,now) is {} report?
        JsonSerializer.SerializeToUtf8Bytes(report,JsonSerializerOptions.Web):null;

    sealed class TraderPilot:IDisposable {
        const string Endpoint="https://buddy-traders-pilot.hunger-buddy-market.workers.dev/v2/quotes";
        readonly string folder;
        readonly HttpClient http;
        readonly TimeProvider clock;
        public DateTimeOffset Now=>clock.GetUtcNow();
        sealed record Snapshot(DateTimeOffset Received,PilotResult[] Rows);
        sealed record Pending(DateTimeOffset Seen,PublicReport Report,bool UntilRestock=false,DateTimeOffset NotBefore=default);
        sealed record Outbox(string Consent,DateTimeOffset Next,int Failures,Pending[] Entries);
        readonly Dictionary<(string Vendor,int Rank),Pending> queue=new();
        DateTimeOffset nextUpload,received,nextPurge,nextReady;
        DateTimeOffset nextQueueIO;
        bool unreadQueue,unsavedQueue;
        int failures;
        string consent;
        string CacheFile=>Path.Combine(folder,"quotes.json");
        string CacheUpdate=>CacheFile+".next";
        bool cachePending;
        string PendingFile=>Path.Combine(folder,"pending.json");
        readonly Dictionary<(string Vendor,int Rank),Pending> sent=new();
        public Task<BestQuotes> History {get;set;}
        public string Hint(string name){
            if(Mode==0 || string.IsNullOrEmpty(name) || Prices is not {Length:>0} candidates)return null;
            if(History?.IsCompletedSuccessfully!=true)return null;
            var rates=History.Result.Rates;
            var now=Now;
            return BestHint(name,candidates.Where(v=>rates.Allows(v,now)));
        }
        internal static string BestHint(string name,IEnumerable<PilotResult> eligible){
            if(TraderBaseCopper(name) is not int price)return null;
            // Equal nominal rates can round to different amounts for a specific item.
            PilotResult best=null;
            (int Amount,int Rate) high=default;
            foreach(var next in eligible){
                int roll=next.Roll.Value;
                var score=(TraderRoundedBid(price,next.Rank,roll),roll*(95+5*next.Rank));
                if(best==null || score.CompareTo(high)>0 ||
                    score==high && string.CompareOrdinal(next.Vendor,best.Vendor)<0){
                    best=next;
                    high=score;
                }
            }
            return best==null?null:$"Est. {TraderPanel.Ask(high.Amount)}  ·  {best.Vendor} R{best.Rank}";
        }
        CancellationTokenSource stop=new();
        DateTimeOffset enabledAt,nextRead;
        TraderSnapshot handled;
        bool fetching,posting;
        string installation;
        public int Mode {get;private set;}
        public string Status {get;private set;}="Off";
        CommunityReadState readState;
        public CommunityReadState ReadState=>fetching?CommunityReadState.Loading:readState;
        PilotResult[] prices=[];
        public PilotResult[] Prices {
            get{
                if(prices.Length==0)return prices;
                var now=Now;
                if(received>now)prices=[];
                else if(now.ToUnixTimeSeconds()+5>=nextExpiry)SetPrices(prices,received);
                return prices;
            }
        }
        long nextExpiry;
        void SetPrices(PilotResult[] rows,DateTimeOffset at){
            long cutoff=Now.ToUnixTimeSeconds()+5;
            prices=rows.Where(p=>p.Until>cutoff).ToArray();
            nextExpiry=prices.Length==0?0:prices.Min(p=>p.Until);
            received=at;
        }
        // Missing observations are not withdrawals. Never carry stock across a rank or restock.
        void Merge(PilotResult[] updates,DateTimeOffset now){
            var live=Prices.ToDictionary(p=>(p.Vendor,p.Rank));
            // A successful feed may omit a shop five seconds before our own
            // display guard if another reporter shortened its timer. Outages
            // never reach this path. Keep every other unexpired observation.
            long cutoff=now.ToUnixTimeSeconds()+5;
            foreach(var p in prices)
                if(p.Until<=cutoff+5 && !updates.Any(u=>u.Vendor==p.Vendor && u.Rank==p.Rank && u.Until>cutoff))
                    live.Remove((p.Vendor,p.Rank));
            foreach(var row in updates){
                var key=(row.Vendor,row.Rank);
                live.TryGetValue(key,out var old);
                if(row.Until<=cutoff || old!=null && row.Until<old.Until-5)continue;
                bool same=old!=null && Math.Abs(old.Until-row.Until)<=5;
                var removed=row.Withdrawn??[];
                var stock=row.Stock.AsEnumerable();
                if(same)stock=stock.Concat(old.Stock);
                var offers=stock.DistinctBy(q=>(q.Item,q.Badge))
                    .Where(q=>!removed.Contains(q.Item+":"+q.Badge)).Take(20).ToArray();
                int? roll=removed.Contains("roll")?null:row.Roll??(same?old.Roll:null);
                if(roll==null && offers.Length==0){live.Remove(key);continue;}
                live[key]=row with {Stock=offers,Roll=roll,Withdrawn=null,
                    Votes=roll==null?0:row.Roll!=null?row.Votes:old.Votes,
                    // A stock-only refresh must not make an older selling rate look new.
                    RollReceived=roll==null?null:row.Roll!=null?now:old.RollReceived,
                    Until=same?Math.Min(old.Until,row.Until):row.Until};
            }
            if(live.Count>76)throw new JsonException();
            SetPrices(live.Values.ToArray(),updates.Length==0?received:now);
        }
        string InstallationFile=>Path.Combine(folder,"installation.id");
        public bool Configured=>File.Exists(Preference);
        string Preference=>Path.Combine(folder,"participation.txt");
        string ConsentFile=>Path.Combine(folder,"sharing-session.id");
        string Paused=>Path.Combine(folder,"sharing-paused");
        public TraderPilot(string directory,HttpClient client,TimeProvider time=null){
            folder=directory;
            http=client;
            clock=time??TimeProvider.System;
            try{
                if(Configured && !File.Exists(Paused) && int.TryParse(File.ReadAllText(Preference),out int value) && value is 1 or 2)
                    Configure(value,false);
            }catch(Exception e)when(e is IOException or UnauthorizedAccessException or InvalidDataException){
                Status="Local only · Check community settings";
            }
        }
        public void Configure(int mode,bool save=true){
            if(mode is <0 or >2)throw new ArgumentOutOfRangeException(nameof(mode));
            string id=null;
            if(mode==2){
                if(!File.Exists(InstallationFile)){
                    if(!save)throw new InvalidDataException();
                    UserData.Write(InstallationFile,Guid.NewGuid().ToString("N"));
                }
                id=File.ReadAllText(InstallationFile).Trim();
                if(!Guid.TryParseExact(id,"N",out var parsed)||parsed==Guid.Empty)throw new InvalidDataException();
                id=parsed.ToString("N");
            }
            if(save && (mode!=Mode || !Configured || mode==0)){
                try{
                    // Invalidate any locked outbox before publishing the new sharing choice.
                    if(mode==2)UserData.Write(ConsentFile,Guid.NewGuid().ToString("N"));
                    UserData.Write(Preference,mode.ToString());
                    if(File.Exists(Paused))File.Delete(Paused);
                }
                catch(Exception e)when(mode<Mode && StorageError(e)){
                    // A locked preference must never leave the current session sharing.
                    Store(Paused,true);
                    Configure(0,false);
                    throw;
                }
            }
            string key=mode==2?QueueConsent(id):null;
            bool resume=Mode==2 && mode==2 && key==consent;
            installation=id;
            if(save && Mode==0 && mode!=0 && File.Exists(CacheUpdate))cachePending=true;
            Mode=mode;
            ResetSession();
            if(mode==0){
                prices=[];
                StorePrices(withdrawal:File.Exists(CacheFile));
            }else if(!save){
                bool staged=File.Exists(CacheUpdate);
                if(Load<Snapshot>(staged?CacheUpdate:CacheFile) is {} cached &&
                    cached.Received<=Now && ValidPrices(cached.Rows,cached.Received)){
                    SetPrices(cached.Rows,cached.Received);
                    cachePending=staged;
                }
            }
            if(mode!=0)RetryCacheUpdate();
            if(resume)return;
            queue.Clear();
            sent.Clear();
            nextUpload=default;
            failures=0;
            consent=key;
            unreadQueue=unsavedQueue=false;
            if(File.Exists(PendingFile)){
                if(mode==2 && !save)RestoreQueue();
                else PersistQueue();
            }
        }
        string QueueConsent(string id){
            // Preserve queues from older clients. Timestamps alone can repeat across opt-ins.
            string seed=id+":"+File.GetLastWriteTimeUtc(Preference).Ticks;
            string session;
            try{session=File.ReadAllText(ConsentFile);}
            catch(FileNotFoundException){return PilotItem(seed);}
            if(!Guid.TryParseExact(session,"N",out var value) || value==Guid.Empty)throw new InvalidDataException();
            return PilotItem(seed+":"+session);
        }
        public void ResetProfile(){
            // Consent, installation identity and submission cooldowns belong to the PC.
            History=null;
            ResetSession();
        }
        void ResetSession(){
            stop.Cancel();stop.Dispose();stop=new();
            enabledAt=Now;
            handled=null;
            fetching=posting=false;
            nextRead=default;
            Status=Mode==0?"Off":"Ready";
            readState=Mode==0?CommunityReadState.Off:CommunityReadState.Ready;
        }
        public void Dispose(){stop.Cancel();stop.Dispose();http.Dispose();RetryCacheUpdate();RetryQueueIO();}
        async Task<HttpResponseMessage> Send(byte[] body,CancellationToken cancel,string vendor=null){
            using var request=new HttpRequestMessage(body==null?HttpMethod.Get:HttpMethod.Post,body==null?Endpoint+"?changes=1":Endpoint);
            if(body!=null){
                // Scope the pseudonym to one trader. Never send the local ID on the wire.
                string alias=PilotItem("buddy-v2/"+installation+"/"+vendor);
                request.Headers.Add("X-Buddy-Source",alias);
                request.Content=new ByteArrayContent(body);
                request.Content.Headers.ContentType=new("application/json");
            }
            return await http.SendAsync(request,cancel);
        }
        static bool StorageError(Exception e)=>e is IOException or UnauthorizedAccessException or JsonException;
        static T Load<T>(string file) where T:class{
            try{
                if(new FileInfo(file) is {Exists:true,Length:<=524288})return UserData.ReadJson<T>(file);
            }catch(Exception e)when(StorageError(e)){}
            return null;
        }
        bool Store(string path,object data){
            try{
                if(data!=null)UserData.SaveJson(path,data);
                else if(File.Exists(path))File.Delete(path);
                return true;
            }catch(Exception e)when(StorageError(e)){
                Status="Local storage unavailable";
                return false;
            }
        }
        // On startup, mode changes, scheduled refresh or shutdown, retry from
        // validated memory. The staged file may have changed since a failed rename.
        void RetryCacheUpdate(){
            if(cachePending)StorePrices(withdrawal:true);
        }
        void StorePrices(bool withdrawal=false){
            var snapshot=new Snapshot(received,prices);
            if(!withdrawal && !cachePending && !File.Exists(CacheUpdate)){
                Store(CacheFile,prices.Length==0?null:snapshot);
                return;
            }
            // Until the rename succeeds, this complete snapshot (even an empty one)
            // supersedes the locked cache on restart. Never reuse withdrawn rows.
            cachePending=true;
            try{
                UserData.SaveJson(CacheUpdate,snapshot);
                File.Move(CacheUpdate,CacheFile,true);
                cachePending=false;
                if(prices.Length==0)File.Delete(CacheFile);
            }catch(Exception e)when(StorageError(e)){
                Status="Local storage unavailable";
            }
        }
        static bool ValidPrice(string item,int? badge,int copper)=>
            item is {Length:32} && item.All(char.IsAsciiHexDigitLower) &&
            (badge is null or >=1 and <=9999) && copper is >0 and <=10000000;
        static bool ValidPrices(PilotResult[] rows,DateTimeOffset now)=>rows is {Length:<=76} &&
            rows.All(v=>v is {Vendor.Length:>0 and <=60,Rank:>=1 and <=4,Stock.Length:<=20}
                && v.Until>0 && v.Until<=now.AddDays(7).ToUnixTimeSeconds() &&
                (v.Roll==null?v.Stock.Length>0 || v.Withdrawn is {Length:>0}:v.Roll is >=80 and <=120 && v.Votes>=2) &&
                (v.Withdrawn==null || v.Withdrawn.Length<=100 && v.Withdrawn.All(k=>k is {Length:>0 and <=37})) &&
                v.Stock.All(q=>q is {Votes:>=2} && ValidPrice(q.Item,q.Badge,q.Copper))) &&
            rows.DistinctBy(v=>(v.Vendor,v.Rank)).Count()==rows.Length;
        // The same public roster drives uploads and the launcher, including shops with no observations.
        public static IReadOnlyList<string> PublicVendors {get;}=Array.AsReadOnly(new[]{
            "Louis","Reynauld","Octave de Villiers","Jean Fondeur","Filthy François","Henriette","Eloise","Piro","Hector",
            "Doctor Lucien Moreau","White Hat Crone","Grillard","Henri","Claude","Sirène","Voyant the Rifleman",
            "Savant","Heinrich Voss","Mr Sweet"
        });
        static bool Eligible(Pending item,DateTimeOffset now)=>
            item?.Report is {Rank:>=1 and <=4,Stock.Length:<=20} r && PublicVendors.Contains(r.Vendor,StringComparer.Ordinal) &&
            item.Seen<=now && (item.UntilRestock || now-item.Seen<TimeSpan.FromMinutes(30)) &&
            r.Until>now.ToUnixTimeSeconds()+10 && r.Until<=now.AddDays(7).ToUnixTimeSeconds() &&
            (r.Roll==null?r.Stock.Length>0:r.Roll is >=80 and <=120) &&
            r.Stock.All(q=>q!=null && ValidPrice(q.Item,q.Badge,q.Copper));
        // A locked outbox may still permit replacement and contain a server cooldown.
        // Hold new visits in memory until we can merge both under the same consent.
        void RestoreQueue(){
            var now=Now;
            Outbox saved=null;
            try{
                if(new FileInfo(PendingFile) is {Exists:true,Length:<=524288})
                    saved=UserData.ReadJson<Outbox>(PendingFile);
            }catch(JsonException){} // Discard malformed local data as before.
            catch(Exception e)when(e is IOException or UnauthorizedAccessException){
                unreadQueue=true;
                nextQueueIO=now.AddSeconds(5);
                Status="Local storage unavailable";
                return;
            }
            unreadQueue=false;
            if(saved is {Entries.Length:<=76} && saved.Consent==consent){
                var buffered=queue.Values.ToArray();
                queue.Clear();
                foreach(var item in saved.Entries)
                    if(Eligible(item,now))queue[(item.Report.Vendor,item.Report.Rank)]=item;
                foreach(var item in buffered)Enqueue(item,now);
                failures=Math.Clamp(saved.Failures,0,6);
                if(saved.Next<=now.AddDays(7))nextUpload=saved.Next;
            }
            PersistQueue();
        }
        void RetryQueueIO(){
            if(unreadQueue)RestoreQueue();
            else if(unsavedQueue)PersistQueue();
        }
        void PersistQueue(){
            if(unreadQueue)return;
            nextReady=nextPurge=DateTimeOffset.MaxValue;
            foreach(var item in queue.Values){
                if(item.NotBefore<nextReady)nextReady=item.NotBefore;
                var expires=DateTimeOffset.FromUnixTimeSeconds(item.Report.Until-10);
                // Previously queued reports retain the shorter lifetime shown at opt-in.
                if(!item.UntilRestock && expires>item.Seen.AddMinutes(30))expires=item.Seen.AddMinutes(30);
                if(expires<nextPurge)nextPurge=expires;
            }
            unsavedQueue=!Store(PendingFile,queue.Count==0?null:new Outbox(consent,nextUpload,failures,queue.Values.ToArray()));
            if(unsavedQueue)nextQueueIO=Now.AddSeconds(5);
        }

        static bool NetworkError(Exception e)=>e is HttpRequestException or OperationCanceledException or
            JsonException or IOException or ObjectDisposedException;
        static DateTimeOffset RetryTime(HttpResponseMessage response,DateTimeOffset now,TimeSpan minimum){
            var retry=response.Headers.RetryAfter;
            var delay=retry?.Delta??(retry?.Date-now)??TimeSpan.Zero;
            return delay>DateTimeOffset.MaxValue-now?DateTimeOffset.MaxValue:now+(delay>minimum?delay:minimum);
        }
        public async Task Refresh(){
            var now=Now;
            if(Mode==0 || fetching || now<nextRead)return;
            RetryCacheUpdate();
            fetching=true;
            nextRead=now.AddMinutes(5);
            var cancel=stop.Token;
            try{
                using var response=await Send(null,cancel);
                cancel.ThrowIfCancellationRequested();
                if(response.StatusCode!=System.Net.HttpStatusCode.OK){
                    nextRead=RetryTime(response,Now,TimeSpan.FromMinutes(5));
                    throw new HttpRequestException();
                }
                var data=JsonSerializer.Deserialize<PilotResult[]>(await response.Content.ReadAsByteArrayAsync(cancel),
                    JsonSerializerOptions.Web);
                cancel.ThrowIfCancellationRequested();
                var fetched=Now;
                if(!ValidPrices(data,fetched))throw new JsonException();
                if(data.Length==0 && Prices.Length>0 && nextExpiry>fetched.ToUnixTimeSeconds()+10){
                    Status="Using saved prices";
                    readState=CommunityReadState.Saved;
                    return;
                }
                Merge(data,fetched);
                Status=prices.Length==0?"Waiting for matches":data.Length==0?"Using saved prices":$"{prices.Length} matches";
                readState=prices.Length>0 && data.Length==0?CommunityReadState.Saved:CommunityReadState.Current;
                StorePrices(data.Any(row=>row.Withdrawn is {Length:>0}));
            }catch(Exception e)when(NetworkError(e)){
                if(!cancel.IsCancellationRequested){
                    Status=Prices.Length>0?"Using saved prices":"Could not sync";
                    readState=CommunityReadState.Offline;
                }
            }finally{if(!cancel.IsCancellationRequested)fetching=false;}
        }
        public Task Offer(TraderSnapshot visit){
            if(Mode!=2 || visit?.Vendor==null || visit.Seen<enabledAt || ReferenceEquals(visit,handled))
                return Task.CompletedTask;
            var now=Now;
            handled=visit;
            var item=new Pending(visit.Seen,CreateReport(visit,now),true);
            if(!Enqueue(item,now))return Task.CompletedTask;
            PersistQueue();
            return Retry();
        }
        bool Enqueue(Pending item,DateTimeOffset now){
            if(!Eligible(item,now))return false;
            var key=(item.Report.Vendor,item.Report.Rank);
            if(!queue.TryGetValue(key,out var prior)){
                if(queue.Count>=76)return false;
                sent.TryGetValue(key,out prior);
                if(prior?.NotBefore<=now)prior=null;
            }
            if(prior!=null && Eligible(prior,now)){
                if(prior.Seen>item.Seen)return false;
                var a=prior.Report;
                var b=item.Report;
                if(Math.Abs(a.Until-b.Until)<=5){
                    // Legacy observations must expire separately. A different item is
                    // new evidence even if both visits have the same number of rows.
                    if(!prior.UntilRestock){
                        if((a.Roll!=null || b.Roll==null) && b.Stock.All(q=>
                            a.Stock.Any(p=>p.Item==q.Item && p.Badge==q.Badge)))return false;
                        item=item with {NotBefore=prior.NotBefore,Report=b with {Until=Math.Min(a.Until,b.Until)}};
                    }else{
                        var stock=b.Stock.Concat(a.Stock).DistinctBy(q=>(q.Item,q.Badge)).Take(20).ToArray();
                        if(stock.Length<=a.Stock.Length && (a.Roll!=null || b.Roll==null))return false;
                        item=item with {NotBefore=prior.NotBefore,
                            Report=b with {Stock=stock,Roll=b.Roll??a.Roll,Until=Math.Min(a.Until,b.Until)}};
                    }
                }
            }
            queue[key]=item;
            return true;
        }
        // Called from the UI tick even after the player leaves the shop.
        public Task Retry(){
            if(Mode!=2 || posting)return Task.CompletedTask;
            if((unreadQueue || unsavedQueue) && Now>=nextQueueIO)RetryQueueIO();
            if(unreadQueue || queue.Count==0)return Task.CompletedTask;
            var now=Now;
            if(now>=nextPurge){
                foreach(var pair in queue.ToArray())if(!Eligible(pair.Value,now))queue.Remove(pair.Key);
                PersistQueue();
            }
            if(queue.Count==0 || now<nextUpload || now<nextReady)return Task.CompletedTask;
            return Flush();
        }
        async Task Flush(){
            var now=Now;
            foreach(var pair in queue.ToArray())if(!Eligible(pair.Value,now))queue.Remove(pair.Key);
            if(queue.Count==0){PersistQueue();return;}
            var item=queue.Values.Where(p=>p.NotBefore<=now).MinBy(p=>p.Seen);
            if(item==null)return;
            string vendor=item.Report.Vendor;
            var key=(vendor,item.Report.Rank);
            var cancel=stop.Token;
            posting=true;
            try{
                using var response=await Send(JsonSerializer.SerializeToUtf8Bytes(item.Report,JsonSerializerOptions.Web),cancel,vendor);
                cancel.ThrowIfCancellationRequested();
                int code=(int)response.StatusCode;
                if(code==429 && response.Headers.Contains("X-Buddy-Trader-Cooldown") &&
                   queue.TryGetValue(key,out var waiting) && Math.Abs(waiting.Report.Until-item.Report.Until)<=5){
                    queue[key]=waiting with {NotBefore=RetryTime(response,Now,TimeSpan.FromSeconds(2))};
                    nextUpload=Now.AddSeconds(2);
                    Status="Upload queued";
                    return;
                }
                // A captive portal, redirect, missing route or proxy failure is not an acknowledgement.
                if(code is not (201 or 204 or 400 or 413 or 415)){
                    Defer(response);
                    return;
                }
                // A newer reading can arrive while awaiting the acknowledgement.
                // Only remove the exact payload we sent. Defer its upgrade per trader, even across a restart.
                queue.TryGetValue(key,out var current);
                if(ReferenceEquals(item,current))queue.Remove(key);
                if(code is 201 or 204){
                    var next=DateTimeOffset.FromUnixTimeSeconds(Math.Min(Now.ToUnixTimeSeconds()+300,item.Report.Until));
                    sent[key]=item with {NotBefore=next};
                    if(current!=null && current!=item && Math.Abs(current.Report.Until-item.Report.Until)<=5)
                        queue[key]=current with {NotBefore=next};
                }
                failures=0;
                if(queue.Count>0)nextUpload=Now.AddSeconds(2);
                Status=code switch{201=>"Report accepted",204=>"Already sampled",_=>"Report declined"};
            }catch(Exception e)when(NetworkError(e)){
                if(!cancel.IsCancellationRequested)Defer(null);
            }finally{
                if(!cancel.IsCancellationRequested){
                    posting=false;
                    PersistQueue();
                }
            }
        }
        void Defer(HttpResponseMessage response){
            var delay=TimeSpan.FromSeconds(Math.Min(300,15<<failures)+Random.Shared.Next(6));
            failures=Math.Min(failures+1,6);
            nextUpload=response==null?Now+delay:RetryTime(response,Now,delay);
            Status="Upload queued";
        }
    }

    TraderPilot pilot;
    Task LoadPilotRanks(){
        try{
            if(pilot!=null)return pilot.History=StartHistoryLoad(HistoryDirectory);
        }catch(Exception e)when(e is IOException or UnauthorizedAccessException){WarnOnce("Trader ranks",e);}
        return Task.CompletedTask;
    }
    static void PilotOptions(Form owner,TraderPilot pilot){
        using var form=new BuddyDialog{Text=Brand+"  /  Community prices",ForeColor=AtlasPaper,BackColor=AtlasInk,
            ClientSize=new(578,318),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,
            MaximizeBox=false,MinimizeBox=false,AutoScaleMode=AutoScaleMode.None,Font=owner.Font,
            TopMost=owner.TopMost,ShowInTaskbar=false};
        ThemeFrame(form);
        RadioButton Option(int index,string title)=>new(){Text=title,Checked=pilot.Mode==index,
            Bounds=new(24,16+index*36,530,34),ForeColor=AtlasPaper};
        var off=Option(0,"Off   ·   Local history only");
        var read=Option(1,"Read community prices only");
        var share=Option(2,"Read and share new trader prices");
        var details=new Label{Bounds=new(24,135,530,114),ForeColor=AtlasSoft,Text=SharingDetails};
        var save=ReportButton(form,"Apply",414,260,140,true);
        save.Click+=delegate{
            if(SaveCommunityChoice(form,pilot,share.Checked?2:read.Checked?1:0))form.DialogResult=DialogResult.OK;
        };
        form.AcceptButton=save;
        var cancel=ReportButton(form,"Cancel",262,260,140);
        cancel.DialogResult=DialogResult.Cancel;
        form.CancelButton=cancel;
        form.Controls.AddRange([off,read,share,details]);
        form.ActiveControl=share.Checked?share:read.Checked?read:off;
        form.ShowDialog(owner);
    }
    TraderPilot Pilot=>pilot??=new(Path.Combine(Path.GetDirectoryName(positionFile),"TraderCommunity"),
        new HttpClient(new SocketsHttpHandler{AllowAutoRedirect=false,UseCookies=false,
            PooledConnectionLifetime=TimeSpan.FromMinutes(5),ConnectTimeout=TimeSpan.FromSeconds(5)})
            {Timeout=TimeSpan.FromSeconds(8),MaxResponseContentBufferSize=262144});

    static IEnumerable<TraderSnapshot> CommunityPrices(TraderSnapshot[] history,PilotResult[] prices,
        bool local,string search,DateTimeOffset now){
        var bag=history.FirstOrDefault(x=>x.InventorySeen)?.Inventory??[];
        var known=CommunityItemNames();
        var names=string.IsNullOrWhiteSpace(search)?bag.Select(q=>q.Name).OfType<string>().Distinct().ToArray():
            known.Values.Where(n=>n.Contains(search.Trim(),StringComparison.OrdinalIgnoreCase)).ToArray();
        TraderQuote[] Predictions(int? roll,int rank)=>roll==null?[]:
            names.Select(n=>new TraderQuote("Estimate",0,n,null,TraderPrediction(n,rank,roll.Value)))
                .Where(q=>q.Copper.HasValue).ToArray();
        if(local){
            var index=new TraderRates();
            var priceOf=HistoryPrices(TraderBaseCopper);
            foreach(var tied in history.Where(s=>TimedLive(s) && !AtReset(s)).GroupBy(s=>s.Seen).OrderBy(g=>g.Key)){
                foreach(var visit in tied)index.Add(visit,priceOf);
                if(tied.Count()>1)index.CheckReloadTies(tied,priceOf);
            }
            foreach(var (s,rate) in index.LocalRates(now).OrderByDescending(p=>p.visit.Seen)){
                var guesses=Predictions(rate.Roll,s.Rank);
                if(guesses.Length>0)yield return s with {Inventory=guesses,Stock=[],Source="Local model"};
            }
            yield break;
        }
        foreach(var v in prices){
            var end=DateTimeOffset.FromUnixTimeSeconds(v.Until);
            if(end<=now.AddSeconds(5))continue;
            var asks=v.Stock.Where(q=>known.ContainsKey(q.Item))
                .Select(q=>new TraderQuote("Community",0,known[q.Item],q.Badge,q.Copper)).ToArray();
            yield return new(default,"Community",v.Vendor,v.Rank,end,Predictions(v.Roll,v.Rank),asks);
        }
    }
}
