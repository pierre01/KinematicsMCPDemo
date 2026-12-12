using System.Threading.Channels;
using KinematicsDemo.Models;
using KinematicsDemo.Services;
using KinematicsDemo.Services.MessageBoxService;
using KinematicsDemo.Services.ToastService;
using KinematicsDemo.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace KinematicsDemoTests.ViewModels;
[TestClass()]

public class RobotArmViewModelTests
{
    private readonly RobotArmViewModel _robotArmViewModel;
    private readonly Mock<IFileDialogService> _fileDialogServiceMock = new Mock<IFileDialogService>();
    private readonly Mock<IToastService> _toastServiceMock = new Mock<IToastService>();
    private readonly Mock<IMessageBoxService> _messageBoxServiceMock = new Mock<IMessageBoxService>();
    private readonly AllServices _allServices = new AllServices();

    public RobotArmViewModelTests()
    {
        //var serviceProvider = new ServiceCollection().AddCommunityToolkit().BuildServiceProvider();
        //Ioc.Default.ConfigureServices(serviceProvider);
        var upperArmSegment = new Segment(0, 0, 225, 0, -90, 90);
        var forearmSegment = new Segment(upperArmSegment, 210, 0, -167, 167);
        var effectorSegment = new Segment(forearmSegment, 144, 0, -970, 970);
        var heightRange = new KRange(-200, 200); // 40 cm  mast
        var railRange = new KRange(-500, 500); // 1 meter rail
         
        
       _robotArmViewModel = new RobotArmViewModel(0, heightRange, 0, railRange, upperArmSegment, forearmSegment, effectorSegment,
                _messageBoxServiceMock.Object, _allServices, _allServices,_allServices);
        _robotArmViewModel.Refresh += _robotArmViewModel_Refresh;

    }

    bool _refreshed = false;
    private void _robotArmViewModel_Refresh(object? sender, EventArgs e)
    {
        _refreshed = true;
        
    }

    [TestInitialize]
    public void TestItnitialization()
    {
        _refreshed = false;
        _allServices.ClearResponses();
    }

    [TestMethod]
    public void IsShoulderLockedChanged_RefreshesView()
    {
        // Arrange

        // Act
        _robotArmViewModel.IsShoulderLocked = true;

        // Assert
        Assert.IsTrue(_refreshed);
        
    }

    [TestMethod]
    public void IsElbowLockedChanged_RefreshesView()
    {
        // Arrange

        // Act
        _robotArmViewModel.IsElbowLocked = true;

        // Assert
        Assert.IsTrue(_refreshed);
    }

    [TestMethod]
    public void IsWristLockedChanged_RefreshesView()
    {
        // Arrange

        // Act
        _robotArmViewModel.IsWristLocked = true;

        // Assert
        Assert.IsTrue(_refreshed);
    }

    [TestMethod]
    public void IsEffectorLockedChanged_RefreshesView()
    {
        // Arrange

        // Act
        _robotArmViewModel.IsEffectorLocked = true;

        // Assert
        Assert.IsTrue(_refreshed);
    }

    [TestMethod]
    public void IsEffectorGrippedChanged_RefreshesView()
    {
        // Arrange

        // Act
        _robotArmViewModel.IsEffectorGripped = true;

        // Assert
        Assert.IsTrue(_refreshed);
    }

    [TestMethod]
    public void IsShowingDetailsChanged_RefreshesView()
    {
        // Arrange

        // Act
        _robotArmViewModel.IsShowingDetails = false;

        // Assert
        Assert.IsTrue(_refreshed);
    }

    [TestMethod]
    public void MousePointChanged_RefreshesView()
    {
        // Arrange

        // Act
        _robotArmViewModel.MousePoint = new System.Windows.Point(0, 0);

        // Assert
        Assert.IsFalse(_refreshed);
    }

