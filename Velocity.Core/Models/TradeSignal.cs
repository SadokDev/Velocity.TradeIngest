using System.Buffers.Text;
using System.Runtime.CompilerServices;

namespace Velocity.Core.Models;

public readonly struct TradeSignal
{
    public readonly long Timestamp;
    public readonly int InstrumentId;
    public readonly byte Side;
    public readonly long PriceScaled;
    public readonly int Quantity;
    public readonly ushort Flags;
    public readonly uint Checksum;

    public TradeSignal(long ts, int id, byte side, long price, int qty, ushort flags, uint ck)
    {
        Timestamp = ts; InstrumentId = id; Side = side; 
        PriceScaled = price; Quantity = qty; Flags = flags; Checksum = ck;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int WriteToUtf8(Span<byte> dest)
    {
        int total = 0;
        int b;

        // Manual unrolling of the write process
        Utf8Formatter.TryFormat(Timestamp, dest.Slice(total), out b); total += b;
        dest[total++] = (byte)',';

        Utf8Formatter.TryFormat(InstrumentId, dest.Slice(total), out b); total += b;
        dest[total++] = (byte)',';

        Utf8Formatter.TryFormat(Side, dest.Slice(total), out b); total += b;
        dest[total++] = (byte)',';

        Utf8Formatter.TryFormat(PriceScaled, dest.Slice(total), out b); total += b;
        dest[total++] = (byte)',';

        Utf8Formatter.TryFormat(Quantity, dest.Slice(total), out b); total += b;
        dest[total++] = (byte)',';

        Utf8Formatter.TryFormat(Flags, dest.Slice(total), out b); total += b;
        dest[total++] = (byte)',';

        Utf8Formatter.TryFormat(Checksum, dest.Slice(total), out b); total += b;
        dest[total++] = (byte)'\n';

        return total;
    }
}