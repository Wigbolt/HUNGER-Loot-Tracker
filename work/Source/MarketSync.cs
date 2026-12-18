// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

partial class Loot {
    const string MarketEndpoint="https://hunger-buddy-market.hunger-buddy-market.workers.dev/v1/market";
    Dictionary<string,List<Bid>> marketSnapshot;
    CancellationTokenSource marketStop;

    void StartMarketSync(){
        if(!setup.Market || marketStop!=null)return;
        marketStop=new CancellationTokenSource();
        marketSnapshot=new(StringComparer.OrdinalIgnoreCase);
        _=SyncMarket(marketStop.Token);
    }
    void StopMarketSync(){
        marketStop?.Cancel();
        marketStop?.Dispose();
        marketStop=null;
    }
    static async Task<Dictionary<string,List<Bid>>> DownloadMarket(HttpClient http,CancellationToken cancel){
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
        return fresh;
    }
    async Task SyncMarket(CancellationToken cancel){
        using var http=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false}){
            Timeout=TimeSpan.FromSeconds(12),MaxResponseContentBufferSize=1_000_000};
        while(!cancel.IsCancellationRequested){
            try{
                var next=await DownloadMarket(http,cancel);
                if(cancel.IsCancellationRequested)return;
                marketSnapshot=next;
                RefreshTrading();
                WriteLog("MARKET updated "+next.Count+" items");
            }catch(HttpRequestException ex) when(ex.StatusCode is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden){
                if(cancel.IsCancellationRequested)return;
                marketSnapshot.Clear();
                RefreshTrading();
                WriteLog("MARKET request rejected");
            }catch(Exception ex) when(ex is HttpRequestException or OperationCanceledException or IOException or
                JsonException or FormatException){
                if(cancel.IsCancellationRequested)return;
                WriteLog("MARKET unavailable "+ex.GetType().Name);
            }
            if(cancel.IsCancellationRequested)return;
            try{await Task.Delay(TimeSpan.FromMinutes(5),cancel);}
            catch(OperationCanceledException){return;}
        }
    }
}