    [TestMethod]
    public void Initialization_UsesEffectorPositionForFirstCommand()
    {
        Assert.AreEqual(_robotArmViewModel.EffectorSegment.PointB, _robotArmViewModel.MousePoint);
        Assert.AreEqual(_robotArmViewModel.EffectorSegment.PointB, _robotArmViewModel.LastSurfacePoint);
        Assert.IsTrue(_robotArmViewModel.IsMousePointInRobotCoordinates);
    }

    [TestMethod]
    public void GoForward_IncreasesRailPosition()
    {
        var initialPosition = _robotArmViewModel.ArmRailPosition;
        var initialEffector = _robotArmViewModel.EffectorSegment.PointB;
        _robotArmViewModel.IsMousePointInRobotCoordinates = false;

        _robotArmViewModel.GoForwardCommand.Execute(25d);

        Assert.AreEqual(initialPosition + 25d, _robotArmViewModel.ArmRailPosition);
        Assert.AreEqual(initialEffector.X + 25d, _robotArmViewModel.EffectorSegment.PointB.X, 0.001);
        Assert.AreEqual(initialEffector.Y, _robotArmViewModel.EffectorSegment.PointB.Y, 0.001);
        Assert.IsTrue(_robotArmViewModel.IsMousePointInRobotCoordinates);
        Assert.IsTrue(_refreshed);
    }

    [TestMethod]
    public void GoBackward_DecreasesRailPosition()
    {
        var initialPosition = _robotArmViewModel.ArmRailPosition;

        _robotArmViewModel.GoBackwardCommand.Execute(25d);

        Assert.AreEqual(initialPosition - 25d, _robotArmViewModel.ArmRailPosition);
        Assert.IsTrue(_refreshed);
    }

    [TestMethod]
    public void GoUpAndDown_UsePositiveMagnitude()
    {
        var initialPosition = _robotArmViewModel.ArmHeightPosition;
        var initialEffector = _robotArmViewModel.EffectorSegment.PointB;
        _robotArmViewModel.IsMousePointInRobotCoordinates = false;

        _robotArmViewModel.GoUpCommand.Execute(25d);
        Assert.AreEqual(initialPosition + 25d, _robotArmViewModel.ArmHeightPosition);
        Assert.AreEqual(initialEffector.X, _robotArmViewModel.EffectorSegment.PointB.X, 0.001);
        Assert.AreEqual(initialEffector.Y + 25d, _robotArmViewModel.EffectorSegment.PointB.Y, 0.001);
        Assert.IsTrue(_robotArmViewModel.IsMousePointInRobotCoordinates);
        Assert.IsTrue(_refreshed);

        _refreshed = false;
        _robotArmViewModel.GoDownCommand.Execute(25d);
        Assert.AreEqual(initialPosition, _robotArmViewModel.ArmHeightPosition);
        Assert.IsTrue(_refreshed);
    }

    [TestMethod]
    public void GoHome_ResetsAllAxesAndReportedEffectorPosition()
    {
        _robotArmViewModel.GoForwardCommand.Execute(25d);
        _robotArmViewModel.GoUpCommand.Execute(25d);
        _robotArmViewModel.UpperArmSegment.Angle = 0.5;
        _robotArmViewModel.ForearmSegment.Angle = -0.25;
        _robotArmViewModel.EffectorSegment.Angle = 0.75;
        _robotArmViewModel.UpperArmSegment.RelativeAngle = 30;
        _robotArmViewModel.ForearmSegment.RelativeAngle = -45;
        _robotArmViewModel.EffectorSegment.RelativeAngle = 60;
        _robotArmViewModel.MousePoint = new System.Windows.Point(100, 100);

        _robotArmViewModel.GoHomeCommand.Execute(null);

        Assert.AreEqual(0, _robotArmViewModel.ArmRailPosition);
        Assert.AreEqual(0, _robotArmViewModel.ArmHeightPosition);
        Assert.AreEqual(0, _robotArmViewModel.UpperArmSegment.Angle);
        Assert.AreEqual(0, _robotArmViewModel.ForearmSegment.Angle);
        Assert.AreEqual(0, _robotArmViewModel.EffectorSegment.Angle);
        Assert.AreEqual(0, _robotArmViewModel.UpperArmSegment.RelativeAngle);
        Assert.AreEqual(0, _robotArmViewModel.ForearmSegment.RelativeAngle);
        Assert.AreEqual(0, _robotArmViewModel.EffectorSegment.RelativeAngle);
        Assert.AreEqual(new System.Windows.Point(579, 0), _robotArmViewModel.EffectorSegment.PointB);
        Assert.AreEqual(_robotArmViewModel.EffectorSegment.PointB, _robotArmViewModel.MousePoint);
        Assert.AreEqual(_robotArmViewModel.EffectorSegment.PointB, _robotArmViewModel.LastSurfacePoint);
        Assert.IsTrue(_robotArmViewModel.IsMousePointInRobotCoordinates);
        Assert.IsTrue(_refreshed);
    }

