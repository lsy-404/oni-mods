using UnityEngine;

namespace RanchPlus
{
    // Rotating arm built the same way as the Auto-Sweeper's, for buildings using conveyor_transferarm_kanim.
    public sealed class ArmVisual
    {
        private const float DegreesPerSecond = 360f;
        private readonly GameObject armGo;
        private readonly KBatchedAnimController armAnim;
        private float rotation = 45f;
        private bool working;

        public ArmVisual(KMonoBehaviour owner)
        {
            KBatchedAnimController body = owner.GetComponent<KBatchedAnimController>();
            string name = owner.name + ".arm";
            armGo = new GameObject(name);
            armGo.SetActive(false);
            armGo.transform.parent = body.transform;
            armGo.AddComponent<LoopingSounds>();
            armGo.AddComponent<KPrefabID>().PrefabTag = new Tag(name);
            armAnim = armGo.AddComponent<KBatchedAnimController>();
            armAnim.AnimFiles = new[] { body.AnimFiles[0] };
            armAnim.initialAnim = "arm";
            armAnim.isMovable = true;
            armAnim.sceneLayer = Grid.SceneLayer.TransferArm;
            body.SetSymbolVisiblity("arm_target", false);
            Vector3 pos = body.GetSymbolTransform(new HashedString("arm_target"), out _).GetColumn(3);
            pos.z = Grid.GetLayerZ(Grid.SceneLayer.TransferArm);
            armGo.transform.SetPosition(pos);
            armAnim.SetBatchGroupOverride(body.GetBatchGroupIDOverride());
            armGo.SetActive(true);
            RanchArt.ApplyTo(armAnim, owner.PrefabID().Name);
            new KAnimLink(body, armAnim);
            Apply();
        }

        public void SetTint(Color32 tint) => armAnim.TintColour = tint;

        // Tiles draw over the arm, so it holds its angle on the target instead of sweeping behind them.
        public void Update(float dt, Vector3? target)
        {
            bool aimed = false;
            if (target.HasValue)
            {
                Vector3 dir = target.Value - armGo.transform.GetPosition();
                dir.z = 0f;
                float goal = MathUtil.AngleSigned(Vector3.up, dir, Vector3.forward);
                rotation = AngleMotion.MoveTowards(rotation, goal, DegreesPerSecond * dt);
                aimed = System.Math.Abs(AngleMotion.Delta(rotation, goal)) < 0.1f;
            }
            if (aimed != working)
            {
                working = aimed;
                armAnim.Play(working ? "arm_pickup" : "arm", KAnim.PlayMode.Loop);
            }
            Apply();
        }

        private void Apply() => armGo.transform.rotation = Quaternion.Euler(0f, 0f, rotation);

        public void Destroy()
        {
            if (armGo != null)
                Object.Destroy(armGo);
        }
    }
}
