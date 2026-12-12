using System.Windows;
using KinematicsDemo.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace KinematicsDemoTests.Models;

[TestClass]
public class PlaybackTimelineTests
{
    [TestMethod]
    [DataRow(.25, 1d)]
    [DataRow(1d, 4d)]
    [DataRow(4d, 16d)]
    public void SpeedScalesProgressWithoutChangingPath(double speed, double expected)
    {
        var timeline = Timeline();
        var pose = timeline.Advance(TimeSpan.FromMilliseconds(64), speed);
        Assert.AreEqual(expected, pose.MousePoint.X, 1e-9);
        Assert.AreEqual(expected * .5, pose.ShoulderAngle, 1e-9);
        Assert.AreEqual(expected, pose.ZPosition, 1e-9);
        Assert.AreEqual(expected, pose.RailPosition, 1e-9);
        Assert.IsFalse(timeline.IsComplete);
    }

    [TestMethod]
    public void IrregularDisplayIntervalsGiveSamePoseForSameElapsedTime()
    {
        var regular = Timeline();
        var delayed = Timeline();
        MetaPoint expected = null!;
        for (int i = 0; i < 10; i++) expected = regular.Advance(TimeSpan.FromMilliseconds(16), 1);
        delayed.Advance(TimeSpan.FromMilliseconds(13), 1);
        delayed.Advance(TimeSpan.FromMilliseconds(52), 1);
        var actual = delayed.Advance(TimeSpan.FromMilliseconds(95), 1);
        Assert.AreEqual(PlaybackPose.From(expected), PlaybackPose.From(actual));
    }

    [TestMethod]
    public void LiveSpeedChangesContinueFromCurrentPosition()
    {
        var timeline = Timeline();
        Assert.AreEqual(2, timeline.Advance(TimeSpan.FromMilliseconds(32), 1).MousePoint.X);
        Assert.AreEqual(10, timeline.Advance(TimeSpan.FromMilliseconds(32), 4).MousePoint.X);
        Assert.AreEqual(10.5, timeline.Advance(TimeSpan.FromMilliseconds(32), .25).MousePoint.X);
    }

    [TestMethod]
    public void FractionalPoseUsesShortestAngleAndPreservesEndpoint()
    {
        var from = new MetaPoint(new Point(0, 0), 1, JointsLocks.None, 179, 0, 0, 0, 0, new Point());
        var to = new MetaPoint(new Point(2, 0), 1, JointsLocks.Wrist, -179, 2, 4, 2, 4, new Point(2, 0));
        var timeline = new PlaybackTimeline([from, to]);
        var middle = timeline.Advance(TimeSpan.FromMilliseconds(8), 1);
        Assert.AreEqual(180, middle.ShoulderAngle, 1e-9);
        Assert.AreEqual(1, middle.MousePoint.X);
        Assert.AreEqual(2, middle.RailPosition);
        var last = timeline.Advance(TimeSpan.FromSeconds(1), 4);
        Assert.IsTrue(timeline.IsComplete);
        Assert.AreEqual(PlaybackPose.From(to), PlaybackPose.From(last));
        last.WristAngle = 99;
        Assert.AreEqual(4, to.WristAngle, "Sampling must not expose mutable cached poses.");
    }

    [TestMethod]
    public void SkippedFramesFollowPlannedCornerRatherThanShortcutBetweenDisplayedPoses()
    {
        MetaPoint Pose(double x, double y) => new(new Point(x, y), 1, JointsLocks.None);
        var timeline = new PlaybackTimeline([Pose(0, 0), Pose(1, 0), Pose(1, 1)]);
        var pose = timeline.Advance(TimeSpan.FromMilliseconds(24), 1);
        Assert.AreEqual(new Point(1, .5), pose.MousePoint);
    }

    private static PlaybackTimeline Timeline() => new(Enumerable.Range(0, 101)
        .Select(i => new MetaPoint(new Point(i, 0), 1, JointsLocks.None, i * .5, 0, 0, i, i, new Point(i, 0)))
        .ToArray());
}
