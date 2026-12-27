// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

internal static class MarketClient {
    const string MarketEndpoint="https://hunger-buddy-market.hunger-buddy-market.workers.dev/v1/market";
    internal static HttpClient CreateClient()=>new HttpClient(new HttpClientHandler{AllowAutoRedirect=false}){
            Timeout=TimeSpan.FromSeconds(12),MaxResponseContentBufferSize=1_000_000};
    internal static async Task<Dictionary<string,List<Bid>>> Download(HttpClient http,CancellationToken cancel,
        IReadOnlyDictionary<string,string> catalog=null){
        using var response=await http.GetAsync(MarketEndpoint,cancel).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        using var document=JsonDocument.Parse(await response.Content.ReadAsByteArrayAsync(cancel).ConfigureAwait(false),
            new JsonDocumentOptions{AllowDuplicateProperties=false});
        if(document.RootElement.ValueKind!=JsonValueKind.Array)throw new JsonException();
        var fresh=Index(document.RootElement.EnumerateArray().Select(RemoteOrder),catalog);
        cancel.ThrowIfCancellationRequested();
        return fresh;
    }
    static Bid RemoteOrder(JsonElement row){
        // Bid defaults to buy for legacy local files only. Reject shadow fields too.
        if(row.ValueKind!=JsonValueKind.Object || !row.TryGetProperty("Side",out _) ||
            row.EnumerateObject().Any(p=>!p.NameEquals("Side") && p.Name.Equals("Side",StringComparison.OrdinalIgnoreCase)))
            throw new JsonException();
        var bid=row.Deserialize<Bid>();
        if(!MarketRules.ValidOrder(bid) || string.IsNullOrWhiteSpace(bid.ItemId))throw new JsonException();
        return bid;
    }
    internal static Dictionary<string,List<Bid>> Index(IEnumerable<Bid> rows,IReadOnlyDictionary<string,string> catalog){
        var fresh=new Dictionary<string,List<Bid>>(StringComparer.OrdinalIgnoreCase);
        foreach(var b in rows){
            string name=catalog?.GetValueOrDefault(b.Name)??b.Name;
            if(!fresh.TryGetValue(name,out var group))fresh[name]=group=new();
            else{
                if(group[0].ItemId!=b.ItemId)throw new JsonException("Ambiguous market item");
                name=group[0].Name;
            }
            group.Add(name==b.Name?b:b with {Name=name});
        }
        return fresh;
    }
}
