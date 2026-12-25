using NUnit.Framework;
using System;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class FiberData
{
    public int rings;
    public int sectors;
    public float radius;
    public float height;

    public struct Chip
    {
        public float low, high;
    }

    public struct CutMark
    {
        public float height;
        public GUID cutId;
    }

    public class Fiber
    {
        public float low, high;
        public float seam;
        public float requiredChipHeight;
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
        public List<CutMark> cutMarks = new(), oldMarks = new();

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

        public bool AddCutMark(float height, GUID cutId, out Chip? chip)
        {
            if (IsOpen() && height > low && height < high) // New cut is inside existing hole
            {
                chip = null;
                return false;
            }

            cutMarks.Add(new CutMark { height = height, cutId = cutId });
            cutMarks.Sort((a, b) => a.height.CompareTo(b.height));
            int newMarkIndex = cutMarks.FindIndex(m => Mathf.Approximately(m.height, height));

            if (IsOpen())
            {
                // For chips to be created, the new cut must be within chipping distance of the existing hole.
                // The chip can then propagate to max one step further.
                if (height < low && low - height <= requiredChipHeight)
                {
                    if (newMarkIndex > 0 && height - cutMarks[newMarkIndex - 1].height < requiredChipHeight)
                    {
                        chip = new Chip { low = cutMarks[newMarkIndex - 1].height, high = low };
                        low = cutMarks[newMarkIndex - 1].height;
                        oldMarks.AddRange(cutMarks.GetRange(newMarkIndex - 1, 2));
                        cutMarks.RemoveRange(newMarkIndex - 1, 2); // Propagated mark and the new mark
                    }
                    else
                    {
                        chip = new Chip { low = height, high = low };
                        low = height;
                        oldMarks.Add(cutMarks[newMarkIndex]);
                        cutMarks.RemoveAt(newMarkIndex);
                    }
                    return true;
                }
                else if (height > high && height - high <= requiredChipHeight)
                {
                    if (newMarkIndex < cutMarks.Count - 1 && cutMarks[newMarkIndex + 1].height - height < requiredChipHeight)
                    {
                        chip = new Chip { low = high, high = cutMarks[newMarkIndex + 1].height };
                        high = cutMarks[newMarkIndex + 1].height;
                        oldMarks.AddRange(cutMarks.GetRange(newMarkIndex, 2));
                        cutMarks.RemoveRange(newMarkIndex, 2); // Propagated mark and the new mark
                    }
                    else
                    {
                        chip = new Chip { low = high, high = height };
                        high = height;
                        oldMarks.Add(cutMarks[newMarkIndex]);
                        cutMarks.RemoveAt(newMarkIndex);
                    }
                    return true;
                }
            }
            else
            {
                // The hole can be created between the neighboring cut marks of the new cut, if they are within the required chip height.
                bool extendDown = false, extendUp = false;
                if (newMarkIndex > 0 && height - cutMarks[newMarkIndex - 1].height <= requiredChipHeight)
                    extendDown = true;
                if (newMarkIndex < cutMarks.Count - 1 && cutMarks[newMarkIndex + 1].height - height <= requiredChipHeight)
                    extendUp = true;
                if (extendDown && extendUp)
                {
                    low = cutMarks[newMarkIndex - 1].height;
                    high = cutMarks[newMarkIndex + 1].height;
                    oldMarks.AddRange(cutMarks.GetRange(newMarkIndex - 1, 3));
                    cutMarks.RemoveRange(newMarkIndex - 1, 3); // Propagated marks and the new mark
                    chip = new Chip { low = low, high = high };
                    return true;
                }
                else if (extendDown)
                {
                    low = cutMarks[newMarkIndex - 1].height;
                    high = height;
                    oldMarks.AddRange(cutMarks.GetRange(newMarkIndex - 1, 2));
                    cutMarks.RemoveRange(newMarkIndex - 1, 2);
                    chip = new Chip { low = low, high = high };
                    return true;
                }
                else if (extendUp)
                {
                    low = height;
                    high = cutMarks[newMarkIndex + 1].height;
                    oldMarks.AddRange(cutMarks.GetRange(newMarkIndex, 2));
                    cutMarks.RemoveRange(newMarkIndex, 2);
                    chip = new Chip { low = low, high = high };
                    return true;
                }
                else
                {
                    chip = null;
                    return false;
                }
            }
            chip = null;
            return false;
        }
    }

    public Fiber[,] fibers;
    public Fiber centerFiber;

    public FiberData(int rings, int sectors, float radisu, float height)
    {
        this.rings = rings;
        this.sectors = sectors;
        this.radius = radisu;
        this.height = height;
    }

    public void Initialize(float chipRequiredHeight)
    {
        fibers = new Fiber[rings,sectors];
        for (int ring = 0; ring < rings; ring++)
        {
            float radius = (float)(ring + 1) / rings;
            for (int sector = 0; sector < sectors; sector++)
            {
                fibers[ring, sector] = new Fiber(chipRequiredHeight);
                float angle = 2 * Mathf.PI * (float)sector / sectors;
                fibers[ring, sector].X = radius * Mathf.Cos(angle);
                fibers[ring, sector].Z = radius * Mathf.Sin(angle);
            }
        }
    }
}
