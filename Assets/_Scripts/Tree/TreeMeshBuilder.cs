using System;
using System.Collections.Generic;
using UnityEngine;

public static class TreeMeshBuilder
{
    [Serializable]
    public struct BarkUVParameters
    {
        public float barkTileSize;
        public float uOffset;
        public BarkUVParameters(float barkTileSize, float uOffset)
        {
            this.barkTileSize = barkTileSize;
            this.uOffset = uOffset;
        }
    }

    public static Mesh BuildMesh(FiberData fiberData, BarkUVParameters barkUVParameters, float cutWidth)
    {
        Mesh mesh = new();
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        List<Vector3> vertices = new();
        List<Vector3> normals = new();
        List<int> trisCaps = new(), trisBark = new(), trisInnerWood = new(), trisCutMarks = new();
        List<Vector2> uvs = new();

        CalculateSeams(fiberData);

        BuildCaps(fiberData, vertices, trisCaps, normals, uvs);
        BuildSides(fiberData, vertices, trisBark, normals, uvs, barkUVParameters);
        BuildInside(fiberData, vertices, trisInnerWood, normals, uvs);
        BuildCutMarks(fiberData, vertices, trisCutMarks, normals, uvs, cutWidth);

        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        
        mesh.subMeshCount = 4;
        mesh.SetTriangles(trisCaps, 0);
        mesh.SetTriangles(trisBark, 1);
        mesh.SetTriangles(trisInnerWood, 2);
        mesh.SetTriangles(trisCutMarks, 3);
        

        mesh.RecalculateBounds();
        mesh.RecalculateTangents();

        return mesh;
    }

    // Returns the next vertex index
    private static int BuildCaps(FiberData fiberData, List<Vector3> vertices, List<int> triangles, List<Vector3> normals, List<Vector2> uvs)
    {
        int v = vertices.Count;
        float[] heights = { -fiberData.height / 2, fiberData.height / 2 };
        for (int h = 0; h < heights.Length; h++)
        {
            float height = heights[h];
            for (int ring = 0; ring < fiberData.rings; ring++)
                for (int sector = 0; sector < fiberData.sectors; sector++)
                {
                    vertices.Add(GetPosition(fiberData, ring, sector, height));
                    normals.Add(h == 0 ? Vector3.down : Vector3.up);
                    uvs.Add(GetInnerUV(fiberData, ring, sector));
                }
            vertices.Add(new Vector3(0, height, 0)); // center point
            normals.Add(h == 0 ? Vector3.down : Vector3.up);
            uvs.Add(new Vector2(0.5f, 0.5f));
        }

        for (int h = 0; h < heights.Length; h++)
        {
            for (int ring = 0; ring < fiberData.rings - 1; ring++)
            {
                for (int sector = 0; sector < fiberData.sectors; sector++)
                {
                    int nextSector = (sector + 1) % fiberData.sectors;
                    int v0 = v + ring * fiberData.sectors + sector;
                    int v1 = v + (ring + 1) * fiberData.sectors + sector;
                    int v2 = v + (ring + 1) * fiberData.sectors + nextSector;
                    int v3 = v + ring * fiberData.sectors + nextSector;

                    if (h == 0)
                    {
                        AddTriangle(triangles, v0, v1, v2);
                        AddTriangle(triangles, v0, v2, v3);
                    }
                    else
                    {
                        AddTriangle(triangles, v2, v1, v0);
                        AddTriangle(triangles, v3, v2, v0);
                    }
                }
            }
            // Center triangles
            int centerVertexIndex = v + fiberData.rings * fiberData.sectors;
            for (int sector = 0; sector < fiberData.sectors; sector++)
            {
                int nextSector = (sector + 1) % fiberData.sectors;
                if (h == 0)
                    AddTriangle(triangles, centerVertexIndex, v + sector, v + nextSector);
                else
                    AddTriangle(triangles, centerVertexIndex, v + nextSector, v + sector);
            }

            v += fiberData.rings * fiberData.sectors + 1;
        }
        return v;
    }

