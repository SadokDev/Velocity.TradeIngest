using System.Buffers;
using System.Diagnostics;
using Velocity.Core.Models;

// --- CONFIGURATION ---
//const string FileName = "market_data.csv";
// In Velocity.Generator/Program.cs
const string FileName = "../../../../../market_data.csv";
const long TargetSizeInBytes = 1_500_000_000; // ~1.5 GB
const int BufferSize = 1024 * 1024;           // 1MB Buffer (L2 cache friendly)

Console.WriteLine("=== Velocity High-Speed Generator (V2) ===");
Console.WriteLine($"Target size: {TargetSizeInBytes / 1024 / 1024} MB");

// --- INITIALIZATION ---
// Initial state for Xorshift64 fast random
ulong state = (ulong)DateTime.UtcNow.Ticks;
// Initial timestamp to increment manually (prevents 30M+ syscalls)
long currentTicks = DateTime.UtcNow.Ticks; 

Stopwatch sw = Stopwatch.StartNew();

// Using a 64KB internal buffer for FileStream + SequentialScan hint
using var fs = new FileStream(FileName, FileMode.Create, FileAccess.Write, FileShare.None, 64 * 1024, FileOptions.SequentialScan);

// Rent memory from the pool to avoid GC overhead
byte[] buffer = ArrayPool<byte>.Shared.Rent(BufferSize);
int offset = 0;
long totalBytesWritten = 0;
long rowCount = 0;

try
{
    while (totalBytesWritten < TargetSizeInBytes)
    {
        // 1. Xorshift64: Ultra-fast pseudo-random generation (No locks, no overhead)
        state ^= state << 13; 
        state ^= state >> 7; 
        state ^= state << 17;
        
        // 2. Simulate time advancing (1 tick = 100ns)
        currentTicks++; 

        // 3. Create the struct on the stack
        var signal = new TradeSignal(
            ts: currentTicks,
            id: (int)(state % 5000),
            side: (byte)(state % 2),
            price: (long)(state % 100000),
            qty: (int)(state % 1000),
            flags: 0x1,
            ck: (uint)(state % 999)
        );

        // 4. Buffer safety check (TradeSignal max size is approx 128 bytes)
        if (offset > BufferSize - 128)
        {
            fs.Write(buffer, 0, offset);
            totalBytesWritten += offset;
            offset = 0;
        }

        // 5. Direct Byte Forging (Zero-allocation)
        offset += signal.WriteToUtf8(buffer.AsSpan(offset));
        rowCount++;
    }

    // Final flush for the remaining data in buffer
    if (offset > 0)
    {
        fs.Write(buffer, 0, offset);
        totalBytesWritten += offset;
    }
}
finally
{
    // Always return the rented buffer to the pool
    ArrayPool<byte>.Shared.Return(buffer);
}

sw.Stop();

// --- RESULTS ---
double seconds = sw.Elapsed.TotalSeconds;
double throughput = (totalBytesWritten / 1024.0 / 1024.0) / seconds;

Console.WriteLine("-------------------------------------------");
Console.WriteLine($"Rows generated : {rowCount:N0}");
Console.WriteLine($"Elapsed time   : {seconds:F2} seconds");
Console.WriteLine($"Throughput     : {throughput:F2} MB/s");
Console.WriteLine("-------------------------------------------");