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
/// Every test here runs on one thread, deliberately. <c>Acquire</c> holds the manager's lock while
/// it waits for the named lock, so a second thread waiting on a held name deadlocks against the
/// owner's <c>Dispose</c> - see the recorded defect in <c>recommendations.md</c>. A test of that
/// would hang the run rather than fail it, so cross-thread contention is left uncovered until the
/// behaviour is decided.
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
        public void RECORDED_DEFECT_throws_a_dictionary_error_when_the_same_thread_reacquires()
        {
            // RECORDED DEFECT - see recommendations.md. Monitor is reentrant, so the same thread
            // takes the named lock again without waiting, and the failure surfaces from
            // Dictionary.Add inside Register instead: "An item with the same key has already been
            // added". The method is documented as waiting for the name to become available; on one
            // thread it neither waits nor returns. Pinned as-is so the behaviour is not changed by
            // accident, rather than because it is correct.
            var name = UniqueName();

            using var mutex = MutexManager.Acquire(name);

            var ex = Should.Throw<ArgumentException>(() => MutexManager.Acquire(name));

            ex.Message.ShouldContain("same key has already been added");

            // And the first mutex is left intact, so the caller is not left in a broken state.
            mutex.State.ShouldBe(MutexState.Acquired);
            MutexManager.Mutexes[name].ShouldBeSameAs(mutex);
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
}
