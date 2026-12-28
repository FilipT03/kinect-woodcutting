using System;

[AttributeUsage(AttributeTargets.Field)]
public class TunableAttribute : Attribute
{
    public readonly float Step, Min;
    public TunableAttribute(float step, float min = 0f) { Step = step; Min = min; }
}