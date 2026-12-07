using System;

namespace RanchPlus
{
    internal struct StatusSlot
    {
        private Guid handle;
        private StatusItem current;

        public void Set(KSelectable selectable, StatusItem next, object data)
        {
            if (next == current)
                return;
            if (handle != Guid.Empty)
                handle = selectable.RemoveStatusItem(handle);
            current = next;
            if (next != null)
                handle = selectable.AddStatusItem(next, data);
        }
    }
}

namespace RanchPlus
{
    // KPrefabID hashes by prefab tag, which changes once the object is destroyed, so keys must use identity.
    internal sealed class IdentityComparer<T> : System.Collections.Generic.IEqualityComparer<T> where T : class
    {
        public static readonly IdentityComparer<T> Instance = new IdentityComparer<T>();

        public bool Equals(T x, T y) => ReferenceEquals(x, y);

        public int GetHashCode(T obj) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj);
    }
}
