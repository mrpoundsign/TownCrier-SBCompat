using System.Buffers.Binary;
using System.Text;
using Google.Protobuf;

namespace TownCrier.SBCompat.Transport;

public static class TcrpFraming
{
    public const ushort ABIMajor = 1;
    public const ushort ABIMinHostMinor = 1;
    public const int MaxFrameBytes = 16 * 1024 * 1024;
    public const string EnvIPCAddr = "TOWNCRIER_IPC_ADDR";
    public const string EnvIPCToken = "TOWNCRIER_IPC_TOKEN";

    private static readonly byte[] PreambleMagic = [(byte)'T', (byte)'C', (byte)'R', (byte)'P'];

    public static async Task WritePreambleAsync(Stream stream, ushort major, ushort minHostMinor, string token, CancellationToken ct)
    {
        var tokenBytes = Encoding.UTF8.GetBytes(token);
        if (tokenBytes.Length > 4096)
        {
            throw new ArgumentException($"Preamble token too long ({tokenBytes.Length} bytes).", nameof(token));
        }

        var buf = new byte[12 + tokenBytes.Length];
        PreambleMagic.CopyTo(buf, 0);
        BinaryPrimitives.WriteUInt16BigEndian(buf.AsSpan(4, 2), major);
        BinaryPrimitives.WriteUInt16BigEndian(buf.AsSpan(6, 2), minHostMinor);
        BinaryPrimitives.WriteUInt32BigEndian(buf.AsSpan(8, 4), (uint)tokenBytes.Length);
        tokenBytes.CopyTo(buf, 12);

        await stream.WriteAsync(buf, ct).ConfigureAwait(false);
        await stream.FlushAsync(ct).ConfigureAwait(false);
    }

    public static async Task WriteFrameAsync(Stream stream, IMessage msg, CancellationToken ct)
    {
        var payload = msg.ToByteArray();
        if (payload.Length > MaxFrameBytes)
        {
            throw new InvalidOperationException($"Frame size {payload.Length} exceeds {MaxFrameBytes} bytes.");
        }

        var hdr = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(hdr, (uint)payload.Length);
        await stream.WriteAsync(hdr, ct).ConfigureAwait(false);
        if (payload.Length > 0)
        {
            await stream.WriteAsync(payload, ct).ConfigureAwait(false);
        }
        await stream.FlushAsync(ct).ConfigureAwait(false);
    }

    public static async Task<T?> ReadFrameAsync<T>(Stream stream, MessageParser<T> parser, CancellationToken ct) where T : class, IMessage<T>
    {
        var hdr = new byte[4];
        var read = await ReadExactOrEofAsync(stream, hdr, ct).ConfigureAwait(false);
        if (read == 0)
        {
            return null;
        }
        if (read < 4)
        {
            throw new EndOfStreamException("Truncated TCRP frame header.");
        }

        var size = BinaryPrimitives.ReadUInt32BigEndian(hdr);
        if (size > MaxFrameBytes)
        {
            throw new InvalidDataException($"Frame size {size} exceeds maximum {MaxFrameBytes} bytes.");
        }

        var payload = new byte[size];
        if (size > 0)
        {
            await ReadExactAsync(stream, payload, ct).ConfigureAwait(false);
        }
        return parser.ParseFrom(payload);
    }

    private static async Task<int> ReadExactOrEofAsync(Stream stream, byte[] buf, CancellationToken ct)
    {
        var total = 0;
        while (total < buf.Length)
        {
            var n = await stream.ReadAsync(buf.AsMemory(total, buf.Length - total), ct).ConfigureAwait(false);
            if (n == 0)
            {
                return total;
            }
            total += n;
        }
        return total;
    }

    private static async Task ReadExactAsync(Stream stream, byte[] buf, CancellationToken ct)
    {
        var total = 0;
        while (total < buf.Length)
        {
            var n = await stream.ReadAsync(buf.AsMemory(total, buf.Length - total), ct).ConfigureAwait(false);
            if (n == 0)
            {
                throw new EndOfStreamException("Unexpected EOF while reading TCRP frame payload.");
            }
            total += n;
        }
    }
}