    [TestMethod]
    public void RetractFromHome_ArticulatesArm()
    {
        _robotArmViewModel.GoHomeCommand.Execute(null);
        _robotArmViewModel.MousePoint = new System.Windows.Point(529, 0);

        _robotArmViewModel.RunInverseKinematics(_robotArmViewModel.Precision, null!);

        Assert.AreNotEqual(
            _robotArmViewModel.UpperArmSegment.Angle,
            _robotArmViewModel.ForearmSegment.Angle,
            0.0001);
        Assert.IsTrue(_robotArmViewModel.EffectorSegment.PointB.X < 579);
        Assert.AreEqual(529, _robotArmViewModel.EffectorSegment.PointB.X, 5,
            $"Expected the end effector to approach X=529, but it reached {_robotArmViewModel.EffectorSegment.PointB.X}.");
    }

    [TestMethod]
    public void ConsecutiveRetracts_WithMastMove_ContinueToMoveEffector()
    {
        _robotArmViewModel.GoHomeCommand.Execute(null);

        var firstTarget = _robotArmViewModel.EffectorSegment.PointB;
        firstTarget.X -= 50.8;
        _robotArmViewModel.MousePoint = firstTarget;
        _robotArmViewModel.RunInverseKinematics(_robotArmViewModel.Precision, null!);
        var firstReached = _robotArmViewModel.EffectorSegment.PointB;

        _robotArmViewModel.GoUpCommand.Execute(24d);
        var raisedPosition = _robotArmViewModel.EffectorSegment.PointB;
        Assert.AreEqual(firstReached.Y + 24, raisedPosition.Y, 0.001);
        var secondTarget = raisedPosition;
        secondTarget.X -= 50.8;
        _robotArmViewModel.MousePoint = secondTarget;
        _robotArmViewModel.RunInverseKinematics(_robotArmViewModel.Precision, null!);
        var secondReached = _robotArmViewModel.EffectorSegment.PointB;

        Assert.IsTrue(secondReached.X < firstReached.X - 40,
            $"Expected the second retract to move materially from X={firstReached.X}, but it reached X={secondReached.X}.");
        Assert.AreEqual(24, _robotArmViewModel.ArmHeightPosition, 0.001);
    }

