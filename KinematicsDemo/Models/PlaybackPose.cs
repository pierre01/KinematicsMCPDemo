using System.Windows;

namespace KinematicsDemo.Models;

/// <summary>A value snapshot for detecting edits to mutable recorded points.</summary>
internal readonly record struct PlaybackPose(
    Point Target, double Speed, JointsLocks Locks, double Shoulder, double Elbow,
    double Wrist, double Height, double Rail, Point Grip)
{
    public static PlaybackPose From(MetaPoint point) => new(
        point.MousePoint, point.Speed, point.JointsLocks, point.ShoulderAngle,
        point.ElbowAngle, point.WristAngle, point.ZPosition, point.RailPosition, point.EffectorGripPoint);

    public MetaPoint ToMetaPoint() => new(Target, Speed, Locks, Shoulder, Elbow, Wrist, Height, Rail, Grip);
}
