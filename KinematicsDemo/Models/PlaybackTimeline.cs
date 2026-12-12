using System;
using System.Collections.Generic;

namespace KinematicsDemo.Models;

/// <summary>Samples a fine-grained path independently of the display's frame rate.</summary>
internal sealed class PlaybackTimeline(IReadOnlyList<MetaPoint> points)
{
    public static readonly TimeSpan FrameDuration = TimeSpan.FromMilliseconds(16);
    private double position;

    public bool IsComplete => position >= points.Count - 1;

    public MetaPoint Advance(TimeSpan elapsed, double speed)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(elapsed.Ticks);
        position = Math.Min(points.Count - 1, position + elapsed.TotalMilliseconds * speed / FrameDuration.TotalMilliseconds);
        int index = (int)position;
        var from = points[index];
        var to = points[Math.Min(index + 1, points.Count - 1)];
        double t = position - index;
        return new MetaPoint(from.MousePoint + ((to.MousePoint - from.MousePoint) * t),
            t == 0 ? from.Speed : to.Speed, t == 0 ? from.JointsLocks : to.JointsLocks,
            Angle(from.ShoulderAngle, to.ShoulderAngle, t),
            Angle(from.ElbowAngle, to.ElbowAngle, t),
            Angle(from.WristAngle, to.WristAngle, t),
            from.ZPosition + ((to.ZPosition - from.ZPosition) * t),
            from.RailPosition + ((to.RailPosition - from.RailPosition) * t),
            from.EffectorGripPoint + ((to.EffectorGripPoint - from.EffectorGripPoint) * t));
    }

    private static double Angle(double from, double to, double t) =>
        KUtils.NormalizeAngle(from + (KUtils.NormalizeAngle(to - from) * t));
}
