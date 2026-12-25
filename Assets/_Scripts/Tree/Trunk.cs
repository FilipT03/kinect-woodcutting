using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

public class Trunk : MonoBehaviour
{
    [Header("Trunk parameters")]
    [SerializeField] private int rings = 10;
    [SerializeField] private int sectors = 20;
    [SerializeField] private float height = 3;
    [SerializeField] private float radius = 1;
    [SerializeField] private float chipRequiredHeight = 0.5f;

    [Header("References")]
    [Tooltip("Single plain mesh used for checking hits with the tree fibers.")]
    [SerializeField] private GameObject axeHitArea;
    [SerializeField] private MeshFilter trunkMeshFilter;
    [SerializeField] private MeshRenderer trunkMeshRenderer;
    [SerializeField] private Material caps, bark, innerWood, cutMarks;

    [Header("Mesh generation parameters")]
    [SerializeField] private TreeMeshBuilder.BarkUVParameters barkUVParameters = new TreeMeshBuilder.BarkUVParameters(0.5f, 0);
    [SerializeField] private float cutMarkWidth = 0.05f;

    private FiberData fiberData;
    private int[] axeTriangles;
    private Vector3[] localAxeVertices, trunkAxeVertices;

    private enum CutResult { NoCut, FirstCut, CompleteCut, ExtendedHole}

    private void OnValidate()
    {
        BuildTrunkMesh();
    }

    private void Awake()
    {
        fiberData = new FiberData(rings, sectors, radius, height);
        fiberData.Initialize(chipRequiredHeight);

        Mesh hitAreaMesh = axeHitArea.GetComponent<MeshFilter>().sharedMesh;
        localAxeVertices = hitAreaMesh.vertices;
        trunkAxeVertices = new Vector3[localAxeVertices.Length];
        axeTriangles = hitAreaMesh.triangles;

        BuildTrunkMesh();
    }

    public void BuildTrunkMesh()
    {
        Mesh mesh = TreeMeshBuilder.BuildMesh(fiberData, barkUVParameters, cutMarkWidth);
        mesh.name = "TrunkMesh";
        trunkMeshFilter.sharedMesh = mesh;
        trunkMeshRenderer.materials = new Material[] { caps, bark, innerWood, cutMarks };
    }

    public void Cut()
    {
        TransformAxeAreaVertices(axeHitArea.transform);
        GUID cutId = GUID.Generate();
        for (int ring = 0; ring < rings; ring++)
        {
            for (int sector = 0; sector < sectors; sector++)
            {
                FiberData.Fiber fiber = fiberData.fibers[ring, sector];
                bool intersects = CheckIntersection(fiber.X, fiber.Z, out float intersectionValue);
                if (intersects && intersectionValue > 0f && intersectionValue < 1f)
                {
                    CutResult result = CutFiber(fiber, intersectionValue, cutId);
                }
            }
        }
        BuildTrunkMesh();
    }

    private CutResult CutFiber(FiberData.Fiber fiber, float intersectionValue, GUID cutId)
    {
        CutResult result = CutResult.NoCut;
        float cutHeight = Mathf.Lerp(-height / 2, height / 2, intersectionValue);
        fiber.AddCutMark(cutHeight, cutId, out _);
        //if (fiber.IsUncut())
        //{
        //    fiber.low = cutHeight;
        //    result = CutResult.FirstCut;
        //}
        //else if (fiber.HasOneCut())
        //{
        //    fiber.high = Mathf.Max(fiber.low, cutHeight);
        //    fiber.low = Mathf.Min(fiber.low, cutHeight);
        //    result = CutResult.CompleteCut;
        //}
        //else
        //{
        //    result = CutResult.ExtendedHole;
        //    if (cutHeight < fiber.low)
        //        fiber.low = cutHeight;
        //    else if (cutHeight > fiber.high)
        //        fiber.high = cutHeight;
        //    else
        //        result = CutResult.NoCut; // Cut inside the existing hole
        //}
        return result;
    }

    private void TransformAxeAreaVertices(Transform areaTransform)
    {
        // axe area space into world
        areaTransform.TransformPoints(localAxeVertices, trunkAxeVertices);
        // world into trunk space
        transform.InverseTransformPoints(trunkAxeVertices);
        for (int i = 0; i < trunkAxeVertices.Length; i++)
        {
            // Fibers use [0,1] values
            trunkAxeVertices[i].x /= fiberData.radius;
            trunkAxeVertices[i].z /= fiberData.radius;
        }
    }

    private bool CheckIntersection(float x, float z, out float intersectionValue)
    {
        for (int i = 0; i < axeTriangles.Length; i += 3)
        {
            bool intersects = FiberHitsTriangle(
                x, z,
                trunkAxeVertices[axeTriangles[i]],
                trunkAxeVertices[axeTriangles[i + 1]], 
                trunkAxeVertices[axeTriangles[i + 2]], 
                out float y
            );
            if (intersects)
            {
                intersectionValue = y / fiberData.height + 0.5f;
                return true;
            }
        }
        intersectionValue = 0.0f;
        return false;
    }

    private static bool FiberHitsTriangle(float x, float z, Vector3 a, Vector3 b, Vector3 c, out float y)
    {
        // 2D variation of Möller–Trumbore algorithm
        y = 0f;
        float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
        if (Mathf.Abs(d) < 1e-8f) return false; // projection has no area
        float wa = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / d;
        float wb = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / d;
        float wc = 1f - wa - wb;
        if (wa < 0f || wb < 0f || wc < 0f) return false; // outside of the triangle

        // y value of the hit
        y = wa * a.y + wb * b.y + wc * c.y;

        return true;
    }

    private void OnDrawGizmos()
    {
        if (!Application.isPlaying) return;
        Gizmos.color = Color.white;
        TransformAxeAreaVertices(axeHitArea.transform);
        for (int ring = 0; ring < rings; ring++)
        {
            for (int sector = 0; sector < sectors; sector++)
            {
                Vector3 position = new Vector3(fiberData.fibers[ring, sector].X, 0, fiberData.fibers[ring, sector].Z);
                Vector3 worldPosition = position * fiberData.radius + transform.position;
                Vector3 offset = Vector3.up * fiberData.height / 2.0f;
                Vector3 top = worldPosition + offset;
                Vector3 bottom = worldPosition - offset;

                FiberData.Fiber fiber = fiberData.fibers[ring, sector];
                Gizmos.color = Color.white;
                bool intersects = CheckIntersection(position.x, position.z, out float intersectionValue);
                if (fiber.IsOpen())
                {
                    Vector3 low = bottom + Vector3.up * (fiberData.height / 2f + fiber.low);
                    Vector3 high = bottom + Vector3.up * (fiberData.height / 2f + fiber.high);
                    Gizmos.DrawLine(bottom, low);
                    Gizmos.DrawLine(high, top);
                    Gizmos.color = Color.red;
                    Gizmos.DrawLine(low, high);
                }
                else if (intersects && intersectionValue > 0f && intersectionValue < 1f)
                {
                    Gizmos.color = Color.red;
                    Gizmos.DrawLine(bottom + Vector3.up * fiberData.height * intersectionValue, top);
                    Gizmos.color = Color.blue;
                    Gizmos.DrawLine(bottom, bottom + Vector3.up * fiberData.height * intersectionValue);
                }
                else
                    Gizmos.DrawLine(bottom, top);

            }
        }
    }
}
