using System.Buffers;
using System.Buffers.Text;
using System.Diagnostics;
using Velocity.Core.Models;

// --- CONFIGURATION ---
const string FileName = "market_data.csv";
const long TargetSizeInBytes = 1_500_000_000; // ~1.5 GB
const int BufferSize = 1024 * 1024;           // 1MB Buffer (L2 cache friendly)

Console.WriteLine("=== Velocity Market Data Generator ===");
Console.WriteLine($"Target: {TargetSizeInBytes / 1024 / 1024} MB");

Stopwatch sw = Stopwatch.StartNew();
long totalBytesWritten = 0;
long rowCount = 0;

// Fast Random for simulation purposes
Random rng = new Random();

// --- WRITE STREAM ---
// FileOptions.SequentialScan optimizes sequential I/O for SSDs
using var fs = new FileStream(FileName, FileMode.Create, FileAccess.Write, FileShare.None, 4096, FileOptions.SequentialScan);

// Rent a buffer from the pool to avoid repeated allocations
byte[] buffer = ArrayPool<byte>.Shared.Rent(BufferSize);
int offset = 0;

try
{
    while (totalBytesWritten < TargetSizeInBytes)
    {
        // 1. Simulate financial data (TradeSignal)
        long ts = DateTime.UtcNow.Ticks;
        int instId = rng.Next(1000, 9999);
        byte side = (byte)rng.Next(0, 2); // 0 = Buy, 1 = Sell
        long price = rng.Next(10000, 50000);
        int qty = rng.Next(1, 1000);
        ushort flags = 0x1;
        uint checksum = (uint)(ts % 1000);

        // 2. Buffer space check (256 bytes margin)
        if (offset > BufferSize - 256)
        {
            fs.Write(buffer, 0, offset);
            totalBytesWritten += offset;
            offset = 0;
        }

        // 3. UTF-8 Byte Forging (Zero-Allocation)
        Span<byte> span = buffer.AsSpan(offset);
        int written = 0;

        // Col 1: Timestamp
        Utf8Formatter.TryFormat(ts, span.Slice(written), out int b); written += b;
        span[written++] = (byte)',';

        // Col 2: InstrumentID
        Utf8Formatter.TryFormat(instId, span.Slice(written), out b); written += b;
        span[written++] = (byte)',';

        // Col 3: Side
        Utf8Formatter.TryFormat(side, span.Slice(written), out b); written += b;
        span[written++] = (byte)',';

        // Col 4: Price
        Utf8Formatter.TryFormat(price, span.Slice(written), out b); written += b;
        span[written++] = (byte)',';

        // Col 5: Quantity
        Utf8Formatter.TryFormat(qty, span.Slice(written), out b); written += b;
        span[written++] = (byte)',';

        // Col 6: Flags
        Utf8Formatter.TryFormat(flags, span.Slice(written), out b); written += b;
        span[written++] = (byte)',';

        // Col 7: Checksum + Newline
        Utf8Formatter.TryFormat(checksum, span.Slice(written), out b); written += b;
        span[written++] = (byte)'\n';

        offset += written;
        rowCount++;
    }

    // Final Flush for remaining buffer data
    if (offset > 0)
    {
        fs.Write(buffer, 0, offset);
        totalBytesWritten += offset;
    }
}
finally
{
    // Always return memory to the pool
    ArrayPool<byte>.Shared.Return(buffer);
}

sw.Stop();
Console.WriteLine($"--- Generation Complete ---");
Console.WriteLine($"Rows generated : {rowCount:N0}");
Console.WriteLine($"Elapsed time   : {sw.Elapsed.TotalSeconds:F2} seconds");
Console.WriteLine($"Throughput     : {(totalBytesWritten / 1024 / 1024 / sw.Elapsed.TotalSeconds):F2} MB/s");