    [TestMethod]
    [DataRow(true, .25)]
    [DataRow(true, 1d)]
    [DataRow(true, 4d)]
    public async Task PlayRecording_StaysWithinPlannedJointRangeAndReachesFinalPose(bool jointMode, double speed)
    {
        _robotArmViewModel.IsMovingOnJointsDelta = jointMode;
        _robotArmViewModel.PlaybackSpeedMultiplier = speed;
        var grip = _robotArmViewModel.EffectorSegment.PointB;
        var first = new MetaPoint(grip, 1, JointsLocks.None, 2, -4, 2, 0, 0, grip);
        var last = new MetaPoint(grip, 1, JointsLocks.None, -2, 4, -2, 0, 0, grip);
        _robotArmViewModel.RecordedMetaPoints.Add(first);
        _robotArmViewModel.RecordedMetaPoints.Add(last);
        double[] previous = [0, 0, 0];
        int intermediateFrames = 0;
        bool reachedFirstPose = false;
        _robotArmViewModel.Refresh += (_, args) =>
        {
            if (args.Point is not { } point) return;
            double[] angles = [point.ShoulderAngle, point.ElbowAngle, point.WristAngle];
            for (int i = 0; i < angles.Length; i++)
            {
                double limit = i == 1 ? 4 : 2;
                Assert.IsTrue(Math.Abs(angles[i]) <= limit + .000001,
                    $"Joint {i} left the planned angular range: {angles[i]}.");
                Assert.IsTrue(Math.Abs(KUtils.NormalizeAngle(angles[i] - previous[i])) <= .5 * speed + .000001,
                    $"Joint {i} jumped between controlled animation ticks at {speed}x.");
            }
            Assert.AreEqual(point.ShoulderAngle, _robotArmViewModel.UpperArmSegment.RelativeAngle, .000001);
            Assert.AreEqual(point.ElbowAngle, _robotArmViewModel.ForearmSegment.RelativeAngle, .000001);
            Assert.AreEqual(point.WristAngle, _robotArmViewModel.EffectorSegment.RelativeAngle, .000001);
            reachedFirstPose |= Math.Abs(point.ShoulderAngle - first.ShoulderAngle) < .000001
                && Math.Abs(point.ElbowAngle - first.ElbowAngle) < .000001
                && Math.Abs(point.WristAngle - first.WristAngle) < .000001;
            if (Math.Abs(point.ShoulderAngle - last.ShoulderAngle) > .000001) intermediateFrames++;
            previous = angles;
        };

        await PlayWithControlledTicksAsync();

        Assert.IsTrue(intermediateFrames > 2, $"Expected intermediate poses at {speed}x, received {intermediateFrames}.");
        Assert.IsTrue(reachedFirstPose, "Playback must visit the first recorded pose before the final pose.");
        Assert.AreEqual(last.ShoulderAngle, previous[0], 0.000001);
        Assert.AreEqual(last.ElbowAngle, previous[1], 0.000001);
        Assert.AreEqual(last.WristAngle, previous[2], 0.000001);
        Assert.IsFalse(_robotArmViewModel.IsPlaying);
    }

    [TestMethod]
    public void PlaybackPath_ReusesSolvedRecordingAcrossSpeedAndLivePoseChanges()
    {
        AddJointRecording();
        var path = _robotArmViewModel.GetRecordedPlaybackPath();
        _robotArmViewModel.PlaybackSpeedMultiplier = 4;
        _robotArmViewModel.UpperArmSegment.Angle = .1;
        _robotArmViewModel.ArmHeightPosition = 12;
        Assert.AreSame(path, _robotArmViewModel.GetRecordedPlaybackPath());
        for (int i = 1; i < path.Count; i++)
        {
            Assert.IsTrue(Math.Abs(KUtils.NormalizeAngle(path[i].ShoulderAngle - path[i - 1].ShoulderAngle)) <= .500001);
            Assert.IsTrue(Math.Abs(path[i].RailPosition - path[i - 1].RailPosition) <= 1.000001);
            Assert.IsTrue(Math.Abs(path[i].ZPosition - path[i - 1].ZPosition) <= 1.000001);
        }
    }

    [TestMethod]
    public void PlaybackPath_DetectsMutablePointEditsAndConfigurationChanges()
    {
        AddJointRecording();
        var original = _robotArmViewModel.GetRecordedPlaybackPath();
        _robotArmViewModel.RecordedMetaPoints.Points[1].ShoulderAngle = 12;
        var edited = _robotArmViewModel.GetRecordedPlaybackPath();
        Assert.AreNotSame(original, edited);
        Assert.AreEqual(12, edited[^1].ShoulderAngle, 1e-9);
        Assert.AreEqual(10, original[^1].ShoulderAngle, 1e-9);
        _robotArmViewModel.Precision = .5;
        var precision = _robotArmViewModel.GetRecordedPlaybackPath();
        Assert.AreNotSame(edited, precision);
        _robotArmViewModel.IsMovingOnJointsDelta = false;
        var mode = _robotArmViewModel.GetRecordedPlaybackPath();
        Assert.AreNotSame(precision, mode);
        _robotArmViewModel.RecordedMetaPoints.Points.Clear();
        Assert.AreEqual(0, _robotArmViewModel.GetRecordedPlaybackPath().Count);
    }

