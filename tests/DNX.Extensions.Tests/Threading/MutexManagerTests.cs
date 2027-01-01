using System.Collections.Concurrent;
using DNX.Extensions.Threading.Mutexes;
using Shouldly;
using Xunit;

namespace DNX.Extensions.Tests.Threading;

/// <summary>
/// Covers <see cref="MutexManager"/>'s own surface - the registry, and the three acquisition
/// entry points - rather than the <c>Mutex</c> lifecycle covered by
/// <see cref="MutexTests"/>.
/// </summary>
/// <remarks>
/// The cross-thread tests carry explicit timeouts throughout. <c>Acquire</c> used to hold the
/// manager's lock while waiting for the named lock, which deadlocked against the owner's
/// <c>Dispose</c>; a regression of that would hang the run rather than fail it, so every wait has a
/// bound and asserts on it.
/// </remarks>
public class MutexManagerTests
{
    private static string UniqueName() => $"{nameof(MutexManagerTests)}-{Guid.NewGuid()}";

    public class Mutexes
    {
        [Fact]
        public void Is_never_null_and_is_ready_before_first_use()
        {
            // The static constructor populates it, so there is no null state for a caller to meet.
            MutexManager.Mutexes.ShouldNotBeNull();
        }

        [Fact]
        public void Holds_an_acquired_mutex_under_its_own_name()
        {
            var name = UniqueName();

            using (var mutex = MutexManager.Acquire(name))
            {
                MutexManager.Mutexes.ShouldContainKey(name);
                MutexManager.Mutexes[name].ShouldBeSameAs(mutex);
            }

            MutexManager.Mutexes.ShouldNotContainKey(name);
        }

        [Fact]
        public void Tracks_several_names_independently()
        {
            var first = UniqueName();
            var second = UniqueName();

            using (MutexManager.Acquire(first))
            {
                MutexManager.CanAcquire(first).ShouldBeFalse();
                MutexManager.CanAcquire(second).ShouldBeTrue();

                using (MutexManager.Acquire(second))
                {
                    MutexManager.Mutexes.ShouldContainKey(first);
                    MutexManager.Mutexes.ShouldContainKey(second);
                }

                MutexManager.Mutexes.ShouldNotContainKey(second);
                MutexManager.Mutexes.ShouldContainKey(first);
            }
        }
    }

    public class Acquire
    {
        [Fact]
        public void Returns_an_acquired_mutex_for_the_requested_name()
        {
            var name = UniqueName();
            var before = DateTime.UtcNow;

            using var mutex = MutexManager.Acquire(name);

            mutex.ShouldNotBeNull();
            mutex.Name.ShouldBe(name);
            mutex.State.ShouldBe(MutexState.Acquired);
            mutex.LockObject.ShouldNotBeNull();
            mutex.ThreadId.ShouldBe(Environment.CurrentManagedThreadId);
            mutex.Timestamp.ShouldBeInRange(before, DateTime.UtcNow);
        }

        [Fact]
        public void Returns_a_new_instance_each_time_a_name_is_reacquired()
        {
            var name = UniqueName();

            var first = MutexManager.Acquire(name);
            first.Dispose();

            using var second = MutexManager.Acquire(name);

            second.ShouldNotBeSameAs(first);
            second.State.ShouldBe(MutexState.Acquired);
            first.State.ShouldBe(MutexState.Released);
        }

        [Fact]
        public void Reuses_the_same_lock_object_for_a_name_across_acquisitions()
        {
            // The lock objects are cached per name for the life of the process, which is what makes
            // two acquisitions of one name contend rather than pass each other by.
            var name = UniqueName();

            var first = MutexManager.Acquire(name);
            var lockObject = first.LockObject;
            first.Dispose();

            using var second = MutexManager.Acquire(name);

            second.LockObject.ShouldBeSameAs(lockObject);
        }

        [Fact]
        public void Gives_different_names_different_lock_objects()
        {
            using var first = MutexManager.Acquire(UniqueName());
            using var second = MutexManager.Acquire(UniqueName());

            second.LockObject.ShouldNotBeSameAs(first.LockObject);
        }

        [Fact]
        public void Rejects_a_reentrant_acquisition_by_the_thread_that_already_holds_it()
        {
            // Monitor is reentrant, so the named lock would be handed straight back and the failure
            // used to surface from Dictionary.Add inside Register as "An item with the same key has
            // already been added" - an implementation detail naming neither the name nor the method
            // called. Waiting is not an option either: the thread can never be given a lock it
            // already holds, so it would wait forever.
            var name = UniqueName();

            using var mutex = MutexManager.Acquire(name);

            var ex = Should.Throw<InvalidOperationException>(() => MutexManager.Acquire(name));

            ex.Message.ShouldContain(name);
            ex.Message.ShouldContain("already held by this thread");
            ex.Message.ShouldNotContain("same key has already been added");

            // The mutex already held is left intact, and still holds its lock.
            mutex.State.ShouldBe(MutexState.Acquired);
            MutexManager.Mutexes[name].ShouldBeSameAs(mutex);
        }

