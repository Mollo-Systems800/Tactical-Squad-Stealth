using System;
using UnityEngine;

namespace BlackoutProtocol.Squad.Commands
{
    public enum CommandStatus : byte { Ready, Running, Succeeded, Failed, Cancelled }
    public enum CommandCancelReason : byte { User, Replaced, OwnerDisabled, ExecutionError }

    public interface ICommand : IDisposable
    {
        CommandStatus Status { get; }
        void Begin();
        void Tick(float deltaTime);
        void Cancel(CommandCancelReason reason);
    }

    internal interface IPathOrder
    {
        Vector3 Destination { get; }
        int CopyPreview(Vector3[] route, int index);
    }
}
