using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

public class Trunk : MonoBehaviour
{
    [SerializeField] private int rings = 10;
    [SerializeField] private int sectors = 20;
    [SerializeField] private float height = 3;
    [SerializeField] private float radius = 1;

    [Tooltip("Single plain mesh used for checking hits with the tree fibers.")]
    [SerializeField] GameObject axeHitArea;

    private FiberData fiberData;
    private int[] axeTriangles;
    private Vector3[] localAxeVertices, trunkAxeVertices;

    private void Awake()
    {
        fiberData = new FiberData(rings, sectors);
        fiberData.Initialize();

        Mesh hitAreaMesh = axeHitArea.GetComponent<MeshFilter>().sharedMesh;
        localAxeVertices = hitAreaMesh.vertices;
        trunkAxeVertices = new Vector3[localAxeVertices.Length];
        axeTriangles = hitAreaMesh.triangles;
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
            trunkAxeVertices[i].x /= radius;
            trunkAxeVertices[i].z /= radius;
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
                intersectionValue = y / height + 0.5f;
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
                Vector3 position = new Vector3(fiberData.fibers[ring, sector].x, 0, fiberData.fibers[ring, sector].z);
                Vector3 worldPosition = position * radius + transform.position;
                Vector3 offset = Vector3.up * height / 2.0f;
                Vector3 top = worldPosition + offset;
                Vector3 bottom = worldPosition - offset;

                bool intersects = CheckIntersection(position.x, position.z, out float intersectionValue);
                if (intersects)
                {
                    Gizmos.color = Color.red;
                    Gizmos.DrawLine(bottom + Vector3.up * height * intersectionValue, top);
                    Gizmos.color = Color.blue;
                    Gizmos.DrawLine(bottom, bottom + Vector3.up * height * intersectionValue);
                }
                else
                {
                    Gizmos.color = Color.white;
                    Gizmos.DrawLine(top, bottom);
                }

            }
        }
    }
}
