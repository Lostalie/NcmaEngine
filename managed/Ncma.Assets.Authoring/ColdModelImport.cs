using System.Security.Cryptography;

namespace Ncma.Assets.Authoring;

// Runs on a dedicated cook owner, never a render or simulation thread.
public static class ColdModelImport
{
    public static byte[] Rebuild(AssetProjectPaths paths, Guid project, AssetRecord record,
        ImportWorkerLaunch tools, CancellationToken cancellation)
    {
        cancellation.ThrowIfCancellationRequested();
        if (record.Importer != "ncma.ufbx" || record.ImporterVersion != 1 || record.Generation is null ||
            record.Kind is not (AssetKind.Character or AssetKind.StaticMesh) ||
            !record.Settings.GenerateTangents || record.Dependencies.Length != 0)
            throw new InvalidDataException("cook_model_recipe");
        var clock = new AssetRevisionClock();
        using var coordinator = new ImportCoordinator(paths, project, 1, clock, tools,
            input => input == record.SourcePath, () => !cancellation.IsCancellationRequested);
        Guid job = coordinator.Enqueue(record.SourcePath, record.Settings.SampleRate, clock.Revision,
            1, record.SourceHash, record.Kind == AssetKind.StaticMesh);
        Task completion = coordinator.Completion;
        try
        {
            completion.WaitAsync(cancellation).GetAwaiter().GetResult();
            var status = coordinator.Inspect(job);
            if (status.State != ImportJobState.Ready)
                throw new InvalidDataException("cook_model_worker:" + status.Code);
            return coordinator.PrepareAsync(job, (model, info, token) =>
            {
                using var linked = CancellationTokenSource.CreateLinkedTokenSource(token, cancellation);
                if (info.SourceHash != record.SourceHash || info.SampleRate != record.Settings.SampleRate ||
                    info.ProjectId != project || info.SourcePath != record.SourcePath)
                    throw new InvalidDataException("cook_import_receipt");
                // Match the existing identity evidence. The import planner's normal
                // generation increment is for Edit only; a cook must reproduce the original.
                var basis = record with { Generation = null };
                var rebuilt = ModelImportPlanner.Build(model, basis, project, info.StaticOnly, basis, linked.Token);
                if (!record.Subassets.OrderBy(s => s.AssetId).SequenceEqual(rebuilt.Record.Subassets.OrderBy(s => s.AssetId)) ||
                    Convert.ToHexString(SHA256.HashData(rebuilt.DerivedBytes)) != record.Generation.ContentHash)
                    throw new InvalidDataException("cook_requires_reimport");
                ModelAssetManifestCodec.ValidateBundle(rebuilt.DerivedBytes, record);
                return rebuilt.DerivedBytes;
            }).GetAwaiter().GetResult();
        }
        finally
        {
            if (!completion.IsCompleted) coordinator.Cancel(job);
            completion.GetAwaiter().GetResult();
        }
    }
}
