using UnityEngine;

namespace Taller
{
    /// <summary>Things the player can pick up and carry with a finger: the plug, the glass panel's grip, and the new parts in hand.</summary>
    public enum DragKind { None, Plug, Panel, HandRam, HandDisk }

    public class DragHandle : MonoBehaviour
    {
        public DragKind kind;
    }
}
