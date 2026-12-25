// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

internal static class MarketClient {
    const string MarketEndpoint="https://hunger-buddy-market.hunger-buddy-market.workers.dev/v1/market";
    internal static HttpClient CreateClient()=>new HttpClient(new HttpClientHandler{AllowAutoRedirect=false}){
            Timeout=TimeSpan.FromSeconds(12),MaxResponseContentBufferSize=1_000_000};
    internal static async Task<Dictionary<string,List<Bid>>> Download(HttpClient http,CancellationToken cancel){
        using var response=await http.GetAsync(MarketEndpoint,cancel).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        var rows=JsonSerializer.Deserialize<Bid[]>(await response.Content.ReadAsByteArrayAsync(cancel).ConfigureAwait(false));
        var fresh=new Dictionary<string,List<Bid>>(StringComparer.OrdinalIgnoreCase);
        foreach(var b in rows??throw new JsonException()){
            if(b==null || string.IsNullOrWhiteSpace(b.Name) || b.Quantity<=0 || b.Price<0 || b.Count<=0 ||
                string.IsNullOrEmpty(b.ItemId) || b.Side is not ("buy" or "sell"))throw new JsonException();
            if(!fresh.TryGetValue(b.Name,out var group))fresh[b.Name]=group=new();
            group.Add(b);
        }
        cancel.ThrowIfCancellationRequested();
        return fresh;
    }
}