    // Returns the next vertex index
    private static int BuildSides(FiberData fiberData, List<Vector3> vertices, List<int> triangles, List<Vector3> normals, List<Vector2> uvs, BarkUVParameters barkUVParameters)
    {
        float circumference = 2f * Mathf.PI * fiberData.radius;
        int numberOfRepeats = Mathf.Max(1, Mathf.RoundToInt(circumference / barkUVParameters.barkTileSize));
        float tileWorldSize = circumference / numberOfRepeats;
        Vector2 BarkUV(int sector, float y)
        {
            float u = (float)sector / fiberData.sectors * numberOfRepeats + barkUVParameters.uOffset;
            float v = (y + fiberData.height / 2f) / tileWorldSize;
            return new Vector2(u, v);
        }


        int v = vertices.Count;
        float[] heights = { -fiberData.height / 2, fiberData.height / 2 };
        // Add the outer rings
        for (int h = 0; h < heights.Length; h++)
        {
            float height = heights[h];
            for (int sector = 0; sector <= fiberData.sectors; sector++)
            {
                int s = sector % fiberData.sectors;
                vertices.Add(GetPosition(fiberData, fiberData.rings - 1, s, height));
                uvs.Add(BarkUV(sector, height));
                normals.Add(BarkNormal(fiberData.fibers[fiberData.rings - 1, s]));
            }
        }
        
        int downStart = v;
        int upStart = v + fiberData.sectors + 1;
        v = vertices.Count;
        for (int sector = 0; sector < fiberData.sectors; sector++)
        {
            int nextSector = sector + 1;
            int s = sector % fiberData.sectors;
            int nextS = nextSector % fiberData.sectors;
            int v0 = downStart + sector;
            int v1 = downStart + nextSector;
            int v2 = upStart + nextSector;
            int v3 = upStart + sector;

            FiberData.Fiber fiber0 = fiberData.fibers[fiberData.rings - 1, s];
            FiberData.Fiber fiber1 = fiberData.fibers[fiberData.rings - 1, nextS];

            if (!fiber0.IsOpen() && !fiber1.IsOpen())
            {
                AddTriangle(triangles, v2, v1, v0);
                AddTriangle(triangles, v3, v2, v0);
                continue;
            }
            // 4 vertices defining the cut area
            //  v3 v2
            //  c2 c3
            //  c0 c1
            //  v0 v1
            Vector3[] cuts = new Vector3[4];
            cuts[0] = GetPosition(fiberData, fiber0, fiber0.LowOrSeam());
            cuts[1] = GetPosition(fiberData, fiber1, fiber1.LowOrSeam());
            cuts[2] = GetPosition(fiberData, fiber0, fiber0.HighOrSeam());
            cuts[3] = GetPosition(fiberData, fiber1, fiber1.HighOrSeam());

            for (int i = 0; i < 4; i++)
            {
                bool left = (i&1) == 0;
                vertices.Add(cuts[i]);
                uvs.Add(BarkUV(left ? sector : nextSector, cuts[i].y));
                normals.Add(BarkNormal(left ? fiber0 : fiber1));
            }
            // Bottom quad
            AddTriangle(triangles, v + 1, v1, v0);
            AddTriangle(triangles, v + 0, v + 1, v0);
            // Top quad
            AddTriangle(triangles, v2, v + 3, v + 2);
            AddTriangle(triangles, v3, v2, v + 2);
            v += 4;
        }

        return vertices.Count;
    }

    private static Vector3 BarkNormal(FiberData.Fiber f) => new Vector3(f.X, 0f, f.Z).normalized;

