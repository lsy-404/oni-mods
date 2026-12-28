using System;
using System.Collections.Generic;
using System.Reflection;
using RanchPlus;

static class Program
{
    static readonly BindingFlags InstanceFields = BindingFlags.Instance | BindingFlags.NonPublic;
    static readonly BindingFlags StaticFields = BindingFlags.Static | BindingFlags.NonPublic;

    static void Assert(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    static void Set(object instance, string field, object value) =>
        typeof(SpaceExpanderBase).GetField(field, InstanceFields).SetValue(instance, value);

    static void TurnOff(SpaceExpanderBase expander)
    {
        var operational = (Operational)typeof(SpaceExpanderBase).GetField("operational", InstanceFields).GetValue(expander);
        operational.IsOperational = false;
        expander.Sim1000ms(1f);
    }

    static List<SpaceExpanderBase> Registry(Type type) =>
        (List<SpaceExpanderBase>)type.GetField("All", StaticFields).GetValue(null);

    static T Expander<T>(int cell, bool providing) where T : SpaceExpanderBase, new()
    {
        var value = new T { TestCell = cell };
        Set(value, "cell", cell);
        Set(value, "providing", providing);
        Set(value, "operational", new Operational { IsOperational = providing });
        Set(value, "energyConsumer", new EnergyConsumer());
        Set(value, "selectable", new KSelectable());
        Registry(typeof(T)).Add(value);
        return value;
    }

    static void CleanUp(SpaceExpanderBase expander) =>
        typeof(SpaceExpanderBase).GetMethod("OnCleanUp", InstanceFields).Invoke(expander, null);

    static void Main(string[] args)
    {
        bool old = args.Length > 0 && args[0] == "--old";
        var rooms = Registry(typeof(RoomSpaceExpander));
        var critters = Registry(typeof(CritterSpaceExpander));
        var cavity = new CavityInfo { NumCells = 10 };
        var other = new CavityInfo { NumCells = 10 };

        rooms.Clear();
        critters.Clear();
        var first = Expander<RoomSpaceExpander>(10, true);
        Game.Instance = new Game { roomProber = null };
        if (old)
        {
            try { RoomSpaceExpander.Serves(cavity); }
            catch (NullReferenceException)
            {
                Console.WriteLine("Original source reproduces null roomProber during lookup");
                return;
            }
            throw new Exception("Expected original lookup to throw with a nonempty active registry");
        }

        Assert(!RoomSpaceExpander.Serves(cavity), "Constructor-time lookup must not serve a cavity");
        first.Sim1000ms(1f);
        Game.Instance = null;
        Assert(!RoomSpaceExpander.Serves(cavity), "Lookup must tolerate a missing game");
        first.Sim1000ms(1f);

        Game.Instance = new Game { roomProber = new RoomProber() };
        Game.Instance.roomProber.Cavities[10] = cavity;
        Game.Instance.roomProber.Cavities[20] = cavity;
        Game.Instance.roomProber.Cavities[30] = other;
        typeof(RoomSpaceExpander).GetField("delta", InstanceFields).SetValue(first, 7);
        var second = Expander<RoomSpaceExpander>(20, true);
        typeof(RoomSpaceExpander).GetField("delta", InstanceFields).SetValue(second, 3);
        rooms.Insert(0, null);
        Assert(RoomSpaceExpander.Serves(cavity), "An active same-room expander should serve its room");
        Assert(RoomSpaceExpander.RoomDelta(cavity) == 7, "The first active same-room expander should be primary");
        Assert(!RoomSpaceExpander.Serves(other), "An expander must not affect another room");
        TurnOff(first);
        Assert(RoomSpaceExpander.RoomDelta(cavity) == 3, "The next active expander should take over");
        CleanUp(second);
        Assert(!RoomSpaceExpander.Serves(cavity), "A removed expander must stop serving its room");

        cavity.occupancy.OccupiedCellCount = 12;
        cavity.occupancy.HatchedEggOccupiedCellCount = 2;
        var animal = Expander<CritterSpaceExpander>(20, true);
        Assert(CritterSpaceExpander.LandBonus(cavity) == 4, "Animal space bonus should match the occupied-cell deficit");
        Assert(CritterSpaceExpander.LandBonus(other) == 0, "Animal space must stay in the same room");
        var pond = new FishOvercrowingManager.Pond { cellCount = 5 };
        pond.occupancy.OccupiedCellCount = 8;
        pond.occupancy.HatchedEggOccupiedCellCount = 1;
        Assert(CritterSpaceExpander.WaterBonus(cavity, pond) == 4, "Aquatic space bonus should match the pond deficit");
        Assert(CritterSpaceExpander.WaterBonus(other, pond) == 0, "Aquatic space must stay in the same room");
        Assert(CritterSpaceExpander.WaterBonus(cavity, null) == 0, "A missing pond must not add space");
        TurnOff(animal);
        Assert(CritterSpaceExpander.LandBonus(cavity) == 0, "An unpowered expander must not add space");
        Assert(CritterSpaceExpander.WaterBonus(cavity, pond) == 0, "An unpowered expander must not add aquatic space");

        var prefixType = typeof(SpaceExpanderBase).Assembly.GetType("RanchPlus.Game_OnPrefabInit");
        var prefix = prefixType?.GetMethod("Prefix", StaticFields);
        Assert(prefix != null, "Game initialization reset is missing");
        for (int i = 0; i < 2; i++)
        {
            Expander<RoomSpaceExpander>(10, true);
            Expander<CritterSpaceExpander>(20, true);
            Game.Instance = new Game { roomProber = null };
            prefix.Invoke(null, null);
            Assert(rooms.Count == 0 && critters.Count == 0, "Game initialization must clear both registries");
            Assert(!RoomSpaceExpander.Serves(cavity), "A new game must not use an old room registration");
            Game.Instance.roomProber = new RoomProber();
            Game.Instance.roomProber.Cavities[10] = cavity;
            var current = Expander<RoomSpaceExpander>(10, true);
            Assert(RoomSpaceExpander.Serves(cavity), "A fresh expander should work after the room prober is ready");
            CleanUp(current);
        }
        Console.WriteLine("Space expander load and room checks passed");
    }
}
