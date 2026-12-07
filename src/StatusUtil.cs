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
