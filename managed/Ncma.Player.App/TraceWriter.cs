#if !NCMA_SHIPPING
using System.Buffers;
using System.Buffers.Binary;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using System.Threading.Channels;

namespace Ncma.Player.App;

// Write exactly the v1 wire format on the background thread. The editor
// retains its strict reader, including rejection of unknown members.
[JsonSourceGenerationOptions(GenerationMode = JsonSourceGenerationMode.Serialization,
    IgnoreReadOnlyProperties = true, MaxDepth = 18, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(TraceHeader))]
[JsonSerializable(typeof(TraceFrame))]
[JsonSerializable(typeof(TraceFooter))]
internal partial class TraceOutputJson : JsonSerializerContext;

// SPSC. The owner publishes a value and never waits for disk. A failed or
// interrupted writer cannot create a sealed recording. Only Complete joins it.
internal sealed class TraceWriter : IDisposable
{
    private readonly Channel<TraceFrame> frames;
    private readonly Stream output;
    private readonly Thread worker;
    private readonly TraceHeader header;
    private readonly int maximum;
    private readonly long byteLimit;
    private long producerTicks, producerBytes, writerTicks, writerBytes, bytes;
    private ulong produced, written, queueDrops, budgetDrops;
    private Exception? failure;
    private bool closed;

    internal TraceWriter(TraceHeader header, Stream destination, int capacity = 256,
        int maximum = TraceFormat.MaxFrames, long byteLimit = TraceFormat.MaxBytes)
    {
        if (capacity is < 1 or > 4096 || maximum is < 1 or > TraceFormat.MaxFrames ||
            byteLimit is < 16384 or > TraceFormat.MaxBytes) throw new ArgumentOutOfRangeException();
        this.header = header;
        this.maximum = maximum;
        this.byteLimit = byteLimit;
        output = destination;
        frames = Channel.CreateBounded<TraceFrame>(new BoundedChannelOptions(capacity)
        {
            SingleReader = true, SingleWriter = true, AllowSynchronousContinuations = false,
            FullMode = BoundedChannelFullMode.Wait
        });
        worker = new Thread(Consume) { IsBackground = true, Name = "Ncma profile output" };
        worker.Start();
    }

    internal void Publish(in TraceFrame frame)
    {
        if (closed) throw new ObjectDisposedException(nameof(TraceWriter));
        long start = Stopwatch.GetTimestamp(), allocated = GC.GetAllocatedBytesForCurrentThread();
        if (++produced > (ulong)maximum) budgetDrops++;
        else if (!frames.Writer.TryWrite(frame)) queueDrops++;
        producerBytes += GC.GetAllocatedBytesForCurrentThread() - allocated;
        producerTicks += Stopwatch.GetTimestamp() - start;
    }

    // The final negative-length block seals all preceding data and the footer.
    private readonly IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    private ulong unwritten;
    private bool exhausted;
    private long steadyTicks, steadyBytes;
    private ArrayBufferWriter<byte>? scratch;
    private Utf8JsonWriter? json;
    private void Append(ReadOnlySpan<byte> data)
    {
        output.Write(data);
        hash.AppendData(data);
        bytes += data.Length;
    }

    private void Block<T>(T item, JsonTypeInfo<T> type, bool final = false)
    {
        ReadOnlySpan<byte> payload;
        if (header.ReusesBuffer && typeof(T) == typeof(TraceFrame))
        {
            // Worker-local storage. Each prefix and payload is written and hashed
            // synchronously before reuse. The owner has no reference to this buffer.
            scratch ??= new ArrayBufferWriter<byte>(16 * 1024);
            scratch.ResetWrittenCount();
            if (json == null) json = new(scratch);
            else json.Reset(scratch);
            JsonSerializer.Serialize(json, item, type);
            json.Flush();
            payload = scratch.WrittenSpan;
        }
        else payload = JsonSerializer.SerializeToUtf8Bytes(item, type);
        if (payload.Length > TraceFormat.MaxBlock)
        {
            if (item is TraceFrame) { ++unwritten; return; }
            throw new InvalidDataException("profile_block_budget");
        }
        if (bytes + 4 + payload.Length + (final ? 32 : Math.Min(byteLimit / 4, TraceFormat.MaxBlock + 36L)) > byteLimit)
        {
            if (item is TraceFrame) { exhausted = true; ++unwritten; return; }
            throw new IOException("profile_file_budget");
        }
        Span<byte> prefix = stackalloc byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(prefix, final ? -payload.Length : payload.Length);
        Append(prefix);
        Append(payload);
    }

    private void Consume()
    {
        try
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            long start = Stopwatch.GetTimestamp();
            Append(TraceFormat.Magic);
            var format = TraceOutputJson.Default;
            Block(header, format.TraceHeader);
            TraceFrame previous = default;
            writerTicks = Stopwatch.GetTimestamp() - start;
            while (frames.Reader.WaitToReadAsync().AsTask().GetAwaiter().GetResult())
            {
                start = Stopwatch.GetTimestamp();
                while (frames.Reader.TryRead(out var next))
                {
                    if (!exhausted)
                    {
                        ulong priorDrops = unwritten;
                        long frameStart = Stopwatch.GetTimestamp(), frameBytes = GC.GetAllocatedBytesForCurrentThread();
                        if (written != 0 && TraceFormat.CanReuse(previous, next) &&
                            (ReferenceEquals(next.View!.Scene!.Draws, previous.View!.Scene!.Draws) ||
                                next.View.Scene.Draws.AsSpan().SequenceEqual(previous.View.Scene.Draws)))
                        {
                            var inline = next.View with { Scene = next.View.Scene with { Draws = [] },
                                SameDrawsAs = previous.Loop.Sequence };
                            Block(next with { View = inline }, format.TraceFrame);
                        }
                        else Block(next, format.TraceFrame);
                        if (unwritten == priorDrops)
                        {
                            previous = next;
                            // First-use serializer metadata and buffer sizing belong
                            // to the total, excluded only from the steady-state row.
                            if (written > 0)
                            {
                                steadyTicks += Stopwatch.GetTimestamp() - frameStart;
                                steadyBytes += GC.GetAllocatedBytesForCurrentThread() - frameBytes;
                            }
                            written++;
                        }
                    }
                    else unwritten++;
                }
                writerTicks += Stopwatch.GetTimestamp() - start;
            }
            writerBytes = GC.GetAllocatedBytesForCurrentThread() - before;
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            failure = e;
            frames.Writer.TryComplete();
        }
        finally { json?.Dispose(); }
    }

    private void Drain()
    {
        if (closed) throw new ObjectDisposedException(nameof(TraceWriter));
        closed = true;
        frames.Writer.TryComplete();
        worker.Join();
    }

    internal TraceFooter Finish(TraceFooter end)
    {
        Drain();
        try
        {
            if (failure != null) throw new IOException("profile_write_failed", failure);
            var result = end with { Produced = produced, Written = written, QueueDrops = queueDrops,
                BudgetDrops = budgetDrops + unwritten, ProducerTicks = producerTicks, ProducerAllocated = producerBytes,
                WriterTicks = writerTicks, WriterAllocated = writerBytes,
                SteadyWriterTicks = steadyTicks, SteadyWriterAllocated = steadyBytes };
            Block(result, TraceOutputJson.Default.TraceFooter, true);
            output.Write(hash.GetHashAndReset());
            if (output is FileStream file) file.Flush(true);
            else output.Flush();
            return result;
        }
        finally { hash.Dispose(); output.Dispose(); }
    }

    public void Dispose()
    {
        if (closed) return;
        Drain();
        hash.Dispose();
        output.Dispose();
    }
}
#endif
