using System.Collections.Generic;
using UnityEngine;

namespace RanchPlus
{
    public enum WorkFxState
    {
        Off,
        Idle,
        Working,
    }

    // Animated working parts (ranchplus_fx_kanim) drawn as a child controller in front of a finished building, same way as ArmVisual.
    public sealed class WorkFx : KMonoBehaviour
    {
        private const string FxAnim = "ranchplus_fx_kanim";
        private static readonly HashedString OffBank = "off";
        private static readonly HashedString IdleBank = "blink_idle";

        // Offsets are in tiles from the building origin cell's bottom centre, on the spot of the art that suits the effect.
        private static readonly Dictionary<string, KeyValuePair<string, Vector2>> Specs = new Dictionary<string, KeyValuePair<string, Vector2>>
        {
            { CritterSpaceExpanderConfig.ID, Spec("scan_loop", 0f, 0.55f) },
            { RoomSpaceExpanderConfig.ID, Spec("scan_loop", 0f, 0.5f) },
            { AutoGroomerConfig.ID, Spec("groom_loop", 0.5f, 1.7f) },
            { AutoGroomerAquaticConfig.ID, Spec("groom_loop", 0.4f, 1.8f) },
            { AutoShearerConfig.ID, Spec("shear_loop", -0.65f, 1.5f) },
            { AutoShearerAquaticConfig.ID, Spec("shear_loop", -0.65f, 1.8f) },
            { AutoMilkerConfig.ID, Spec("milk_loop", 0.65f, 1.4f) },
            { AutoMilkerAquaticConfig.ID, Spec("milk_loop", 0.7f, 1.5f) },
            { AdvancedCreatureFeederConfig.ID, Spec("feed_loop", 0f, 1.45f) },
            { AdvancedFishFeederConfig.ID, Spec("feed_loop", 0f, 2.3f) },
            { AdvancedIncubatorConfig.ID, Spec("incubate_loop", 0.5f, 1.4f) },
            { AutoFertilizerConfig.ID, Spec("fertilize_loop", 0f, 0.8f) },
            { AutoHarvesterConfig.ID, Spec("harvest_loop", -0.95f, 0.8f) },
            { LifeSupportConfig.ID, Spec("vitals_loop", -0.1f, 0.4f) },
        };

        public string loop;
        public Vector2 offset;

        private KBatchedAnimController fx;
        private WorkFxState state;
        private HashedString current;
        private HashedString working;

        private static KeyValuePair<string, Vector2> Spec(string loop, float x, float y) =>
            new KeyValuePair<string, Vector2>(loop, new Vector2(x, y));

        // Registers the effect on a building's complete prefab.
        internal static void AddTo(GameObject go, string prefabId)
        {
            if (!Specs.TryGetValue(prefabId, out var spec))
                return;
            WorkFx component = go.AddOrGet<WorkFx>();
            component.loop = spec.Key;
            component.offset = spec.Value;
        }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            KAnimFile file = Assets.GetAnim(FxAnim);
            if (file == null)
            {
                Debug.LogWarning("[RanchPlus] " + FxAnim + " is missing; working effects are disabled.");
                return;
            }
            KBatchedAnimController body = GetComponent<KBatchedAnimController>();
            string fxName = name + ".fx";
            GameObject go = new GameObject(fxName);
            go.SetActive(false);
            go.transform.parent = body.transform;
            go.AddComponent<KPrefabID>().PrefabTag = new Tag(fxName);
            fx = go.AddComponent<KBatchedAnimController>();
            fx.AnimFiles = new[] { file };
            fx.initialAnim = OffBank.ToString();
            fx.isMovable = true;
            Grid.SceneLayer layer = (Grid.SceneLayer)Mathf.Max((int)Grid.SceneLayer.Ore, (int)body.sceneLayer + 1);
            fx.sceneLayer = layer;
            Vector3 local = new Vector3(offset.x, offset.y, 0f);
            if (TryGetComponent(out Rotatable rotatable))
                local = rotatable.GetRotatedOffset(local);
            Vector3 pos = transform.GetPosition() + local;
            pos.z = Grid.GetLayerZ(layer);
            go.transform.SetPosition(pos);
            go.SetActive(true);
            new KAnimLink(body, fx);
            working = new HashedString(loop);
            current = default;
            Set(state);
        }

        protected override void OnCleanUp()
        {
            if (fx != null)
                Destroy(fx.gameObject);
            base.OnCleanUp();
        }

        public void Set(WorkFxState next)
        {
            state = next;
            if (fx == null)
                return;
            HashedString bank = next == WorkFxState.Working ? working : next == WorkFxState.Idle ? IdleBank : OffBank;
            if (bank == current)
                return;
            current = bank;
            fx.Play(bank, KAnim.PlayMode.Loop);
        }
    }
}
