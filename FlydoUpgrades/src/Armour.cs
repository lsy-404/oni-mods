using HarmonyLib;
using UnityEngine;

namespace FlydoUpgrades
{
    // Marks the Flydo as knocked down for a while; FlydoKnockdownStates plays the fall and recovery.
    internal static class Knockdown
    {
        public static void Apply(GameObject flydo)
        {
            KPrefabID id = flydo.GetComponent<KPrefabID>();
            if (id.HasTag(FlydoTags.KnockedDown))
                return;
            id.AddTag(FlydoTags.KnockedDown);
            GameScheduler.Instance.Schedule("FlydoKnockdown", FlydoUpgradesOptions.Instance.ArmouredKnockdownSeconds, data =>
            {
                if (id != null)
                    id.RemoveTag(FlydoTags.KnockedDown);
            });
        }
    }

    public sealed class FlydoKnockdownStates : GameStateMachine<FlydoKnockdownStates, FlydoKnockdownStates.Instance, IStateMachineTarget, FlydoKnockdownStates.Def>
    {
        public class Def : BaseDef
        {
        }

        public new class Instance : GameInstance
        {
            public Instance(Chore<Instance> chore, Def def)
                : base((IStateMachineTarget)chore, def)
            {
                chore.choreType.interruptPriority = Db.Get().ChoreTypes.Die.interruptPriority;
                chore.masterPriority.priority_class = PriorityScreen.PriorityClass.compulsory;
                chore.AddPrecondition(ChorePreconditions.instance.HasTag, FlydoTags.KnockedDown);
            }
        }

        public State pre;
        public State fall;
        public State landed;
        public State down;
        public State recover;
        public State done;

        public override void InitializeStates(out BaseState default_state)
        {
            default_state = pre;
            root.TagTransition(FlydoTags.KnockedDown, recover, on_remove: true)
                .Exit(smi =>
                {
                    if (GameComps.Fallers.Has(smi.gameObject))
                        GameComps.Fallers.Remove(smi.gameObject);
                });
            pre.PlayAnim("power_down_pre").OnAnimQueueComplete(fall);
            fall.PlayAnim("power_down_loop", KAnim.PlayMode.Loop)
                .Enter(smi =>
                {
                    if (!GameComps.Fallers.Has(smi.gameObject))
                        GameComps.Fallers.Add(smi.gameObject, Vector2.zero);
                })
                .Update((smi, dt) =>
                {
                    if (!GameComps.Gravities.Has(smi.gameObject))
                        smi.GoTo(landed);
                })
                .EventTransition(GameHashes.Landed, landed);
            landed.PlayAnim("power_down_pst").OnAnimQueueComplete(down);
            down.PlayAnim("dead_battery");
            recover.PlayAnim("power_up").OnAnimQueueComplete(done);
            done.BehaviourComplete(FlydoTags.KnockedDown);
        }
    }

    // Comet damage reaches entities through Comet.DamageThings; armoured Flydos are knocked down instead.
    [HarmonyPatch(typeof(Comet), "DamageThings")]
    internal static class Comet_DamageThings
    {
        internal static bool Active;

        private static void Prefix() => Active = true;

        private static void Postfix() => Active = false;
    }

    [HarmonyPatch(typeof(Health), nameof(Health.Damage))]
    internal static class Health_Damage
    {
        private static bool Prefix(Health __instance)
        {
            if (!Comet_DamageThings.Active || !__instance.TryGetComponent(out KPrefabID id) || !id.HasTag(FlydoTags.Armoured))
                return true;
            Knockdown.Apply(__instance.gameObject);
            return false;
        }
    }

    // MultitoolController has drone anims only for pickup, store and build, and logs an error (a crash dialog) for any other context.
    internal static class DroneDigAnims
    {
        public static void Register()
        {
            var anims = Traverse.Create(typeof(MultitoolController)).Field("drone_anims").GetValue<System.Collections.Generic.Dictionary<HashedString, string[]>>();
            string[] build = { "build_pre", "build_loop", "build_pst" };
            anims["dig"] = build;
            anims["specialistdig"] = build;
        }
    }

    // FetchDrone switches every errand group off when it spawns; armoured and digging Flydos take digging back.
    [HarmonyPatch(typeof(FetchDrone), "OnSpawn")]
    internal static class FetchDrone_OnSpawn
    {
        private static void Postfix(FetchDrone __instance)
        {
            if (__instance.TryGetComponent(out KPrefabID id) && (id.HasTag(FlydoTags.Armoured) || id.HasTag(FlydoTags.Digger)))
                __instance.GetComponent<ChoreConsumer>().SetPermittedByUser(Db.Get().ChoreGroups.Dig, is_allowed: true);
        }
    }
}
