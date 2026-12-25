// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
// Test-only counters. Sample once per half second after a complete frame.
using System;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;

sealed class ReplayPerformance : IDisposable
{
    [StructLayout(LayoutKind.Sequential)]
    struct Memory {
        public uint Size, Faults;
        public UIntPtr PeakWorkingSet, WorkingSet, PeakPaged, Paged, PeakNonPaged, NonPaged,
            Pagefile, PeakPagefile, PrivateBytes;
    }
    [DllImport("psapi.dll", SetLastError=true)]
    static extern bool GetProcessMemoryInfo(IntPtr process, out Memory info, uint size);
    [DllImport("kernel32.dll", SetLastError=true)]
    static extern bool GetProcessTimes(IntPtr process,out long created,out long exited,out long kernel,out long user);

    readonly Process self=Process.GetCurrentProcess();
    readonly StreamWriter log;
    readonly Stopwatch clock=new Stopwatch();
    readonly long initialCpu;
    long lastMs;
    IntPtr decoder;
    Memory childMemory;
    static long Cpu(IntPtr handle)
    {
        long created,exited,kernel,user;
        if(!GetProcessTimes(handle,out created,out exited,out kernel,out user))
            throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        return kernel+user;
    }

    public ReplayPerformance(string output)
    {
        log=new StreamWriter(Path.Combine(Path.GetDirectoryName(output),"performance.csv"));
        log.AutoFlush=true;
        log.WriteLine("elapsedMs,frames,panels,processors,trackerCpuMs,trackerRam,trackerPeakRam,trackerPrivate,decoderCpuMs,decoderRam,decoderPeakRam,decoderPrivate,managedBytes,gen0,gen1,gen2");
        initialCpu=Cpu(self.Handle);
        clock.Start();
    }
    public void Start(Process process)
    {
        // Keep the child handle open through the last CPU reading after exit.
        decoder=process.Handle;
        Sample(0,0,true);
    }
    public void Sample(int frames,int panels,bool force=false)
    {
        if(!force && clock.ElapsedMilliseconds-lastMs<500) return;
        Memory mem,child;
        uint size=(uint)Marshal.SizeOf(typeof(Memory));
        if(!GetProcessMemoryInfo(self.Handle,out mem,size))
            throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        // After decoder shutdown keep its last active memory sample.
        if(GetProcessMemoryInfo(decoder,out child,size) && child.WorkingSet!=UIntPtr.Zero)
            childMemory=child;
        long cpu=Cpu(self.Handle)-initialCpu,decodeCpu=Cpu(decoder);
        lastMs=clock.ElapsedMilliseconds;
        log.WriteLine(String.Join(",",new object[]{lastMs,frames,panels,Environment.ProcessorCount,
            cpu/10000.0,mem.WorkingSet,mem.PeakWorkingSet,mem.PrivateBytes,
            decodeCpu/10000.0,childMemory.WorkingSet,childMemory.PeakWorkingSet,childMemory.PrivateBytes,
            GC.GetTotalMemory(false),GC.CollectionCount(0),GC.CollectionCount(1),GC.CollectionCount(2)}));
    }
    public void Dispose() { log.Dispose(); self.Dispose(); }
}
