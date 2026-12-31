using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using Ncma.Application;
using Ncma.Editor.Services;

namespace Ncma.Export;

public sealed record GameArchive(string Payload, string Zip, string Sha256, long Bytes, int Files, string Extracted);

internal static class GameArchiveWriter
{
    private static readonly DateTimeOffset Timestamp = new(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);

    internal static GameArchive Write(ExportReceipt review, CancellationToken token)
    {
        if (review.Step is not (ExportStep.Completed or ExportStep.Staged))
            throw new InvalidOperationException("export_zip_requires_product");
        token.ThrowIfCancellationRequested();
        var target = review.Target;
        using var journal = new ExportJournal(target.Destination, target.ParentIdentity, create: false);
        journal.Resume(review);
        string root = review.Step == ExportStep.Completed ? target.Destination : review.Staging;
        var payload = ExportTransaction.Candidate(review, root);
        ExportTransaction.RequireSpace(new DriveInfo(Path.GetPathRoot(root)!).AvailableFreeSpace, checked(2 * payload.Size));
        using var pins = new WorkflowPhysicalPins();
        pins.Directory(review.Folder);
        pins.Directory(root);
        string output = pins.CreateStageChild(review.Folder, "zip-" + Guid.NewGuid().ToString("N"));
        string archive = Path.Combine(output, "NcmaPlayer.zip");
        var names = payload.Files.Select(f => f.Path).Append(GamePayload.IndexName).ToArray();
        using (var file = new FileStream(archive, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            using (var writer = new ZipArchive(file, ZipArchiveMode.Create, true))
            {
                foreach (string key in names)
                {
                    token.ThrowIfCancellationRequested();
                    var item = writer.CreateEntry(key, CompressionLevel.Fastest);
                    item.LastWriteTime = Timestamp;
                    using var input = File.OpenRead(Path.Combine(root, key));
                    WorkflowPhysicalPins.ValidateHandle(input.SafeFileHandle, false);
                    using var dest = item.Open();
                    input.CopyTo(dest);
                }
            }
            file.Flush(true);
        }
        string extracted = pins.CreateStageChild(output, "expanded");
        using var stream = File.OpenRead(archive);
        WorkflowPhysicalPins.ValidateHandle(stream.SafeFileHandle, false);
        Extract(stream, payload, extracted, token);
        var verified = GamePayload.Verify(extracted, target.Project, target.Profile, payload.Identity, token);
        _ = ExportTransaction.Candidate(review, root);
        stream.Position = 0;
        var result = new GameArchive(verified.Identity, archive, Convert.ToHexString(SHA256.HashData(stream)),
            stream.Length, names.Length, extracted);
        using var receipt = File.Open(Path.Combine(output, "zip.json"), FileMode.CreateNew, FileAccess.Write, FileShare.None);
        JsonSerializer.Serialize(receipt, result);
        receipt.Flush(true);
        return result;
    }

    internal static void Extract(Stream source, GamePayload payload, string root, CancellationToken token)
    {
        // Derive all write paths from the verified payload, never from a ZIP member.
        using var archive = new ZipArchive(source, ZipArchiveMode.Read, true);
        if (archive.Entries.Count != payload.Files.Length + 1)
            throw new InvalidDataException("export_zip_count");
        var sizes = payload.Files.ToDictionary(f => f.Path, f => f.Size, StringComparer.Ordinal);
        sizes.Add(GamePayload.IndexName, -1);
        using var pins = new WorkflowPhysicalPins(maximumDirectories: 4096);
        pins.Directory(root);
        var created = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var buffer = new byte[65536];
        foreach (var item in archive.Entries)
        {
            token.ThrowIfCancellationRequested();
            if (!sizes.Remove(item.FullName, out var expected) ||
                (expected == -1 ? item.Length is < 1 or > GamePayload.MaxIndexBytes : item.Length != expected))
                throw new InvalidDataException("export_zip_entry");
            string[] parts = item.FullName.Split('/');
            string parent = root;
            foreach (string part in parts[..^1])
            {
                string path = Path.Combine(parent, part);
                if (created.Add(path)) pins.CreateStageChild(parent, part);
                parent = path;
            }
            using var output = File.Open(Path.Combine(parent, parts[^1]), FileMode.CreateNew, FileAccess.Write, FileShare.None);
            using var stream = item.Open();
            long remaining = item.Length;
            while (remaining > 0)
            {
                token.ThrowIfCancellationRequested();
                int count = stream.Read(buffer, 0, (int)Math.Min(remaining, buffer.Length));
                if (count == 0) throw new InvalidDataException("export_zip_short");
                output.Write(buffer, 0, count);
                remaining -= count;
            }
            if (stream.ReadByte() != -1) throw new InvalidDataException("export_zip_long");
            output.Flush(true);
        }
    }
}
