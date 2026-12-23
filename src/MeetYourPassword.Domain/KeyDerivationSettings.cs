namespace MeetYourPassword.Domain;

/// <summary>
/// Argon2id cost used to turn a user key into an encryption key. Stored with each entry, so the cost
/// can be raised for new entries without breaking old ones.
/// </summary>
public sealed record KeyDerivationSettings
{
    // The upper bounds stop a damaged or tampered vault from exhausting the machine.
    public const int MaxMemoryKiB = 1024 * 1024;
    public const int MaxIterations = 100;
    public const int MaxParallelism = 64;

    public int MemoryKiB { get; }

    public int Iterations { get; }

    public int Parallelism { get; }

    public KeyDerivationSettings(int memoryKiB, int iterations, int parallelism)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(parallelism, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(parallelism, MaxParallelism);
        ArgumentOutOfRangeException.ThrowIfLessThan(memoryKiB, 8 * parallelism);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(memoryKiB, MaxMemoryKiB);
        ArgumentOutOfRangeException.ThrowIfLessThan(iterations, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(iterations, MaxIterations);

        MemoryKiB = memoryKiB;
        Iterations = iterations;
        Parallelism = parallelism;
    }
}