    // Returns the next vertex index
    private static int BuildInside(FiberData fiberData, List<Vector3> vertices, List<int> triangles, List<Vector3> normals, List<Vector2> uvs)
    {
        Vector3 CalculateNormal(Vector3[] points, int index0, int index1, int index2, bool reverse)
        {
            Vector3 v0 = points[index0];
            Vector3 v1 = points[index1];
            Vector3 v2 = points[index2];
            return Vector3.Cross(v1 - v0, v2 - v0).normalized * (reverse ? -1f : 1f);
        }
        void AddTriangleFull(Vector3 v0, Vector3 v1, Vector3 v2, FiberData.Fiber f0, FiberData.Fiber f1, FiberData.Fiber f2)
        {
            int startIndex = vertices.Count;
            Vector3 normal = Vector3.Cross(v1 - v0, v2 - v0).normalized;
            vertices.Add(v0);
            vertices.Add(v1);
            vertices.Add(v2);
            normals.Add(normal);
            normals.Add(normal);
            normals.Add(normal);
            uvs.Add(GetInnerUV(fiberData, f0));
            uvs.Add(GetInnerUV(fiberData, f1));
            uvs.Add(GetInnerUV(fiberData, f2));
            AddTriangle(triangles, startIndex, startIndex + 1, startIndex + 2);
        }
        int Wrap(int i, int length) => (i % length + length) % length;
        // Fibers length should match vertices length
        void AddTriangleFullIndices(FiberData.Fiber[] fibers, Vector3[] points, int index0, int index1, int index2, bool reverse)
        {
            index0 = Wrap(index0, points.Length);
            index1 = Wrap(index1, points.Length);
            index2 = Wrap(index2, points.Length);

            if (reverse)
            {
                int tmp = index0;
                index0 = index2;
                index2 = tmp;
            }

            AddTriangleFull(points[index0], points[index1], points[index2], fibers[index0], fibers[index1], fibers[index2]);
        }

        FiberData.Fiber[] corners = new FiberData.Fiber[4];
        Vector3[][] cuts = new Vector3[2][];

        for (int ring = 0; ring < fiberData.rings - 1; ring++)
        {
            for (int sector = 0; sector < fiberData.sectors; sector++)
            {
                int nextSector = sector + 1;
                int s = sector % fiberData.sectors;
                int nextS = nextSector % fiberData.sectors;
                int nextRing = ring + 1;

                
                corners[0] = fiberData.fibers[ring, s];
                corners[1] = fiberData.fibers[nextRing, s];
                corners[2] = fiberData.fibers[nextRing, nextS];
                corners[3] = fiberData.fibers[ring, nextS];

                int openCorners = 0;
                int openCornerIndex = -1, solidCornerIndex = -1;
                bool adjecentOpen = false;
                for (int i = 0; i < 4; i++)
                {
                    if (corners[i].IsOpen())
                    {
                        openCorners++;
                        openCornerIndex = i;
                        if (corners[(i + 1) % 4].IsOpen())
                            adjecentOpen = true;
                    }
                    else
                        solidCornerIndex = i;
                }

                if (openCorners == 0)
                    continue;

                // bottom area
                //  f1 f2
                //  c1 c2
                //  c0 c3
                //  f0 f3
                cuts[0] = new Vector3[4];
                for (int i = 0; i < 4; i++)
                    cuts[0][i] = GetPosition(fiberData, corners[i], corners[i].LowOrSeam());

                // top area
                //  f1 f2
                //  c6 c7
                //  c5 c8
                //  f0 f3

                cuts[1] = new Vector3[4];
                for (int i = 0; i < 4; i++)
                    cuts[1][i] = GetPosition(fiberData, corners[i], corners[i].HighOrSeam());

                for (int side = 0; side < 2; side++)
                {
                    if (openCorners == 1)
                    {
                        int i = openCornerIndex;
                        AddTriangleFullIndices(corners, cuts[side], i-1, i, i+1, side == 0);
                    }
                    else if (openCorners == 2 && !adjecentOpen)
                    {
                        int i = openCornerIndex;
                        AddTriangleFullIndices(corners, cuts[side], i, i+1, i+2, side == 0);
                        AddTriangleFullIndices(corners, cuts[side], i+2, i+3, i, side == 0);
                    }
                    else if (openCorners == 3)
                    {
                        int j = solidCornerIndex;
                        AddTriangleFullIndices(corners, cuts[side], j+1, j+2, j+3, side == 0);
                        AddTriangleFullIndices(corners, cuts[side], j+3, j, j+1, side == 0);
                    }
                    else // 2 adjecent open or 4 total open
                    {
                        // Calculate the flatter pair of triangles
                        Vector3 normalA1 = CalculateNormal(cuts[side], 0, 1, 2, side == 0);
                        Vector3 normalA2 = CalculateNormal(cuts[side], 2, 3, 0, side == 0);
                        Vector3 normalB1 = CalculateNormal(cuts[side], 1, 2, 3, side == 0);
                        Vector3 normalB2 = CalculateNormal(cuts[side], 3, 0, 1, side == 0);
                        float dot1 = Vector3.Dot(normalA1, normalA2);
                        float dot2 = Vector3.Dot(normalB1, normalB2);
                        if (Math.Abs(dot1 - 1) < Math.Abs(dot2 - 1))
                        {
                            AddTriangleFullIndices(corners, cuts[side], 0, 1, 2, side == 0);
                            AddTriangleFullIndices(corners, cuts[side], 2, 3, 0, side == 0);
                        }
                        else
                        {
                            AddTriangleFullIndices(corners, cuts[side], 1, 2, 3, side == 0);
                            AddTriangleFullIndices(corners, cuts[side], 3, 0, 1, side == 0);
                        }
                    }

                }
            }
        }

        return vertices.Count;
    }

