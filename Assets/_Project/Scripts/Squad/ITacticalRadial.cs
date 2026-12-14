using UnityEngine;

namespace BlackoutProtocol.Squad
{
    public interface ITacticalRadial
    {
        bool IsOpen { get; }
        bool Open(Vector2 screenPoint, bool enqueue);
        void Choose(int index);
        void ChooseAt(Vector2 screenPoint);
        void Close();
    }
}
