// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

partial class Loot {
    const string DailySource="https://www.hunger-companion.com/quests";
    sealed record DailyEntry(string Giver,string Title);
    sealed record DailySnapshot(DateTime Checked,DailyEntry[] Entries);
    static string DailyKey(string value)=>new(value.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
    static DailyEntry[] LocalDailies()=>questDefinitions.Value.Where(q=>q.Kind=="daily")
        .Select(q=>new DailyEntry(q.Giver,q.English)).ToArray();
    static HashSet<string> DailyKeys(IEnumerable<DailyEntry> rows)=>rows
        .Select(row=>DailyKey(row.Giver)+"/"+DailyKey(row.Title)).ToHashSet();
    static DailyEntry[] Difference(DailyEntry[] rows,DailyEntry[] other){
        var known=DailyKeys(other);
        return rows.Where(row=>!known.Contains(DailyKey(row.Giver)+"/"+DailyKey(row.Title))).ToArray();
    }
    static string[] DailyGivers(string index){
        if(!index.Contains("</html>"))throw new InvalidDataException();
        var names=Regex.Matches(index,"class=\"pcd\"\\s+href=\"/quests/([a-z0-9-]{1,60})\"",
            RegexOptions.CultureInvariant,TimeSpan.FromSeconds(1)).Select(m=>m.Groups[1].Value).ToArray();
        if(names.Length!=index.Split("class=\"pcd\"").Length-1 || names.Length is 0 or >24 || names.Distinct().Count()!=names.Length ||
            LocalDailies().Any(q=>!names.Any(n=>DailyKey(n)==DailyKey(q.Giver))))throw new InvalidDataException();
        return names;
    }
    static DailyEntry[] DailyPage(string giver,string html){
        var rows=new List<DailyEntry>();
        var cards=html.Split("class=\"quest-card quest-card--repeat",StringSplitOptions.None);
        var count=Regex.Match(html,@"\b([0-9]{1,3}) repeatable\b");
        if(!html.Contains("</html>") || !html.Contains("rel=\"canonical\" href=\"https://hunger-companion.com/quests/"+giver+"\"") ||
            !int.TryParse(count.Groups[1].Value,out int total) || total!=cards.Length-1)throw new InvalidDataException();
        foreach(string part in cards.Skip(1)){
            int end=part.IndexOf("</a>",StringComparison.Ordinal);
            if(end<0)throw new InvalidDataException();
            string card=part[..end];
            if(!card.Contains("href=\"/quests/"+giver+"/"))throw new InvalidDataException();
            if(!card.Contains("quest-card__kind--daily\"")){
                if(!card.Contains("quest-card__kind--weekly\"") && !card.Contains("quest-card__kind--monthly\""))
                    throw new InvalidDataException();
                continue;
            }
            var match=Regex.Match(card,"class=\"quest-card__title\">([^<]+)</span>");
            string title=WebUtility.HtmlDecode(match.Groups[1].Value.Trim());
            if(title.Length is 0 or >120 || title.Any(char.IsControl) || DailyKey(title)=="")throw new InvalidDataException();
            rows.Add(new(giver,title));
        }
        if(html.Split("quest-card__kind--daily").Length-1!=rows.Count ||
            (rows.Count==0 && LocalDailies().Any(q=>DailyKey(q.Giver)==DailyKey(giver))) ||
            DailyKeys(rows).Count!=rows.Count)throw new InvalidDataException();
        return rows.ToArray();
    }
    static async Task<DailySnapshot> FetchDailies(HttpClient client,CancellationToken cancel){
        string index=await client.GetStringAsync(DailySource,cancel).ConfigureAwait(false);
        var entries=new List<DailyEntry>();
        foreach(string giver in DailyGivers(index)){
            string page=await client.GetStringAsync(DailySource+"/"+giver,cancel).ConfigureAwait(false);
            entries.AddRange(DailyPage(giver,page));
        }
        return new(DateTime.UtcNow,entries.ToArray());
    }
    static bool FreshDailies(DailySnapshot saved,DateTime now)=>saved?.Entries is {Length:>0 and <=512} rows &&
        saved.Checked<=now && now-saved.Checked<TimeSpan.FromDays(1) &&
        rows.All(r=>r?.Giver is {Length:>0 and <=60} && r.Title is {Length:>0 and <=120});
    static DateTime dailyRetry;
    static async Task<DailySnapshot> CheckDailies(string path){
        try{
            var saved=UserData.ReadJson<DailySnapshot>(path);
            if(FreshDailies(saved,DateTime.UtcNow))return saved;
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException){}
        if(DateTime.UtcNow<dailyRetry)return null;
        dailyRetry=DateTime.UtcNow.AddMinutes(15);
        using var limit=new CancellationTokenSource(TimeSpan.FromSeconds(20));
        using var client=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false}){
            MaxResponseContentBufferSize=1_000_000};
        client.DefaultRequestHeaders.UserAgent.ParseAdd("HUNGER-Buddy/1.0");
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en");
        var result=await FetchDailies(client,limit.Token).ConfigureAwait(false);
        UserData.SaveJson(path,result);
        return result;
    }

    static async Task DailyFeedback(Control form,LinkLabel link){
        var local=LocalDailies();
        string offline=$"Dailies · {local.Length} local · check unavailable";
        link.Text="Checking daily quests…";
        try{
            string path=Path.Combine(Path.GetDirectoryName(UserData.PositionPath),"daily-catalog.json");
            var snapshot=await Task.Run(()=>CheckDailies(path));
            if(form.IsDisposed || form.Disposing)return;
            if(snapshot==null){link.Text=offline;return;}
            var added=Difference(snapshot.Entries,local);
            var absent=Difference(local,snapshot.Entries);
            string date=snapshot.Checked.ToLocalTime().ToString("g");
            link.Text=added.Length+absent.Length==0?
                $"Dailies · {local.Length} matched":
                $"Dailies · {added.Length} new · {absent.Length} missing";
            link.Text+="    ·    "+date+"    ›";
            string Section(string heading,DailyEntry[] entries)=>entries.Length==0?"":"\n\n"+heading+"\n"+
                string.Join("\n",entries.Select(e=>e.Giver+"  ·  "+e.Title));
            string details="Checked titles and quest givers only. Your quest list is unchanged."+
                Section("New or renamed",added)+
                Section("Missing or renamed",absent);
            link.LinkArea=new LinkArea(0,link.Text.Length);
            link.Tag=details+"\n\n"+DailySource;
        }catch(Exception e) when(e is HttpRequestException or OperationCanceledException or IOException or
            InvalidDataException or UnauthorizedAccessException or RegexMatchTimeoutException or InvalidOperationException){
            if(!form.IsDisposed && !form.Disposing)link.Text=offline;
        }
    }
}
