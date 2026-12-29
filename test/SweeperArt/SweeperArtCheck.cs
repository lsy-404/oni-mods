using System;
using System.Linq;
using UnityEngine;

public static class SweeperArtCheck
{
    public sealed class Snapshot
    {
        internal float[] Body;
        internal float[] Arm;
    }

    public static Snapshot Capture(GameObject sweeper)
    {
        var controllers = Controllers(sweeper);
        return new Snapshot { Body = Read(controllers[0]), Arm = Read(controllers[1]) };
    }

    public static void AssertUnchanged(Snapshot baseline, GameObject fertilizer, GameObject harvester, GameObject sweeper)
    {
        if (baseline == null) throw new ArgumentNullException(nameof(baseline));
        var vanilla = Controllers(sweeper);
        Compare(baseline.Body, Read(vanilla[0]), "sweeper body");
        Compare(baseline.Arm, Read(vanilla[1]), "sweeper arm");
        var sets = new[] { vanilla, fertilizer == null ? null : Controllers(fertilizer),
                           harvester == null ? null : Controllers(harvester) };
        for (int i = 0; i < sets.Length; i++)
        {
            if (sets[i] == null) continue;
            foreach (var controller in sets[i]) Read(controller);
            for (int j = i + 1; j < sets.Length; j++)
                if (sets[j] != null && sets[i].Any(a => sets[j].Any(b => a.GetBatch() == b.GetBatch())))
                    throw new InvalidOperationException("Different building appearances share a render batch");
        }
    }

    private static KBatchedAnimController[] Controllers(GameObject building)
    {
        if (building == null) throw new ArgumentNullException(nameof(building));
        var body = building.GetComponent<KBatchedAnimController>();
        var arms = building.GetComponentsInChildren<KBatchedAnimController>(true)
            .Where(c => c.gameObject != building && c.sceneLayer == Grid.SceneLayer.TransferArm).ToArray();
        if (body == null || arms.Length != 1)
            throw new InvalidOperationException("Expected one body and one transfer arm controller");
        return new[] { body, arms[0] };
    }

    private static float[] Read(KBatchedAnimController controller)
    {
        var batch = controller.GetBatch();
        if (batch == null || batch.group == null || batch.group.data == null)
            throw new InvalidOperationException("Controller has not entered a render batch");
        int index = batch.Controllers.IndexOf(controller);
        int count = batch.group.data.maxSymbolFrameInstancesPerbuild;
        if (index < 0 || count <= 0)
            throw new InvalidOperationException("Controller batch slot is unavailable");
        int offset = checked(index * count * 12);
        var flags = new float[count];
        var texture = batch.symbolOverrideInfoTex;
        if (texture == null) return flags;
        var data = texture.GetFloatDataPointer();
        if (data.Length < offset + count * 12)
            throw new InvalidOperationException("Override texture does not contain controller slot");
        for (int i = 0; i < count; i++) flags[i] = data[offset + i * 12 + 1];
        return flags;
    }

    private static void Compare(float[] expected, float[] actual, string label)
    {
        if (expected.Length != actual.Length)
            throw new InvalidOperationException(label + " symbol layout changed; capture a comparable baseline");
        for (int i = 0; i < expected.Length; i++)
            if (expected[i] != actual[i])
                throw new InvalidOperationException(label + " override flag changed at symbol " + i);
    }
}
