namespace RanchPlus
{
    internal static class AngleMotion
    {
        internal static float Delta(float current, float target)
        {
            float delta = (target - current) % 360f;
            if (delta < 0f)
                delta += 360f;
            return delta > 180f ? delta - 360f : delta;
        }

        internal static float MoveTowards(float current, float target, float maxDelta)
        {
            float delta = Delta(current, target);
            if (System.Math.Abs(delta) < maxDelta)
                return target;
            return current + (delta >= 0f ? maxDelta : -maxDelta);
        }
    }
}
