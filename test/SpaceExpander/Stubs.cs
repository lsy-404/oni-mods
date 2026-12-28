using System;
using System.Collections.Generic;

namespace KSerialization
{
    public enum MemberSerialization { OptIn }
    [AttributeUsage(AttributeTargets.Class)] public sealed class SerializationConfigAttribute : Attribute
    {
        public SerializationConfigAttribute(MemberSerialization value) { }
    }
}

namespace HarmonyLib
{
    [AttributeUsage(AttributeTargets.Class)] public sealed class HarmonyPatch : Attribute
    {
        public HarmonyPatch(Type type, string method) { }
    }
}

[AttributeUsage(AttributeTargets.Field)] public sealed class MyCmpReq : Attribute { }
[AttributeUsage(AttributeTargets.Field)] public sealed class MyCmpGet : Attribute { }
public interface ISim1000ms { void Sim1000ms(float dt); }
public class KMonoBehaviour
{
    public int TestCell;
    protected virtual void OnSpawn() { }
    protected virtual void OnCleanUp() { }
    protected void Subscribe(int hash, Action<object, object> action, object component) { }
}
public sealed class Operational
{
    public bool IsOperational;
    public bool IsActive;
    public void SetActive(bool value) => IsActive = value;
}
public sealed class EnergyConsumer { public float BaseWattageRating; }
public sealed class KSelectable { }
public sealed class KBatchedAnimController { }
public sealed class WorkFx { public void Set(WorkFxState state) { } }
public enum WorkFxState { Off, Idle, Working }
public enum MachineState { Off, Idle, AtLimit, Working }
public struct HashedString { public static implicit operator HashedString(string value) => new HashedString(); }
public struct StatusSlot { public void Set(KSelectable selectable, StatusItem status, object data) { } }
public sealed class StatusItem
{
    public enum IconType { Info }
    public Func<string, object, string> resolveStringCallback;
    public StatusItem(string id, string name, string tooltip, string icon, IconType iconType, NotificationType notificationType, bool multiple, int overlay) { }
}
public enum NotificationType { Neutral }
public static class OverlayModes { public static readonly Overlay None = new Overlay(); public sealed class Overlay { public int ID; } }
public static class Visuals
{
    public static void Apply(KBatchedAnimController anim, MachineState state) { }
    public static void Play(KBatchedAnimController anim, ref HashedString current, string first, string second) { }
}
public static class Grid
{
    public static int PosToCell(object value) => value is KMonoBehaviour component ? component.TestCell : -1;
    public static bool IsValidCell(int cell) => cell >= 0;
}
public sealed class Game
{
    public static Game Instance;
    public RoomProber roomProber;
    public void OnPrefabInit() { }
}
public sealed class RoomProber
{
    public readonly Dictionary<int, CavityInfo> Cavities = new Dictionary<int, CavityInfo>();
    public CavityInfo GetCavityForCell(int cell) => Cavities.TryGetValue(cell, out var cavity) ? cavity : null;
    public void SolidChangedEvent(int cell, bool ignoreDoors) { }
}
public enum GameHashes { OperationalChanged }
public sealed class CavityInfo
{
    public int NumCells;
    public Occupancy occupancy = new Occupancy();
    public readonly List<object> fishes = new List<object>();
}
public sealed class Occupancy { public int OccupiedCellCount; public int HatchedEggOccupiedCellCount; }
public sealed class FishOvercrowingManager
{
    public static FishOvercrowingManager Instance;
    public sealed class Pond { public Occupancy occupancy = new Occupancy(); public int cellCount; }
    public Pond GetPond(int cell) => null;
}
public sealed class RoomType { public string Name = "Room"; }
public static class RoomRules
{
    public static int ComputeRoomDelta(CavityInfo cavity, out RoomType target) { target = null; return 0; }
}
public static class GameUtil { public static string GetFormattedWattage(float value) => value.ToString(); }
namespace RanchPlus
{
    public sealed class RanchPlusOptions
    {
        public static readonly RanchPlusOptions Instance = new RanchPlusOptions();
        public float CritterWattsPerCell = 1, CritterMaxWatts = 100, RoomWattsPerCell = 1, RoomMaxWatts = 100;
    }
    public static class ModStrings { public static string Get(string key) => key; }
}
