using UnityEngine;

// Speed based low-pass filter that smooths signal noise. When the signal is fast, is reduces smoothing to avoid lag.
public class OneEuroFilter
{
    private const float VelocityCutoff = 1f;

    private Vector3 value, lastRaw, velocity;
    private bool hasValue;

    public void Reset() => hasValue = false;

    public Vector3 Filter(Vector3 raw, float dt, float minCutoff, float beta, float trust)
    {
        if (!hasValue) // first measurement
        {
            hasValue = true;
            value = lastRaw = raw;
            velocity = Vector3.zero;
            return value;
        }

        velocity = Vector3.Lerp(velocity, (raw - lastRaw) / dt, BlendFactor(VelocityCutoff, dt));
        lastRaw = raw;

        float cutoff = minCutoff + beta * velocity.magnitude;
        value = Vector3.Lerp(value, raw, BlendFactor(cutoff, dt) * trust);
        return value;
    }

    // low-pass filter
    private static float BlendFactor(float cutoff, float dt)
    {
        float timeConstant = 1f / (2f * Mathf.PI * cutoff);
        return dt / (dt + timeConstant);
    }
}