    [TestMethod]
    public async Task PlayRecording_StopEndsPlaybackWithoutApplyingFinalPose()
    {
        AddJointRecording();
        var clock = new PlaybackTestClock();
        _robotArmViewModel.PlaybackTimeProvider = clock;
        int frames = 0;
        _robotArmViewModel.Refresh += (_, args) =>
        {
            if (args.Point == null) return;
            frames++;
            Assert.AreEqual(.5, args.Point.ShoulderAngle, 1e-9,
                "Stop must be exercised on a known non-final pose.");
            _robotArmViewModel.StopPlayCommand.Execute(null);
        };
        var playback = _robotArmViewModel.PlayCommand.ExecuteAsync(null);
        clock.Advance(TimeSpan.FromMilliseconds(32));
        await playback.WaitAsync(TimeSpan.FromSeconds(5));
        clock.Advance(TimeSpan.FromHours(1));
        Assert.AreEqual(1, frames);
        Assert.IsFalse(_robotArmViewModel.IsPlaying);
        Assert.AreEqual(.5, _robotArmViewModel.UpperArmSegment.RelativeAngle, 1e-9);
    }

    [TestMethod]
    public async Task PlayRecording_EmptyRecordingFinishesWithoutFrames()
    {
        await _robotArmViewModel.PlayCommand.ExecuteAsync(null);
        Assert.IsFalse(_robotArmViewModel.IsPlaying);
        Assert.IsFalse(_refreshed);
    }

