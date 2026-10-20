using System;

namespace UayBalam.NeonMarimba.Scenarios.Common
{
    /// <summary>
    /// A preallocated pool for one-shot effects (TECH-09): hands out items round-robin, so the oldest effect is reused
    /// when every item is busy. Never allocates after construction.
    /// </summary>
    public sealed class OneShotPool<T>
    {
        readonly T[] _items;
        int _next;

        public OneShotPool(T[] items)
        {
            if (items == null || items.Length == 0) throw new ArgumentException("A pool needs at least one item.", nameof(items));
            _items = items;
        }

        public int Count => _items.Length;

        public T this[int index] => _items[index];

        /// <summary>The next item and its index (the least recently handed out).</summary>
        public T Next(out int index)
        {
            index = _next;
            _next = (_next + 1) % _items.Length;
            return _items[index];
        }
    }
}
