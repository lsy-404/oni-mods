using System;

namespace RanchPlus
{
    // Marks a building config for automatic build menu and research registration.
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class ModBuildingAttribute : Attribute
    {
        public string Category { get; }
        public string Subcategory { get; }
        public string After { get; }
        public string Tech { get; set; } = ModTech.ID;

        public ModBuildingAttribute(string category, string subcategory, string after)
        {
            Category = category;
            Subcategory = subcategory;
            After = after;
        }
    }

    // Marks a static class exposing `public static void Define(System.Action<string, string> add)` with English default strings.
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class StringsProviderAttribute : Attribute
    {
    }
}
