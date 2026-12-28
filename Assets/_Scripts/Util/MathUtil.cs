using UnityEngine;

public static class MathUtil
{
    public struct Triangle
    {
        public Vector3 v0, v1, v2;
        public Triangle(Vector3 v0,  Vector3 v1, Vector3 v2)
        {
            this.v0 = v0;
            this.v1 = v1;
            this.v2 = v2;
        }
    }

    public static bool FiberHitsTriangle(float x, float z, Vector3 a, Vector3 b, Vector3 c, out float y, out Vector3 weight)
    {
        // 2D variation of Möller–Trumbore algorithm
        y = 0f;
        weight = Vector3.zero;
        float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
        if (Mathf.Abs(d) < 1e-8f) return false; // projection has no area
        float wa = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / d;
        float wb = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / d;
        float wc = 1f - wa - wb;
        if (wa < 0f || wb < 0f || wc < 0f) return false; // outside of the triangle

        // y value of the hit
        y = wa * a.y + wb * b.y + wc * c.y;
        weight = new Vector3(wa, wb, wc);

        return true;
    }
}
