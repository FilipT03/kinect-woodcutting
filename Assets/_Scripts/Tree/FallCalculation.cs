using System;
using UnityEngine;
using static FiberData;

public static class FallCalculation
{
    [Serializable]
    public struct FallParameters
    {
        public float requiredOpenPercentage;
    }

    public struct FallResult
    {
        public Vector2 direction;
    }

    public static bool CheckForFall(FiberData fiberData, Vector2 lastHit, FallParameters fallParameters, out FallResult? fallResult)
    {
        fallResult = null;
        float maxEffectiveHeight = fiberData.radius * 1.5f;

        float openPercentage = CalculateOpenArea(fiberData) / Mathf.PI;
        if (openPercentage < fallParameters.requiredOpenPercentage)
            return false;

        Vector2 openPoint = CalculateOpenPoint(fiberData, maxEffectiveHeight);
        Vector2 direction = openPoint;
        if (openPoint.magnitude < 0.05f)
            direction = lastHit;
        fallResult = new FallResult() { direction = direction};

        return true;
    }

    public static Vector2 CalculateHinge(FiberData fiberData)
    {
        Vector2 sum = Vector2.zero;
        float weights = fiberData.centerFiber.IsOpen() 
            ? 0f 
            : fiberData.centerFiber.area;
        foreach (FiberData.Fiber fiber in fiberData.fibers)
            if (!fiber.IsOpen()) 
            { 
                sum += fiber.area * fiber.XZ; 
                weights += fiber.area; 
            }
        return weights > 0f ? sum / weights : Vector2.zero;
    }

    private static float CalculateOpenArea(FiberData fiberData)
    {
        float openArea = 0f;
        foreach (FiberData.Fiber fiber in fiberData.fibers)
            if (fiber.IsOpen())
                openArea += fiber.area;
        if (fiberData.centerFiber.IsOpen())
            openArea += fiberData.centerFiber.area;
        return openArea;
    }

    private static Vector2 CalculateOpenPoint(FiberData fiberData, float maxEffectiveHeight)
    {
        Vector2 sum = Vector2.zero;
        float weights = 0f;

        foreach (FiberData.Fiber fiber in fiberData.fibers)
        {
            float weight = CalculateFiberVolume(fiber, maxEffectiveHeight);
            sum += weight * fiber.XZ;
            weights += weight;
        }
        weights += CalculateFiberVolume(fiberData.centerFiber, maxEffectiveHeight);

        return weights > 0f ? sum / weights : Vector2.zero;
    }

    private static float CalculateFiberVolume(FiberData.Fiber fiber, float maxEffectiveHeight)
    {
        if (!fiber.IsOpen())
            return 0f;
        float height = Mathf.Min(fiber.high - fiber.low, maxEffectiveHeight);
        return fiber.area * height;
    }
}
