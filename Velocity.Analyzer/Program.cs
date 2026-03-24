using System.IO.Pipelines;
using System.Diagnostics;
using System.Buffers;
using Velocity.Core.Models;

// --- 1. DYNAMIC PATH RESOLUTION ---
string fileName = "market_data.csv";
string current = AppContext.BaseDirectory;

// Look up to 6 levels up to find the file at the solution root
for (int i = 0; i < 6; i++)
{
    string testPath = Path.Combine(current, fileName);
    if (File.Exists(testPath))
    {
        fileName = testPath;
        break;
    }
    current = Path.GetDirectoryName(current) ?? current;
}

if (!File.Exists(fileName))
{
    Console.WriteLine($"Error: Could not find market_data.csv. Current search path: {Path.GetFullPath(fileName)}");
    return;
}

Console.WriteLine($"Found file at: {fileName}");
Console.WriteLine("=== Velocity High-Speed Analyzer (V1 - Reading Only) ===");

// --- 2. PREPARE PERFORMANCE METRICS ---
Stopwatch sw = Stopwatch.StartNew();

// 3. Open the file with High-Performance flags
// Using a large 1MB buffer and SequentialScan hint for the OS
using var fs = new FileStream(fileName, FileMode.Open, FileAccess.Read, FileShare.None, 1024 * 1024, FileOptions.SequentialScan);

// CRITICAL: Capture the length BEFORE the PipeReader closes the stream
long fileLength = fs.Length; 

// 4. Create a PipeReader to wrap the stream
var reader = PipeReader.Create(fs);
long totalLines = 0;

// --- 5. MAIN PROCESSING LOOP ---
while (true)
{
    // Read a chunk of data from the pipe asynchronously
    ReadResult result = await reader.ReadAsync();
    ReadOnlySequence<byte> buffer = result.Buffer;

    try
    {
        // Process as many full lines as possible in the current buffer
        totalLines += ProcessLines(ref buffer);

        // Tell the pipe how much we've actually consumed and what's left
        reader.AdvanceTo(buffer.Start, buffer.End);

        // Stop if we've reached the end of the file
        if (result.IsCompleted) break;
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Parsing error: {ex.Message}");
        break;
    }
}

// Finalize the pipe and stop the timer
await reader.CompleteAsync();
sw.Stop();

// --- 6. RESULTS ---
double seconds = sw.Elapsed.TotalSeconds;
double throughput = (fileLength / 1024.0 / 1024.0) / seconds;

Console.WriteLine("-------------------------------------------");
Console.WriteLine($"Total Lines Processed : {totalLines:N0}");
Console.WriteLine($"Analysis Time         : {seconds:F2} seconds");
Console.WriteLine($"Read Throughput       : {throughput:F2} MB/s");
Console.WriteLine("-------------------------------------------");

// --- 7. LINE PROCESSING LOGIC (High Performance) ---
static long ProcessLines(ref ReadOnlySequence<byte> buffer)
{
    long lines = 0;
    
    // SequenceReader is a high-level helper to navigate across multiple memory segments
    SequenceReader<byte> seqReader = new SequenceReader<byte>(buffer);

    // Efficiently look for the newline character (0x0A = \n)
    while (seqReader.TryReadTo(out ReadOnlySpan<byte> _, (byte)'\n'))
    {
        // For now, we only count lines.
        // This is where the SIMD parsing will be plugged in later.
        lines++;
    }

    // Capture what's left (the part of the line that was cut off)
    buffer = seqReader.UnreadSequence;
    return lines;
}