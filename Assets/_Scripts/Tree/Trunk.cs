using System;
using System.Collections.Generic;
using UnityEngine;
using TemplateScripts;


#if UNITY_EDITOR
using UnityEditor;
#endif

public class Trunk : MonoBehaviour
{
    [Header("Trunk parameters")]
    [SerializeField] private int rings = 10;
    [SerializeField] private int sectors = 20;
    [SerializeField] private float height = 3;
    [SerializeField] private float radius = 1;
    [SerializeField] private float chipRequiredHeight = 0.5f;
    [Tunable(0.1f)] public float hardness = 1f;
    [SerializeField] private bool moveUpByHeight = true;
    [SerializeField] private FallCalculation.FallParameters fallParameters = new() { requiredOpenPercentage = 0.8f };
    public bool interactable = true;
    

    [Header("References")]
    [SerializeField] private MeshFilter trunkMeshFilter;
    [SerializeField] private MeshRenderer trunkMeshRenderer;
    [SerializeField] private Material caps, bark, innerWood, cutMarks;

    [Header("Mesh generation parameters")]
    [SerializeField] private TreeMeshBuilder.BarkUVParameters barkUVParameters = new TreeMeshBuilder.BarkUVParameters(0.5f, 0);
    [SerializeField] private float cutMarkWidth = 0.05f;

    public float Radius => radius;

    private GameObject axeHitArea;
    private FiberData fiberData;
    private Mesh trunkMesh;
    private int[] axeTriangles;
    private Vector3[] localAxeVertices, trunkAxeVertices;
    private int hitCount = 0;

    private void OnValidate()
    {
#if UNITY_EDITOR
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        if (!gameObject.scene.IsValid() || !gameObject.scene.isLoaded)
            return;
#endif
        if (fiberData == null || !fiberData.initialized)
            return;
        BuildTrunkMesh();
    }

    private void Awake()
    {
        fiberData = new FiberData(rings, sectors, radius, height);
        fiberData.Initialize(chipRequiredHeight);

        if (moveUpByHeight)
            transform.position += Vector3.up * height / 2f;

        trunkMesh = new Mesh();
        trunkMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        trunkMesh.name = "TrunkMesh";
        trunkMeshFilter.sharedMesh = trunkMesh;
        trunkMeshRenderer.materials = new Material[] { caps, bark, innerWood, cutMarks };
        BuildTrunkMesh();

    }
    
    public void SetAxe(GameObject hitArea)
    {
        axeHitArea = hitArea;
        Mesh mesh = hitArea.GetComponent<MeshFilter>().sharedMesh;
        localAxeVertices = mesh.vertices;
        trunkAxeVertices = new Vector3[localAxeVertices.Length];
        axeTriangles = mesh.triangles;
    }


    public void BuildTrunkMesh()
    {
        TreeMeshBuilder.BuildMesh(trunkMesh, fiberData, barkUVParameters, cutMarkWidth, TreeMeshBuilder.TreePart.Whole);
    }

    public bool FindFirstContact(Pose previous, Pose current, Vector3[] edge, out float firstT)
    {
        if (!interactable)
        {
            firstT = 2;
            return false;
        }
        firstT = float.MaxValue;
        for (int i = 0; i < edge.Length - 1; i++)
        {
            Vector3 p0 = transform.InverseTransformPoint(AxeSwing.ApplyPose(previous, edge[i]));
            Vector3 p1 = transform.InverseTransformPoint(AxeSwing.ApplyPose(previous, edge[i + 1]));
            Vector3 c0 = transform.InverseTransformPoint(AxeSwing.ApplyPose(current, edge[i]));
            Vector3 c1 = transform.InverseTransformPoint(AxeSwing.ApplyPose(current, edge[i + 1]));
            TestSweep(p0, p1, c1, new Vector3(0, 0, 1), ref firstT);
            TestSweep(p0, c1, c0, new Vector3(0, 1, 1), ref firstT);
        }
        return firstT <= 1f;
    }

    private void TestSweep(Vector3 v0, Vector3 v1, Vector3 v2, Vector3 times, ref float firstT)
    {
        foreach (FiberData.Fiber fiber in fiberData.fibers)
            TestSweepFiber(v0, v1, v2, times, ref firstT, fiber);
        TestSweepFiber(v0, v1, v2, times, ref firstT, fiberData.centerFiber);
    }
    private void TestSweepFiber(Vector3 v0, Vector3 v1, Vector3 v2, Vector3 times, ref float firstT, FiberData.Fiber fiber)
    {
        if (!MathUtil.FiberHitsTriangle(fiber.X * radius, fiber.Z * radius, v0, v1, v2, out float y, out Vector3 weight))
            return;
        if (Mathf.Abs(y) > height / 2f)
            return;
        if (fiber.IsOpen() && y > fiber.low && y < fiber.high)
            return;
        firstT = Mathf.Min(firstT, Vector3.Dot(weight, times));
    }