        [Fact]
        public void A_rejected_reentrant_acquisition_does_not_leave_the_lock_taken_twice()
        {
            // Register is reached with the lock already held, so the rejection has to give it back
            // or the count would never return to zero and the name would stay locked for good.
            var name = UniqueName();

            var mutex = MutexManager.Acquire(name);
            Should.Throw<InvalidOperationException>(() => MutexManager.Acquire(name));

            mutex.Dispose();

            // One Dispose is enough to free it, which it would not be if the failed acquisition had
            // left a second Monitor.Enter outstanding.
            MutexManager.CanAcquire(name).ShouldBeTrue();
            using var reacquired = MutexManager.AcquireNoWait(name);
            reacquired.ShouldNotBeNull();
        }
    }

    public class AcquireNoWait
    {
        [Fact]
        public void Returns_an_acquired_mutex_when_the_name_is_free()
        {
            var name = UniqueName();

            using var mutex = MutexManager.AcquireNoWait(name);

            mutex.ShouldNotBeNull();
            mutex.Name.ShouldBe(name);
            mutex.State.ShouldBe(MutexState.Acquired);
            MutexManager.Mutexes.ShouldContainKey(name);
        }

        [Fact]
        public void Returns_null_rather_than_waiting_when_the_name_is_held()
        {
            // Including when this very thread holds it: Monitor would hand the lock back, but the
            // name still cannot be taken, and null says so without the caller having to catch.
            var name = UniqueName();

            using var held = MutexManager.Acquire(name);

            MutexManager.AcquireNoWait(name).ShouldBeNull();

            // The registry is untouched by the refusal - no half-registered entry is left behind.
            MutexManager.Mutexes[name].ShouldBeSameAs(held);
        }

        [Fact]
        public void Succeeds_again_once_the_name_is_released()
        {
            var name = UniqueName();

            var held = MutexManager.Acquire(name);
            MutexManager.AcquireNoWait(name).ShouldBeNull();

            held.Dispose();

            using var second = MutexManager.AcquireNoWait(name);

            second.ShouldNotBeNull();
            second.State.ShouldBe(MutexState.Acquired);
        }
    }

    public class CanAcquire
    {
        [Fact]
        public void Is_true_for_a_name_never_seen_before()
        {
            MutexManager.CanAcquire(UniqueName()).ShouldBeTrue();
        }

        [Fact]
        public void Is_false_while_the_name_is_held_and_true_once_released()
        {
            var name = UniqueName();

            MutexManager.CanAcquire(name).ShouldBeTrue();

            var mutex = MutexManager.Acquire(name);
            MutexManager.CanAcquire(name).ShouldBeFalse();

            mutex.Dispose();
            MutexManager.CanAcquire(name).ShouldBeTrue();
        }

        [Fact]
        public void Does_not_acquire_or_register_anything_itself()
        {
            // It answers the question without taking the name, so asking twice gives the same
            // answer - it is not a TryAcquire in disguise.
            var name = UniqueName();

            MutexManager.CanAcquire(name).ShouldBeTrue();
            MutexManager.CanAcquire(name).ShouldBeTrue();

            MutexManager.Mutexes.ShouldNotContainKey(name);
        }
    }

    // xUnit1031: these tests block on purpose. Each wait is bounded and asserted on, which is how a
    // deadlock regression is made to fail the run instead of hanging it - the opposite of the
    // analyzer's assumption. The work itself has to stay synchronous inside each Task.Run, because
    // Monitor has thread affinity and a continuation could resume on another thread.
#pragma warning disable xUnit1031
    public class CrossThreadContention
    {
        private const int Timeout = 10000;
        private const int ShortWait = 250;

