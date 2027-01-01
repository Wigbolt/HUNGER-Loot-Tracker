// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;

partial class Loot {
    internal static void CheckDailyCatalog(string folder){
        var local=LocalDailies();
        if(folder=="live"){
            using var client=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false});
            client.DefaultRequestHeaders.UserAgent.ParseAdd("HUNGER-Buddy/1.0");
            client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en");
            using var cancel=new CancellationTokenSource(20000);
            var live=FetchDailies(client,cancel.Token).GetAwaiter().GetResult();
            Console.WriteLine($"Live {live.Entries.Length}, new {Difference(live.Entries,local).Length}, missing {Difference(local,live.Entries).Length}");
            return;
        }
        var names=DailyGivers(File.ReadAllText(Path.Combine(folder,"index.html")));
        var remote=names.SelectMany(n=>DailyPage(n,File.ReadAllText(Path.Combine(folder,n+".html")))).ToArray();
        if(remote.Length!=32 || Difference(remote,local).Length+Difference(local,remote).Length!=0)
            throw new Exception("Daily baseline");
        var now=DateTime.UtcNow;
        if(!FreshDailies(new(now,remote),now) || FreshDailies(new(now,remote),now.AddDays(1)) ||
            FreshDailies(new(now,remote),now.AddHours(-1)))throw new Exception("Cache clock");
        var changed=remote.Skip(1).Append(new DailyEntry("piro","Test objective")).ToArray();
        if(Difference(changed,local).Single().Title!="Test objective" || Difference(local,changed).Length!=1)
            throw new Exception("Delta");
        foreach(var bad in new Action[]{()=>DailyGivers("<html>error"),()=>DailyPage("piro","missing"),
            ()=>DailyPage("new-giver","<html>error</html>"),
            ()=>DailyPage("piro",File.ReadAllText(Path.Combine(folder,"piro.html")).Replace("12 repeatable","13 repeatable")),
            ()=>DailyPage("piro",File.ReadAllText(Path.Combine(folder,"eloise.html")))}){
            try{bad();throw new Exception("Invalid catalog accepted");}catch(InvalidDataException){}
        }
        Console.WriteLine("PASS 32 daily titles, changes, cache and malformed pages");
    }
}
