namespace Ncma.Physics;

/// <summary>
/// One successful numerical batch, observed on the owning thread. Times are Stopwatch ticks
/// except for the solver's nested native counter. A combined character call includes its
/// transfers. It does not supply a separately timed input upload.
/// </summary>
public readonly record struct PhysicsBatchTiming(PhysicsDimension Dimension, ulong Sequence, int Bodies,
    int Characters, int VelocityInputs, int Contacts, ulong Batches, ulong CopiedBytes,
    long Preparation, long? Upload, long Invoke, long? ReadStates, long Publish, double NativeMilliseconds);
