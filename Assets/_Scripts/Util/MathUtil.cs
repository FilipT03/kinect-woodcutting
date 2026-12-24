using UnityEngine;

public class MathUtil : MonoBehaviour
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

    public static bool LineIntersectsTriangleOD(Vector3 origin, Vector3 direction, Triangle triangle, out Vector3 intersection, out float intersectionValue)
        => LineIntersectsTriangleOD(origin, direction, triangle.v0, triangle.v1, triangle.v2, out intersection, out intersectionValue);

    public static bool LineIntersectsTriangleSE(
        Vector3 start,
        Vector3 end,
        Vector3 v0,
        Vector3 v1,
        Vector3 v2,
        out Vector3 intersection,
        out float intersectionValue)
    {
        Vector3 direction = end - start;
        return LineIntersectsTriangleOD(start, direction, v0, v1, v2, out intersection, out intersectionValue);
    }

    public static bool LineIntersectsTriangleOD(
        Vector3 origin,
        Vector3 direction,
        Vector3 v0,
        Vector3 v1,
        Vector3 v2,
        out Vector3 intersection,
        out float intersectionValue)
    {
        intersection = Vector3.zero;
        intersectionValue = 0;

        const float EPSILON = 0.000001f;

        Vector3 edge1 = v1 - v0;
        Vector3 edge2 = v2 - v0;

        Vector3 h = Vector3.Cross(direction, edge2);
        float a = Vector3.Dot(edge1, h);

        if (Mathf.Abs(a) < EPSILON)
            return false;

        float f = 1.0f / a;

        Vector3 s = origin - v0;
        float u = f * Vector3.Dot(s, h);

        if (u < 0 || u > 1)
            return false;

        Vector3 q = Vector3.Cross(s, edge1);
        float v = f * Vector3.Dot(direction, q);

        if (v < 0 || u + v > 1)
            return false;

        float t = f * Vector3.Dot(edge2, q);

        if (t < 0 || t > 1)
            return false;

        intersection = origin + direction * t;
        intersectionValue = t;

        return true;
    }
}