    [TestMethod]
    [DataRow(0d)]
    [DataRow(5d)]
    [DataRow(double.NaN)]
    [DataRow(double.PositiveInfinity)]
    public void PlaybackSpeed_RejectsInvalidValues(double value)
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => _robotArmViewModel.PlaybackSpeedMultiplier = value);
        Assert.AreEqual(1, _robotArmViewModel.PlaybackSpeedMultiplier);
    }

    private void AddJointRecording()
    {
        _robotArmViewModel.IsMovingOnJointsDelta = true;
        var grip = _robotArmViewModel.EffectorSegment.PointB;
        _robotArmViewModel.RecordedMetaPoints.Add(new MetaPoint(grip, 1, JointsLocks.None, 0, 0, 0, 0, 0, grip));
        _robotArmViewModel.RecordedMetaPoints.Add(new MetaPoint(grip, 1, JointsLocks.None, 10, 0, 0, 20, 10, grip));
    }

    [TestMethod]
    public async Task PlayRecording_LiveSpeedChangeUsesSamePathAndFinishesAtTarget()
    {
        AddJointRecording();
        var path = _robotArmViewModel.GetRecordedPlaybackPath();
        _robotArmViewModel.PlaybackSpeedMultiplier = .25;
        bool changedSpeed = false;
        _robotArmViewModel.Refresh += (_, args) =>
        {
            if (args.Point == null || changedSpeed) return;
            _robotArmViewModel.PlaybackSpeedMultiplier = 4;
            changedSpeed = true;
            Assert.AreSame(path, _robotArmViewModel.GetRecordedPlaybackPath());
        };
        await _robotArmViewModel.PlayCommand.ExecuteAsync(null);
        Assert.IsTrue(changedSpeed);
        Assert.AreEqual(10, _robotArmViewModel.UpperArmSegment.RelativeAngle, 1e-9);
        Assert.AreEqual(20, _robotArmViewModel.ArmHeightPosition, 1e-9);
        Assert.AreEqual(10, _robotArmViewModel.ArmRailPosition, 1e-9);
        Assert.IsFalse(_robotArmViewModel.IsPlaying);
    }

    [TestMethod]
    [DataRow(.25)]
    [DataRow(1d)]
    [DataRow(4d)]
    public async Task PlayRecording_CartesianCorners_DoNotRestoreRecordedJointConfiguration(double speed)
    {
        // Both elbow configurations can reach each corner with a horizontal tool.
        // Switching to the recorded configuration at a corner would sweep the tip
        // away from the edge and back before it continues around the shape.
        MetaPoint PoseAt(System.Windows.Point target, bool reverseElbow)
        {
            double x = target.X - 144;
            double y = target.Y;
            double elbow = Math.Acos((x * x + y * y - 225 * 225 - 210 * 210) / (2 * 225 * 210));
            if (reverseElbow) elbow = -elbow;
            double shoulder = Math.Atan2(y, x) - Math.Atan2(210 * Math.Sin(elbow), 225 + 210 * Math.Cos(elbow));
            return new MetaPoint(target, 1, JointsLocks.None, KUtils.RadianToDegree(shoulder),
                KUtils.RadianToDegree(elbow), KUtils.RadianToDegree(-shoulder - elbow), 0, 0, target);
        }

        System.Windows.Point[] corners = [new(474, 180), new(464, 180), new(464, 190), new(474, 190)];
        var start = PoseAt(corners[0], false);
        _robotArmViewModel.UpperArmSegment.Angle = KUtils.DegreeToRadian(start.ShoulderAngle);
        _robotArmViewModel.ForearmSegment.Angle = KUtils.DegreeToRadian(start.ShoulderAngle + start.ElbowAngle);
        _robotArmViewModel.EffectorSegment.Angle = 0;
        _robotArmViewModel.UpperArmSegment.Update();
        _robotArmViewModel.ForearmSegment.PointA = _robotArmViewModel.UpperArmSegment.PointB;
        _robotArmViewModel.EffectorSegment.PointA = _robotArmViewModel.ForearmSegment.PointB;
        _robotArmViewModel.RecordedMetaPoints.Add(start);
        foreach (var corner in corners.Skip(1))
            _robotArmViewModel.RecordedMetaPoints.Add(PoseAt(corner, true));
        _robotArmViewModel.IsMovingOnJointsDelta = false;
        _robotArmViewModel.PlaybackSpeedMultiplier = speed;
        double previousProgress = 0;
        bool[] visitedEdgeInteriors = [false, false, false];
        _robotArmViewModel.Refresh += (_, args) =>
        {
            if (args.Point is not { } point) return;
            var tip = _robotArmViewModel.EffectorSegment.PointB;
            Assert.IsTrue(KUtils.GetDistanceBetweenTwoPoints(tip, point.MousePoint) <= 1,
                $"Tip left the shape: target={point.MousePoint}, actual={tip}.");
            double progress = point.MousePoint.Y < 180.001 ? 474 - tip.X
                : point.MousePoint.X < 464.001 ? 10 + tip.Y - 180 : 20 + tip.X - 464;
            Assert.IsTrue(progress >= previousProgress - 0.1,
                $"Tip reversed along the shape: {previousProgress} -> {progress}.");
            previousProgress = progress;
            if (point.MousePoint.X > 464.001 && point.MousePoint.X < 473.999)
            {
                if (Math.Abs(point.MousePoint.Y - 180) < .001) visitedEdgeInteriors[0] = true;
                if (Math.Abs(point.MousePoint.Y - 190) < .001) visitedEdgeInteriors[2] = true;
            }
            if (Math.Abs(point.MousePoint.X - 464) < .001
                && point.MousePoint.Y > 180.001 && point.MousePoint.Y < 189.999)
            {
                visitedEdgeInteriors[1] = true;
            }
        };

        await PlayWithControlledTicksAsync();

        for (int i = 0; i < visitedEdgeInteriors.Length; i++)
            Assert.IsTrue(visitedEdgeInteriors[i], $"No intermediate pose observed on edge {i} at {speed}x.");
        Assert.IsTrue(KUtils.GetDistanceBetweenTwoPoints(corners[^1], _robotArmViewModel.EffectorSegment.PointB) <= 1);
        Assert.IsFalse(_robotArmViewModel.IsPlaying);
    }

    [TestMethod]
    public async Task PlayRecording_SinglePointAcrossAngleBoundary_TakesShortRoute()
    {
        _robotArmViewModel.EffectorSegment.Angle = KUtils.DegreeToRadian(179);
        _robotArmViewModel.EffectorSegment.Update();
        var grip = _robotArmViewModel.EffectorSegment.PointB;
        _robotArmViewModel.RecordedMetaPoints.Add(new MetaPoint(grip, 1, JointsLocks.None,
            0, 0, -179, 0, 0, grip));
        int frames = 0;
        double previous = 179;
        _robotArmViewModel.Refresh += (_, args) =>
        {
            if (args.Point is not { } point) return;
            Assert.IsTrue(Math.Abs(KUtils.NormalizeAngle(point.WristAngle - previous)) <= 2.000001);
            previous = point.WristAngle;
            frames++;
        };

        await _robotArmViewModel.PlayCommand.ExecuteAsync(null);

        Assert.IsTrue(frames >= 1);
        Assert.AreEqual(-179, previous, 0.000001);
    }

    [TestMethod]
    [DataRow(16, 3)]
    [DataRow(10000, 1)]
    public async Task PlayRecording_EmitsPosesForRegularAndDelayedCallbacks(int tickMilliseconds, int expectedFrames)
    {
        AddJointRecording();
        var clock = new PlaybackTestClock();
        _robotArmViewModel.PlaybackTimeProvider = clock;
        var observed = Channel.CreateUnbounded<MetaPoint>();
        int frameCount = 0;
        _robotArmViewModel.Refresh += (_, args) =>
        {
            if (args.Point is not { } point) return;
            frameCount++;
            observed.Writer.TryWrite(point);
        };

        var playback = _robotArmViewModel.PlayCommand.ExecuteAsync(null);
        for (int i = 0; i < expectedFrames; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(tickMilliseconds));
            var point = await observed.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));
            if (tickMilliseconds == 16)
            {
                Assert.IsTrue(point.ShoulderAngle < 10, "Regular ticks must expose intermediate poses.");
            }
        }

        Assert.AreEqual(expectedFrames, frameCount);
        if (!playback.IsCompleted) clock.Advance(TimeSpan.FromSeconds(10));
        await playback.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.AreEqual(10, _robotArmViewModel.UpperArmSegment.RelativeAngle, 1e-9);
        Assert.AreEqual(20, _robotArmViewModel.ArmHeightPosition, 1e-9);
        Assert.IsFalse(_robotArmViewModel.IsPlaying);
    }

    private async Task PlayWithControlledTicksAsync()
    {
        var clock = new PlaybackTestClock();
        _robotArmViewModel.PlaybackTimeProvider = clock;
        var observed = Channel.CreateUnbounded<bool>();
        void AcknowledgePose(object? sender, RefreshDrawingEventArgs args)
        {
            if (args.Point != null) observed.Writer.TryWrite(true);
        }

        _robotArmViewModel.Refresh += AcknowledgePose;
        var playback = _robotArmViewModel.PlayCommand.ExecuteAsync(null);
        try
        {
            for (int tick = 0; !playback.IsCompleted; tick++)
            {
                Assert.IsTrue(tick < 10000, "Playback did not complete within the controlled tick budget.");
                clock.Advance(TimeSpan.FromMilliseconds(16));
                var poseReady = observed.Reader.WaitToReadAsync().AsTask();
                // Do not advance again until the preceding pose was asserted, or
                // playback completed (including a failure in an assertion handler).
                await Task.WhenAny(poseReady, playback).WaitAsync(TimeSpan.FromSeconds(5));
                while (observed.Reader.TryRead(out _)) { }
            }

            await playback;
        }
        finally
        {
            _robotArmViewModel.Refresh -= AcknowledgePose;
            observed.Writer.TryComplete();
            if (_robotArmViewModel.IsPlaying) _robotArmViewModel.StopPlayCommand.Execute(null);
        }
    }

}
