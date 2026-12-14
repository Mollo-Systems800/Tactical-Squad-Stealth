using System;
using UnityEngine;

namespace BlackoutProtocol.Squad.Commands
{
    // Owns accepted commands until removal, then disposes them exactly once.
    // No allocation on enqueue/tick/cancel. Reentrant enqueue/replace is rejected;
    // cancellation requested by a command callback is deferred until its tick ends.
    public sealed class CommandQueue : IDisposable
    {
        private readonly ICommand[] pending;
        private int head, pendingCount;
        private ICommand active;
        private bool executing, cancelRequested;
        private CommandCancelReason deferredReason;
        public int Capacity => pending.Length;
        public int Count => pendingCount + (active == null ? 0 : 1);
        public ICommand Active => active;

        public ICommand At(int index)
        {
            if ((uint)index >= (uint)Count) return null;
            if (active != null && index-- == 0) return active;
            return pending[(head + index) % Capacity];
        }

        public CommandQueue(int capacity)
        {
            if (capacity < 1 || capacity > 64) throw new ArgumentOutOfRangeException(nameof(capacity));
            pending = new ICommand[capacity];
        }

        public bool TryEnqueue(ICommand command)
        {
            if (executing || command == null || command.Status != CommandStatus.Ready || Count >= Capacity) return false;
            if (ReferenceEquals(active, command)) return false;
            for (int i = 0; i < pendingCount; i++)
                if (ReferenceEquals(pending[(head+i)%Capacity], command)) return false;
            pending[(head+pendingCount)%Capacity] = command;
            pendingCount++;
            return true;
        }

        public bool TryReplace(ICommand command)
        {
            if (executing || command == null || command.Status != CommandStatus.Ready) return false;
            if (ReferenceEquals(active, command)) return false;
            for (int i = 0; i < pendingCount; i++)
                if (ReferenceEquals(pending[(head+i)%Capacity], command)) return false;
            CancelAll(CommandCancelReason.Replaced);
            return TryEnqueue(command);
        }

        internal bool TryExecuteImmediate(InstantOrder command, bool interrupt)
        {
            if (executing || command.Status != CommandStatus.Ready) return false;
            if (interrupt) CancelAll(CommandCancelReason.User);
            executing = true;
            try { command.Begin(); }
            catch (Exception exception)
            {
                command.Cancel(CommandCancelReason.ExecutionError);
                Debug.LogException(exception);
            }
            finally
            {
                command.Dispose();
                executing = false;
                if (cancelRequested) CancelAll(deferredReason);
            }
            return true;
        }

        public void Tick(float deltaTime)
        {
            if (executing || !(deltaTime > 0f) || float.IsInfinity(deltaTime)) return;
            executing = true;
            try
            {
                if (active == null && pendingCount > 0)
                {
                    active = pending[head]; pending[head] = null;
                    head = (head+1)%Capacity; pendingCount--;
                }
                if (active == null) return;
                if (active.Status == CommandStatus.Ready) active.Begin();
                if (!cancelRequested && active.Status == CommandStatus.Running) active.Tick(deltaTime);
                if (active.Status != CommandStatus.Running && active.Status != CommandStatus.Ready)
                {
                    ICommand completed = active; active = null;
                    completed.Dispose();
                }
            }
            catch (Exception exception)
            {
                cancelRequested = true; deferredReason = CommandCancelReason.ExecutionError;
                Debug.LogException(exception);
            }
            finally
            {
                executing = false;
                if (cancelRequested) CancelAll(deferredReason);
            }
        }

        public void CancelAll(CommandCancelReason reason)
        {
            if (executing) { cancelRequested = true; deferredReason = reason; return; }
            executing = true;
            try
            {
                ICommand cancelled = active; active = null;
                ReleaseCancelled(cancelled, reason);
                while (pendingCount > 0)
                {
                    cancelled = pending[head]; pending[head] = null;
                    head = (head+1)%Capacity; pendingCount--;
                    ReleaseCancelled(cancelled, reason);
                }
                head = 0;
            }
            finally { executing = false; cancelRequested = false; }
        }

        private static void ReleaseCancelled(ICommand command, CommandCancelReason reason)
        {
            if (command == null) return;
            try { command.Cancel(reason); }
            catch (Exception exception) { Debug.LogException(exception); }
            finally
            {
                try { command.Dispose(); }
                catch (Exception exception) { Debug.LogException(exception); }
            }
        }

        public void Dispose() => CancelAll(CommandCancelReason.OwnerDisabled);
    }
}