    public bool IsInsideWood(Vector3 worldPoint)
    {
        if (!interactable)
            return false;

        Vector3 p = transform.InverseTransformPoint(worldPoint);
        float distance = new Vector2(p.x, p.z).magnitude / radius;
        if (distance >= 1f || Mathf.Abs(p.y) > height / 2f) 
            return false;

        int ring = Mathf.RoundToInt(distance * rings) - 1;
        FiberData.Fiber fiber;
        if (ring < 0)
            fiber = fiberData.centerFiber;
        else
        {
            int sector = Mathf.RoundToInt(Mathf.Atan2(p.z, p.x) / (2f * Mathf.PI) * sectors);
            sector = (sector % sectors + sectors) % sectors;
            fiber = fiberData.fibers[ring, sector];
        }
        return !(fiber.IsOpen() && p.y > fiber.low && p.y < fiber.high);
    }

    public void Cut(Vector3 cutDirection)
    {
        if (!interactable)
            return;

        TransformAxeAreaVertices(axeHitArea.transform);
        for (int ring = 0; ring < rings; ring++)
        {
            for (int sector = 0; sector < sectors; sector++)
            {
                FiberData.Fiber fiber = fiberData.fibers[ring, sector];
                TryCutFiber(fiber);
            }
        }
        FiberData.Fiber centerFiber = fiberData.centerFiber;
        TryCutFiber(centerFiber);

        hitCount++;
        Vector3 localHitDirection = transform.InverseTransformDirection(cutDirection);
        Vector2 lastHit = new(localHitDirection.x, localHitDirection.z);

        if (FallCalculation.CheckForFall(fiberData, lastHit, fallParameters, out FallCalculation.FallResult? fallResult))
            Fall(fallResult.Value.direction.normalized);
        else
            BuildTrunkMesh();
    }

    private void Fall(Vector2 direction)
    {
        interactable = false;
        Vector2 hinge = FallCalculation.CalculateHinge(fiberData);
        float split = fiberData.SeparateClosedFibers(0.015f);

        // Finding the furthest fiber towards the fall direction and calculating close angle from it
        int sector = Mathf.RoundToInt(Mathf.Atan2(direction.y, direction.x) / (2f * Mathf.PI) * sectors);
        FiberData.Fiber front = fiberData.fibers[rings - 1, (sector % sectors + sectors) % sectors];
        float distance = radius * (1f - Vector2.Dot(hinge, direction));
        float closeAngle = Mathf.Atan2(front.high - front.low, distance) * Mathf.Rad2Deg;

        GameObject log = new("Log");
        log.transform.SetPositionAndRotation(transform.position, transform.rotation);
        Mesh logMesh = new() { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        log.AddComponent<MeshFilter>().sharedMesh = logMesh;
        log.AddComponent<MeshRenderer>().sharedMaterials = trunkMeshRenderer.sharedMaterials;

        TreeMeshBuilder.BuildMesh(logMesh, fiberData, barkUVParameters, cutMarkWidth, TreeMeshBuilder.TreePart.Log);
        TreeMeshBuilder.BuildMesh(trunkMesh, fiberData, barkUVParameters, cutMarkWidth, TreeMeshBuilder.TreePart.Stump);

        log.AddComponent<FallingLog>().Begin(
            transform.TransformPoint(hinge.x * radius, split, hinge.y * radius),
            transform.TransformPoint(front.X * radius, front.low, front.Z * radius),
            transform.TransformDirection(new Vector3(direction.x, 0f, direction.y)),
            closeAngle, transform.TransformPoint(0f, -height / 2f, 0f).y, height, radius);
    }

    private void TryCutFiber(FiberData.Fiber fiber)
    {
        bool intersects = CheckIntersection(fiber.X, fiber.Z, out float intersectionValue);
        if (intersects && intersectionValue > 0f && intersectionValue < 1f)
        {
            CutFiber(fiber, intersectionValue, hitCount);
        }
    }

    private void CutFiber(FiberData.Fiber fiber, float intersectionValue, int cutId)
    {
        float cutHeight = Mathf.Lerp(-height / 2, height / 2, intersectionValue);
        fiber.AddCutMark(cutHeight, cutId, out _);
    }

    public bool TryGetCutHeight(Vector3 worldSide, out float worldHeight)
    {
        Vector3 side = transform.InverseTransformDirection(worldSide);
        float holeTotal = 0f, holeWeight = 0f;
        float markTotal = 0f;
        int markCount = 0;

        foreach (FiberData.Fiber fiber in fiberData.fibers)
        {
            if (fiber.X * side.x + fiber.Z * side.z < 0.2f) continue;

            if (fiber.IsOpen())
            {
                float opening = fiber.high - fiber.low;
                holeTotal += (fiber.low + fiber.high) / 2f * opening;
                holeWeight += opening;
            }
            foreach (FiberData.CutMark mark in fiber.cutMarks)
            {
                markTotal += mark.height;
                markCount++;
            }
        }

        float height = 0f;
        if (holeWeight > 0f) height = holeTotal / holeWeight;
        else if (markCount > 0) height = markTotal / markCount;

        worldHeight = transform.TransformPoint(0f, height, 0f).y;
        return holeWeight > 0f || markCount > 0;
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
            bool intersects = MathUtil.FiberHitsTriangle(
                x, z,
                trunkAxeVertices[axeTriangles[i]],
                trunkAxeVertices[axeTriangles[i + 1]], 
                trunkAxeVertices[axeTriangles[i + 2]], 
                out float y, out _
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



    private void OnDrawGizmos()
    {
        if (!Application.isPlaying) return;
        if (axeHitArea == null) return;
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
