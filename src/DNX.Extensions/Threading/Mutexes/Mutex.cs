using System;
using System.Collections.Concurrent;
using System.Threading;

// ReSharper disable ConditionIsAlwaysTrueOrFalse

namespace DNX.Extensions.Threading.Mutexes;

/// <inheritdoc />
/// <summary>
/// Class Mutex.
/// </summary>
/// <seealso cref="T:System.IDisposable" />
public class Mutex : IDisposable
{
    private static readonly ConcurrentDictionary<string, object> LockObjects;


    /// <summary>
    /// Gets or sets the lock object.
    /// </summary>
    /// <value>The lock object.</value>
    public object LockObject { get; private set; }

    /// <summary>
    /// Gets the state.
    /// </summary>
    /// <value>The state.</value>
    public MutexState State { get; private set; }

    /// <summary>
    /// Gets the name.
    /// </summary>
    /// <value>The name.</value>
    public string Name { get; private set; }

    /// <summary>
    /// Gets the timestamp.
    /// </summary>
    /// <value>The timestamp.</value>
    public DateTime Timestamp { get; private set; }

    /// <summary>
    /// Gets the thread identifier.
    /// </summary>
    /// <value>The thread identifier.</value>
    public int ThreadId { get; private set; }

    static Mutex()
    {
        // The CLR already guarantees a static constructor runs exactly once before first use,
        // so no locking or null-check is needed here.
        LockObjects = new ConcurrentDictionary<string, object>();
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Mutex" /> class.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <param name="lockObject">The lock object.</param>
    /// <param name="lockAlreadyHeld">
    /// <c>true</c> when the caller has already taken <paramref name="lockObject"/> - used by
    /// <see cref="TryCreate"/>, which has to test the lock before deciding to construct at all.
    /// </param>
    internal Mutex(string name, object lockObject, bool lockAlreadyHeld = false)
    {
        State = MutexState.Waiting;
        LockObject = lockObject;
        Name = name;
        Timestamp = DateTime.UtcNow;
        ThreadId = Thread.CurrentThread.ManagedThreadId;

        if (lockAlreadyHeld)
        {
            State = MutexState.Acquired;
        }
        else
        {
            AcquireLock();
        }

        try
        {
            MutexManager.Register(this);
        }
        catch
        {
            // Registration is the last step, and it rejects a reentrant acquisition. If it fails
            // the lock must not be left held - whichever of this constructor or the caller took it.
            ReleaseLock();
            throw;
        }
    }

    /// <summary>
    /// Acquires the named lock without waiting for it, returning <c>null</c> rather than blocking
    /// if another thread holds it.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>The acquired <see cref="Mutex"/>, or <c>null</c> if it could not be taken now.</returns>
    /// <remarks>
    /// For another thread's lock the <see cref="Monitor"/> is what decides, rather than a lookup in
    /// <see cref="MutexManager.Mutexes"/>: a mutex takes its lock before it registers, so a name can
    /// be held without yet appearing in the registry, and a registry test would both miss that and
    /// have to be held across the wait it is trying to avoid.
    /// <para>
    /// The calling thread's own lock is the one case the registry answers better, because
    /// <see cref="Monitor"/> is reentrant and would hand the lock straight back. That test cannot go
    /// stale - only the holding thread can release it - so it is safe to make before trying.
    /// </para>
    /// </remarks>
    internal static Mutex? TryCreate(string name)
    {
        if (MutexManager.IsHeldByCurrentThread(name))
        {
            return null;
        }

        var lockObject = GetLockObject(name);

        return Monitor.TryEnter(lockObject)
            ? new Mutex(name, lockObject, lockAlreadyHeld: true)
            : null;
    }

    /// <inheritdoc />
    /// <summary>
    /// Initializes a new instance of the <see cref="T:DNX.Extensions.Threading.Mutexes.Mutex" /> class.
    /// </summary>
    /// <param name="name">The name.</param>
    public Mutex(string name)
        : this(name, GetLockObject(name))
    {
    }

    private static object GetLockObject(string name)
    {
        return LockObjects.GetOrAdd(name, new object());
    }

    /// <inheritdoc />
    /// <summary>
    /// Performs application-defined tasks associated with freeing, releasing, or resetting unmanaged resources.
    /// </summary>
    public void Dispose()
    {
        if (State == MutexState.Released)
        {
            return;
        }

        MutexManager.Release(this);
        ReleaseLock();
    }

    internal void AcquireLock()
    {
        Monitor.Enter(LockObject);
        State = MutexState.Acquired;
    }

    internal void ReleaseLock()
    {
        Monitor.Exit(LockObject);
        State = MutexState.Released;
    }
}
