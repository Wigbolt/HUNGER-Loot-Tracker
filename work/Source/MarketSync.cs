// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

partial class Loot {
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
    async Task SyncMarket(CancellationToken cancel){
        using var http=MarketClient.CreateClient();
        while(!cancel.IsCancellationRequested){
            try{
                var next=await MarketClient.Download(http,cancel);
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