    private static int BuildCutMarks(FiberData fiberData, List<Vector3> vertices, List<int> triangles, List<Vector3> normals, List<Vector2> uvs, float cutWidth)
    {
        void AddCutSegment(FiberData.Fiber f0, FiberData.Fiber f1,
               float y0, float y1, float w0, float w1)
        {
            int v = vertices.Count;
            float r = fiberData.radius + 0.002f;
            Vector3 p0 = new Vector3(f0.X * r, y0, f0.Z * r);
            Vector3 p1 = new Vector3(f1.X * r, y1, f1.Z * r);

            vertices.Add(p0 + Vector3.down * w0);   // v     bottom left
            vertices.Add(p1 + Vector3.down * w1);   // v + 1 bottom right
            vertices.Add(p1 + Vector3.up * w1);     // v + 2 top right
            vertices.Add(p0 + Vector3.up * w0);     // v + 3 top left

            normals.Add(BarkNormal(f0)); normals.Add(BarkNormal(f1));
            normals.Add(BarkNormal(f1)); normals.Add(BarkNormal(f0));
            uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(1, 0));
            uvs.Add(new Vector2(1, 1)); uvs.Add(new Vector2(0, 1));

            AddTriangle(triangles, v + 2, v + 1, v);
            AddTriangle(triangles, v + 3, v + 2, v);
        }

        for (int sector = 0; sector < fiberData.sectors; sector++)
        {
            FiberData.Fiber f0 = fiberData.fibers[fiberData.rings - 1, sector];
            FiberData.Fiber f1 = fiberData.fibers[fiberData.rings - 1, (sector + 1) % fiberData.sectors];
            foreach (FiberData.CutMark cutMark in f0.cutMarks)
            {
                int connectedMark = f1.cutMarks.FindIndex(m => m.cutId == cutMark.cutId);
                if (connectedMark >= 0)
                    AddCutSegment(f0, f1, cutMark.height, f1.cutMarks[connectedMark].height, cutWidth, cutWidth);
            }
        }
        return vertices.Count;
    }



    private static void CalculateSeams(FiberData fiberData)
    {
        for (int ring = 0; ring < fiberData.rings; ring++)
        {
            for (int sector = 0; sector < fiberData.sectors; sector++)
            {
                FiberData.Fiber fiber = fiberData.fibers[ring, sector];
                if (fiber.IsOpen())
                    continue;
                int nextSector = (sector + 1) % fiberData.sectors;
                int prevSector = (sector - 1 + fiberData.sectors) % fiberData.sectors;
                int nextRing = ring + 1;
                int prevRing = ring - 1;
                int openCount = 0;
                float total = 0;
                if (fiberData.fibers[ring, nextSector].IsOpen()) {
                    total += fiberData.fibers[ring, nextSector].low + fiberData.fibers[ring, nextSector].high;
                    openCount += 2;
                }
                if (fiberData.fibers[ring, prevSector].IsOpen()) {
                    total += fiberData.fibers[ring, prevSector].low + fiberData.fibers[ring, prevSector].high;
                    openCount += 2;
                }
                if (prevRing >= 0 && fiberData.fibers[prevRing, sector].IsOpen()) {
                    total += fiberData.fibers[prevRing, sector].low + fiberData.fibers[prevRing, sector].high;
                    openCount += 2;
                }
                if (nextRing < fiberData.rings && fiberData.fibers[nextRing, sector].IsOpen()) {
                    total += fiberData.fibers[nextRing, sector].low + fiberData.fibers[nextRing, sector].high;
                    openCount += 2;
                }
                if (openCount > 0)
                    fiber.seam = total / openCount;
            }
        }
    }

    private static void AddTriangle(List<int> triangles, int v0, int v1, int v2)
    {
        triangles.Add(v0);
        triangles.Add(v1);
        triangles.Add(v2);
    }

    private static Vector3 GetPosition(FiberData fiberData, int ring, int sector, float height = 0)
    {
        FiberData.Fiber fiber = fiberData.fibers[ring, sector];
        return new Vector3(fiber.X * fiberData.radius, height, fiber.Z * fiberData.radius);
    }
    
    private static Vector3 GetPosition(FiberData fiberData, FiberData.Fiber fiber, float height = 0)
    {
        return new Vector3(fiber.X * fiberData.radius, height, fiber.Z * fiberData.radius);
    }

    private static Vector2 GetInnerUV(FiberData fiberData, int ring, int sector)
    {
        return fiberData.fibers[ring, sector].XZ * 0.5f + Vector2.one * 0.5f;
    }
    private static Vector2 GetInnerUV(FiberData fiberData, FiberData.Fiber fiber)
    {
        return fiber.XZ * 0.5f + Vector2.one * 0.5f;
    }
}
