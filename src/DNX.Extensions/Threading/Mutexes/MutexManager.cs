using System;
using System.Collections.Generic;
using System.Threading;

namespace DNX.Extensions.Threading.Mutexes;

/// <summary>
/// Class MutexManager.
/// </summary>
public static class MutexManager
{
    /// <summary>
    /// The locker
    /// </summary>
    private static readonly object MutexManagerLocker = new object();

    /// <summary>
    /// Gets the mutexes.
    /// </summary>
    /// <value>The mutexes.</value>
    public static IDictionary<string, Mutex> Mutexes { get; private set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="MutexManager"/> class.
    /// </summary>
    static MutexManager()
    {
        // The CLR already guarantees a static constructor runs exactly once before first use,
        // so no locking or null-check is needed here.
        Mutexes = new Dictionary<string, Mutex>();
    }

    /// <summary>
    /// Acquires a named Mutex, waiting for it to become available.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>The acquired <see cref="Mutex"/>.</returns>
    /// <exception cref="InvalidOperationException">
    /// The calling thread already holds <paramref name="name"/> - see <see cref="Register"/>.
    /// </exception>
    /// <remarks>
    /// <see cref="MutexManagerLocker"/> is deliberately *not* held here. <see cref="Monitor.Enter(object)"/>
    /// blocks, and holding the registry lock across that wait deadlocks against the owner's
    /// <see cref="Mutex.Dispose"/>, which needs the same lock to deregister. Every path now takes
    /// the named lock first and the registry lock second, and only ever briefly.
    /// </remarks>
    public static Mutex Acquire(string name)
    {
        return new Mutex(name);
    }

    /// <summary>
    /// Acquires a named Mutex, or returns null immediately if another thread holds it.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>The acquired <see cref="Mutex"/>, or <c>null</c> if it could not be taken now.</returns>
    /// <remarks>
    /// <c>null</c> covers the calling thread already holding <paramref name="name"/> as well as
    /// another thread holding it: either way the name cannot be taken now. Contrast
    /// <see cref="Acquire"/>, which throws for the reentrant case rather than blocking forever on a
    /// lock it can never be given.
    /// </remarks>
    public static Mutex? AcquireNoWait(string name)
    {
        return Mutex.TryCreate(name);
    }

    /// <summary>
    /// Determines whether the named Mutex is currently unheld.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns><c>true</c> if <paramref name="name"/> is not currently registered; otherwise, <c>false</c>.</returns>
    /// <remarks>
    /// **Advisory only.** The answer can be stale before the caller reads it - another thread may
    /// acquire or release <paramref name="name"/> in between, and a mutex takes its lock before it
    /// registers, so a name can be held without yet appearing here. Use
    /// <see cref="AcquireNoWait"/> to test and take the name in one step.
    /// </remarks>
    public static bool CanAcquire(string name)
    {
        lock (MutexManagerLocker)
        {
            return !Mutexes.ContainsKey(name);
        }
    }

    /// <summary>
    /// Records an acquired mutex against its name.
    /// </summary>
    /// <param name="mutex">The mutex.</param>
    /// <exception cref="InvalidOperationException">
    /// The name is already registered. Because a mutex only registers once it holds the named lock,
    /// and <see cref="Monitor"/> is reentrant, the only way to reach this is the owning thread
    /// acquiring the same name again.
    /// </exception>
    /// <remarks>
    /// This is the single choke point for every acquisition path, including the public
    /// <see cref="Mutex(string)"/> constructor, so the check cannot be bypassed. The caller
    /// releases the named lock if this throws.
    /// </remarks>
    internal static void Register(Mutex mutex)
    {
        lock (MutexManagerLocker)
        {
            if (Mutexes.TryGetValue(mutex.Name, out var existing))
            {
                throw new InvalidOperationException(
                    $"The mutex '{mutex.Name}' is already held by this thread ({existing.ThreadId}), acquired at {existing.Timestamp:O}. Acquiring it again is not supported - dispose the one you have, or use a different name.");
            }

            Mutexes.Add(mutex.Name, mutex);
        }
    }

    /// <summary>
    /// Determines whether the calling thread is the one currently holding the named mutex.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns><c>true</c> if this thread holds <paramref name="name"/>; otherwise, <c>false</c>.</returns>
    /// <remarks>
    /// Unlike <see cref="CanAcquire"/> this answer cannot go stale, which is why
    /// <see cref="Mutex.TryCreate"/> can rely on it: only the holding thread can release a mutex, so
    /// if that thread is this one, no other thread can change the answer underneath it.
    /// </remarks>
    internal static bool IsHeldByCurrentThread(string name)
    {
        lock (MutexManagerLocker)
        {
            return Mutexes.TryGetValue(name, out var existing)
                && existing.ThreadId == Environment.CurrentManagedThreadId;
        }
    }

    internal static void Release(Mutex mutex)
    {
        lock (MutexManagerLocker)
        {
            Mutexes.Remove(mutex.Name);
        }
    }
}
