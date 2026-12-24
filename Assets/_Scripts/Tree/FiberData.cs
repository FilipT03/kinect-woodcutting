using UnityEngine;

public class FiberData
{
    public int rings = 10;
    public int sectors = 20;

    public class Fiber
    {
        public float low, high;
        public float x, z;
        public Fiber()
        {
            low = float.NaN;
            high = float.NaN;
            x = 0; z = 0;
        }
        public bool HasOneCut() => low != -1 ^ high != -1;
        public bool HasTwoCuts() => low != -1 && high != -1;
        public bool IsUncut() => low == -1 && high == -1;
    }

    public Fiber[,] fibers;
    public Fiber centerFiber;

    public FiberData(int rings, int sectors)
    {
        this.rings = rings;
        this.sectors = sectors;
    }

    public void Initialize()
    {
        fibers = new Fiber[rings,sectors];
        for (int ring = 0; ring < rings; ring++)
        {
            float radius = (float)(ring + 1) / rings;
            for (int sector = 0; sector < sectors; sector++)
            {
                fibers[ring, sector] = new Fiber();
                float angle = 2 * Mathf.PI * (float)sector / sectors;
                fibers[ring, sector].x = radius * Mathf.Cos(angle);
                fibers[ring, sector].z = radius * Mathf.Sin(angle);
            }
        }
    }
}