        [Fact]
        public async Task Dispose_does_not_block_while_another_thread_is_waiting_for_the_name()
        {
            // This is the deadlock, as a test. The waiting thread used to hold MutexManagerLocker
            // while blocked on the named lock, and Dispose needs that same lock to deregister - so
            // neither side could move and both wedged for the life of the process.
            var cancellationToken = TestContext.Current.CancellationToken;
            var name = UniqueName();
            var ownerHolds = new SemaphoreSlim(0);
            var mayRelease = new SemaphoreSlim(0);
            var waiterReached = new SemaphoreSlim(0);

            // Taken and released on the one thread throughout: Monitor has thread affinity, so a
            // Mutex cannot be disposed from any thread but the one that acquired it.
            var owner = Task.Run(() =>
            {
                var mutex = MutexManager.Acquire(name);
                ownerHolds.Release();
                mayRelease.Wait(Timeout, cancellationToken);
                mutex.Dispose();
            }, cancellationToken);

            (await ownerHolds.WaitAsync(Timeout, cancellationToken)).ShouldBeTrue();

            var waiter = Task.Run(() =>
            {
                waiterReached.Release();
                using var second = MutexManager.Acquire(name);
            }, cancellationToken);

            (await waiterReached.WaitAsync(Timeout, cancellationToken)).ShouldBeTrue();
            await Task.Delay(ShortWait, cancellationToken);
            waiter.IsCompleted.ShouldBeFalse("the name was handed over while it was still held");

            mayRelease.Release();

            // Before the fix the owner's Dispose never returned, so this is where it hung.
            await owner.WaitAsync(TimeSpan.FromMilliseconds(Timeout), cancellationToken);
            await waiter.WaitAsync(TimeSpan.FromMilliseconds(Timeout), cancellationToken);

            MutexManager.CanAcquire(name).ShouldBeTrue();
            MutexManager.Mutexes.ShouldNotContainKey(name);
        }

        [Fact]
        public async Task AcquireNoWait_returns_null_while_another_thread_holds_the_name()
        {
            var cancellationToken = TestContext.Current.CancellationToken;
            var name = UniqueName();
            var held = new SemaphoreSlim(0);
            var mayRelease = new SemaphoreSlim(0);

            var owner = Task.Run(() =>
            {
                using var mutex = MutexManager.Acquire(name);
                held.Release();
                mayRelease.Wait(Timeout, cancellationToken);
            }, cancellationToken);

            (await held.WaitAsync(Timeout, cancellationToken)).ShouldBeTrue();

            MutexManager.AcquireNoWait(name).ShouldBeNull();
            MutexManager.CanAcquire(name).ShouldBeFalse();

            mayRelease.Release();
            await owner.WaitAsync(TimeSpan.FromMilliseconds(Timeout), cancellationToken);

            using var acquired = MutexManager.AcquireNoWait(name);
            acquired.ShouldNotBeNull();
        }

        [Fact]
        public async Task A_name_held_by_another_thread_is_waited_for_rather_than_rejected()
        {
            // The reentrancy rejection keys on the owning thread, so it must not fire for a name
            // another thread holds - that case has to wait, not throw.
            var cancellationToken = TestContext.Current.CancellationToken;
            var name = UniqueName();
            var held = new SemaphoreSlim(0);
            var mayRelease = new SemaphoreSlim(0);

            var owner = Task.Run(() =>
            {
                using var mutex = MutexManager.Acquire(name);
                held.Release();
                mayRelease.Wait(Timeout, cancellationToken);
            }, cancellationToken);

            (await held.WaitAsync(Timeout, cancellationToken)).ShouldBeTrue();

            var waiter = Task.Run(() =>
            {
                using var second = MutexManager.Acquire(name);
            }, cancellationToken);

            await Task.Delay(ShortWait, cancellationToken);
            waiter.IsFaulted.ShouldBeFalse("waiting for another thread's name must not throw");
            waiter.IsCompleted.ShouldBeFalse();

            mayRelease.Release();
            await owner.WaitAsync(TimeSpan.FromMilliseconds(Timeout), cancellationToken);
            await waiter.WaitAsync(TimeSpan.FromMilliseconds(Timeout), cancellationToken);
        }

        [Fact]
        public async Task The_name_is_held_by_one_thread_at_a_time()
        {
            // The point of the whole type: that contending threads are serialised rather than
            // overlapping. Counts concurrent occupancy rather than trusting the lock.
            const int threadCount = 8;
            const int iterations = 5;

            var cancellationToken = TestContext.Current.CancellationToken;
            var name = UniqueName();
            var concurrent = 0;
            var overlaps = new ConcurrentBag<int>();

            var workers = Enumerable.Range(0, threadCount)
                .Select(_ => Task.Run(() =>
                {
                    for (var iteration = 0; iteration < iterations; ++iteration)
                    {
                        using var mutex = MutexManager.Acquire(name);

                        var inside = Interlocked.Increment(ref concurrent);

                        if (inside > 1)
                        {
                            overlaps.Add(inside);
                        }

                        Thread.Sleep(1);
                        Interlocked.Decrement(ref concurrent);
                    }
                }, cancellationToken))
                .ToArray();

            await Task.WhenAll(workers).WaitAsync(TimeSpan.FromMilliseconds(Timeout), cancellationToken);

            overlaps.ShouldBeEmpty();
            MutexManager.CanAcquire(name).ShouldBeTrue();
            MutexManager.Mutexes.ShouldNotContainKey(name);
        }
    }
#pragma warning restore xUnit1031
}
