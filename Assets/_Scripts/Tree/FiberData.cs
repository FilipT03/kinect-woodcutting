using System;
using System.Collections.Generic;
using UnityEngine;

public class FiberData
{
    public int rings;
    public int sectors;
    public float radius;
    public float height;
    public bool initialized = false;

    public struct Chip
    {
        public float low, high;
    }

    public struct CutMark
    {
        public float height;
        public int cutId;
    }

    public class Fiber
    {
        public float low, high;
        public float seam;
        public float requiredChipHeight;
        public float area;
        private float _x, _z;
        private Vector2 _xz;
        public float X {
            get => _x;
            set
            {
                _x = value;
                _xz = new Vector2(_x, _z);
            }
        }
        public float Z {
            get => _z;
            set
            {
                _z = value;
                _xz = new Vector2(_x, _z);
            }
        }
        public Vector2 XZ { get => _xz; }
        public List<CutMark> cutMarks = new();

        public Fiber(float chipRequiredHeight)
        {
            low = float.NaN;
            high = float.NaN;
            X = 0; Z = 0;
            this.requiredChipHeight = chipRequiredHeight;
        }
        public bool HasLow() => !float.IsNaN(low);
        public bool HasHigh() => !float.IsNaN(high);
        public bool IsOpen() => HasLow() && HasHigh();

        public float LowOrSeam() => IsOpen() ? low : seam;
        public float HighOrSeam() => IsOpen() ? high : seam;

        public bool AddCutMark(float height, int cutId, out Chip? chip)
        {
            chip = null;
            if (IsOpen() && height > low && height < high) // New cut is inside existing hole
                return false;

            cutMarks.Add(new CutMark { height = height, cutId = cutId });
            cutMarks.Sort((a, b) => a.height.CompareTo(b.height));
            int newMarkIndex = cutMarks.FindIndex(m => m.cutId == cutId);

            bool canExtendDown = newMarkIndex > 0 && height - cutMarks[newMarkIndex - 1].height < requiredChipHeight;
            bool canExtendUp = newMarkIndex < cutMarks.Count - 1 && cutMarks[newMarkIndex + 1].height - height < requiredChipHeight;
            float bottom = canExtendDown ? cutMarks[newMarkIndex - 1].height : height;
            float top = canExtendUp ? cutMarks[newMarkIndex + 1].height : height;

            if (!IsOpen())
            {
                // The hole can be created between the neighboring cut marks of the new cut, if they are within the required chip height.
                if (!canExtendDown && !canExtendUp)
                    return false;
                low = bottom;
                high = top;
                chip = new Chip { low = low, high = high };
            }
            // For chips to be created, the new cut must be within chipping distance of the existing hole.
            // The chip can then propagate to max one step further.
            else if (height < low && low - height <= requiredChipHeight)
            {
                chip = new Chip { low = bottom, high = low };
                low = bottom;
            }
            else if (height > high && height - high <= requiredChipHeight)
            {
                chip = new Chip { low = high, high = top };
                high = top;
            }
            else
                return false;

            cutMarks.RemoveAll(m => m.height >= low && m.height <= high);
            return true;
        }

        public static float CalculateArea(int rings, int sectors, int ring)
        {
            float ringWidth = 1f / rings;
            float sectorWidth = (2f * ringWidth * (1 + ring) * Mathf.PI) / sectors;
            if (ring == -1) // center
                return (ringWidth * ringWidth / 4f) * Mathf.PI;
            else if (ring == rings - 1) // outer ring
            {
                float prevSectorWidth = (2f * ringWidth * ring * Mathf.PI) / sectors;
                float middleAreaLine = sectorWidth - (sectorWidth - prevSectorWidth) / 4f;
                return middleAreaLine * ringWidth / 2f;
            }
            else
                return sectorWidth * ringWidth;
        }
    }

    public Fiber[,] fibers;
    public Fiber centerFiber;

    public FiberData(int rings, int sectors, float radius, float height)
    {
        this.rings = rings;
        this.sectors = sectors;
        this.radius = radius;
        this.height = height;
    }

    public void Initialize(float chipRequiredHeight)
    {
        fibers = new Fiber[rings,sectors];
        for (int ring = 0; ring < rings; ring++)
        {
            float radius = (float)(ring + 1) / rings;
            float area = Fiber.CalculateArea(rings, sectors, ring);
            for (int sector = 0; sector < sectors; sector++)
            {
                fibers[ring, sector] = new Fiber(chipRequiredHeight);
                float angle = 2 * Mathf.PI * (float)sector / sectors;
                fibers[ring, sector].X = radius * Mathf.Cos(angle);
                fibers[ring, sector].Z = radius * Mathf.Sin(angle);
                fibers[ring, sector].area = area;
            }
        }
        centerFiber = new Fiber(chipRequiredHeight);
        centerFiber.X = 0; centerFiber.Z = 0;
        centerFiber.area = Fiber.CalculateArea(rings, sectors, -1);
        initialized = true;
    }

    public float SeparateClosedFibers(float roughness)
    {
        float sum = 0f, weights = 0f;
        foreach (Fiber fiber in fibers)
            if (fiber.IsOpen()) 
            { 
                sum += (fiber.low + fiber.high) / 2f * fiber.area; 
                weights += fiber.area; 
            }
        float split = sum / weights;

        foreach (Fiber fiber in fibers) 
            Break(fiber);
        Break(centerFiber);
        return split;


        void Break(Fiber f)
        {
            if (!f.IsOpen()) 
                f.low = f.high = split + UnityEngine.Random.Range(-roughness, roughness);
        }
    }
}
