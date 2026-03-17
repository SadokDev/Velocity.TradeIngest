namespace Velocity.Core.Models;

public readonly struct TradeSignal
{
    public readonly long Timestamp;
    public readonly long InstrumentId;
    public readonly byte Side;
    public readonly long PriceScaled;
    public readonly int Quantity;
    public readonly ushort Flags;
    public readonly uint Checksum;
}