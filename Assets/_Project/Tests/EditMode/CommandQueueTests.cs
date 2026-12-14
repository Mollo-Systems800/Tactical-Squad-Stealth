using System;
using BlackoutProtocol.Squad.Commands;
using NUnit.Framework;

namespace BlackoutProtocol.Tests
{
    public sealed class CommandQueueTests
    {
        private sealed class TestCommand:ICommand
        {
            public CommandStatus Status { get; private set; }=CommandStatus.Ready;
            public int Begins,Ticks,Cancels,Disposals;
            public bool FinishOnTick;
            public Action OnBegin;
            public void Begin() { Begins++; Status=CommandStatus.Running; OnBegin?.Invoke(); }
            public void Tick(float dt) { Ticks++; if (FinishOnTick) Status=CommandStatus.Succeeded; }
            public void Cancel(CommandCancelReason reason) { Cancels++; Status=CommandStatus.Cancelled; }
            public void Dispose() { Disposals++; }
            public void Reuse() { Status=CommandStatus.Ready; }
        }

        [Test]
        public void CommandsExecuteFifoAndAreDisposedOnce()
        {
            using var queue=new CommandQueue(3);
            var first=new TestCommand { FinishOnTick=true }; var second=new TestCommand { FinishOnTick=true };
            Assert.That(queue.TryEnqueue(first),Is.True); Assert.That(queue.TryEnqueue(second),Is.True);
            queue.Tick(0.1f);
            Assert.That(first.Begins,Is.EqualTo(1)); Assert.That(first.Disposals,Is.EqualTo(1));
            Assert.That(second.Begins,Is.Zero); Assert.That(queue.Count,Is.EqualTo(1));
            queue.Tick(0.1f); queue.Tick(0.1f);
            Assert.That(second.Begins,Is.EqualTo(1)); Assert.That(second.Disposals,Is.EqualTo(1)); Assert.That(queue.Count,Is.Zero);
        }

        [Test]
        public void CapacityAndDuplicatesDoNotLoseExistingCommands()
        {
            using var queue=new CommandQueue(2);
            var first=new TestCommand(); var second=new TestCommand(); var rejected=new TestCommand();
            Assert.That(queue.TryEnqueue(first),Is.True); Assert.That(queue.TryEnqueue(first),Is.False);
            Assert.That(queue.TryEnqueue(second),Is.True); Assert.That(queue.TryEnqueue(rejected),Is.False);
            queue.Tick(0.1f);
            Assert.That(queue.TryEnqueue(rejected),Is.False); Assert.That(rejected.Disposals,Is.Zero);
            Assert.That(queue.Count,Is.EqualTo(2));
        }

        [Test]
        public void ReplacementCancelsActiveAndPendingAndStartsNewCommand()
        {
            using var queue=new CommandQueue(3);
            var active=new TestCommand(); var pending=new TestCommand(); var replacement=new TestCommand();
            queue.TryEnqueue(active); queue.TryEnqueue(pending); queue.Tick(0.1f);
            Assert.That(queue.TryReplace(replacement),Is.True);
            Assert.That(active.Cancels,Is.EqualTo(1)); Assert.That(pending.Cancels,Is.EqualTo(1));
            Assert.That(active.Disposals,Is.EqualTo(1)); Assert.That(pending.Disposals,Is.EqualTo(1));
            queue.Tick(0.1f); Assert.That(replacement.Begins,Is.EqualTo(1));
        }

        [Test]
        public void ReentrantCancellationIsDeferredAndDisposesEveryCommand()
        {
            using var queue=new CommandQueue(2);
            var command=new TestCommand { OnBegin=()=>queue.CancelAll(CommandCancelReason.User) };
            var pending=new TestCommand(); queue.TryEnqueue(command); queue.TryEnqueue(pending);
            queue.Tick(0.1f);
            Assert.That(command.Ticks,Is.Zero); Assert.That(command.Cancels,Is.EqualTo(1));
            Assert.That(command.Disposals,Is.EqualTo(1)); Assert.That(pending.Disposals,Is.EqualTo(1));
            Assert.That(queue.Count,Is.Zero);
        }

        [Test]
        public void PausedOrInvalidDeltaDoesNotStartCommand()
        {
            using var queue=new CommandQueue(1); var command=new TestCommand(); queue.TryEnqueue(command);
            queue.Tick(0f); queue.Tick(-1f); queue.Tick(float.NaN); queue.Tick(float.PositiveInfinity);
            Assert.That(command.Begins,Is.Zero); Assert.That(queue.Count,Is.EqualTo(1));
            queue.Tick(0.1f); Assert.That(command.Begins,Is.EqualTo(1));
        }

        [Test]
        public void QueueOperationsAllocateZeroManagedBytesAfterWarmup()
        {
            using var queue=new CommandQueue(2); var command=new TestCommand { FinishOnTick=true };
            for (int i=0;i<100;i++) { command.Reuse(); queue.TryEnqueue(command); queue.Tick(0.1f); }
            long before=GC.GetAllocatedBytesForCurrentThread();
            for (int i=0;i<10000;i++) { command.Reuse(); queue.TryEnqueue(command); queue.Tick(0.1f); }
            long allocated=GC.GetAllocatedBytesForCurrentThread()-before;
            Assert.That(allocated,Is.Zero);
        }

        [Test]
        public void PlanOrderIsFifoAcrossRingWrapWithAnActiveCommand()
        {
            using var queue = new CommandQueue(3);
            var first = new TestCommand { FinishOnTick = true };
            var second = new TestCommand();
            var third = new TestCommand();
            var fourth = new TestCommand();
            Assert.That(queue.TryEnqueue(first), Is.True);
            Assert.That(queue.TryEnqueue(second), Is.True);
            Assert.That(queue.TryEnqueue(third), Is.True);
            queue.Tick(0.1f);
            queue.Tick(0.1f);
            Assert.That(queue.TryEnqueue(fourth), Is.True);
            Assert.That(queue.At(0), Is.SameAs(second));
            Assert.That(queue.At(1), Is.SameAs(third));
            Assert.That(queue.At(2), Is.SameAs(fourth));
            Assert.That(queue.At(3), Is.Null);
        }
    }
}
