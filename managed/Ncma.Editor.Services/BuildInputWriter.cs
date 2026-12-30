namespace Ncma.Editor.Services;

// Independent, already reviewed files only. The caller owns directory pins,
// verification and publication. No manifest may be placed in the same batch as
// its inputs. A failed generation is never reused.
internal static class BuildInputWriter
{
    internal static void Write(IEnumerable<KeyValuePair<string, byte[]>> inputs,
        Func<string, byte[], string> destination, Action<string, byte[]>? verify,
        CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        foreach (var batch in inputs.Chunk(192))
        {
            var files = new List<FileStream>(batch.Length);
            int closed = 0;
            try
            {
                foreach (var (key, data) in batch)
                {
                    token.ThrowIfCancellationRequested();
                    var stream = new FileStream(destination(key, data), FileMode.CreateNew, FileAccess.Write, FileShare.None);
                    files.Add(stream);
                    WorkflowPhysicalPins.ValidateHandle(stream.SafeFileHandle, false);
                    stream.Write(data);
                    stream.Flush(false);
                }
                FlushInputs(files);
                for (int index = 0; index < batch.Length; ++index)
                {
                    // Keep each following file exclusive until its own handoff.
                    files[index].Dispose();
                    ++closed;
                    token.ThrowIfCancellationRequested();
                    verify?.Invoke(batch[index].Key, batch[index].Value);
                }
            }
            finally
            {
                for (int i = closed; i < files.Count; ++i) files[i].Dispose();
            }
        }
        token.ThrowIfCancellationRequested();
    }

    // After all independent files have been written, issue durable flushes in
    // bounded batches. Only the owner touches inputs, paths and directory pins.
    // Synchronous disk barriers must not tie up the editor's shared thread pool.
    private static void FlushInputs(List<FileStream> files)
    {
        if (files.Count == 1)
        {
            files[0].Flush(true);
            return;
        }
        int next = -1;
        void Flush()
        {
            int index;
            while ((index = Interlocked.Increment(ref next)) < files.Count)
                files[index].Flush(true);
        }

        int count = Math.Min(files.Count, 16);
        var workers = new Task[count];
        Array.Fill(workers, Task.CompletedTask);
        try
        {
            for (int i = 0; i < count; ++i)
                workers[i] = Task.Factory.StartNew(Flush, CancellationToken.None,
                    TaskCreationOptions.LongRunning, TaskScheduler.Default);
        }
        finally
        {
            // Even a failed worker start must not leave outstanding disk I/O
            // while the owner releases handles. Never publish after a failure.
            try { Task.WaitAll(workers); }
            catch (AggregateException e)
            {
                var errors = e.Flatten().InnerExceptions;
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(
                    errors.FirstOrDefault(x => x is OutOfMemoryException) ?? errors[0]).Throw();
                throw;
            }
        }
    }
}
