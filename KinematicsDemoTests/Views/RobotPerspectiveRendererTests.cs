using System.Numerics;
using System.Windows;
using KinematicsDemo.Models;
using KinematicsDemo.ViewModels;
using KinematicsDemo.Views;
using KinematicsDemoTests.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SkiaSharp;

namespace KinematicsDemoTests.Views;

[TestClass]
public class RobotPerspectiveRendererTests
{
    [TestMethod]
    public void RecordedWorld_UsesSavedOriginAndMastPlane()
    {
        var point = new MetaPoint(new Point(340, 85), 1, JointsLocks.None,
            0, 0, 0, 120, 200, new Point(340, 85));

        Assert.AreEqual(new Vector3(465, 35, 270), RobotPerspectiveRenderer.RecordedWorld(point));
    }

    [TestMethod]
    public void PointsRecordedAtDifferentHeightsKeepTheirOwnPlanes()
    {
        var vm = CreateRobot();
        vm.AddPointCommand.Execute(null);
        var lower = vm.RecordedMetaPoints.Points[0];
        var lowerWorld = RobotPerspectiveRenderer.RecordedWorld(lower);
        vm.ArmHeightPosition = 180;
        vm.ArmRailPosition = 100;
        vm.AddPointCommand.Execute(null);
        var upperWorld = RobotPerspectiveRenderer.RecordedWorld(vm.RecordedMetaPoints.Points[1]);

        Assert.AreEqual(lowerWorld, RobotPerspectiveRenderer.RecordedWorld(lower));
        Assert.AreEqual(lowerWorld.Z + 180, upperWorld.Z);
        Assert.AreEqual(lowerWorld.Y, upperWorld.Y);
        Assert.AreEqual(lowerWorld.X + 100, upperWorld.X);
        vm.ArmHeightPosition = 0;
        vm.ArmRailPosition = 0;
        Assert.AreEqual(upperWorld, RobotPerspectiveRenderer.RecordedWorld(vm.RecordedMetaPoints.Points[1]));
    }

    [TestMethod]
    [DataRow(180d, 0d)]
    [DataRow(0d, 200d)]
    [DataRow(180d, 200d)]
    public void RenderedRecordingStaysInPlaceWhenCarriageMoves(double height, double rail)
    {
        var vm = CreateRobot();
        vm.RecordedMetaPoints.Add(new MetaPoint(new Point(-100, -400), 1, JointsLocks.None));
        vm.RecordedMetaPoints.Add(new MetaPoint(new Point(200, -400), 1, JointsLocks.None));
        using var renderer = new RobotPerspectiveRenderer();
        using var bitmap = new SKBitmap(new SKImageInfo(1280, 900));
        using var canvas = new SKCanvas(bitmap);
        renderer.Draw(canvas, bitmap.Info, vm);
        var before = TrailBounds(bitmap);
        vm.ArmHeightPosition = height;
        vm.ArmRailPosition = rail;
        renderer.Draw(canvas, bitmap.Info, vm);
        var after = TrailBounds(bitmap);

        Assert.IsTrue(before.Width > 30, "The test must contain a visible recorded path.");
        Assert.AreEqual(before.Left, after.Left, 1);
        Assert.AreEqual(before.Top, after.Top, 1);
        Assert.AreEqual(before.Right, after.Right, 1);
        Assert.AreEqual(before.Bottom, after.Bottom, 1);
    }

    private static SKRectI TrailBounds(SKBitmap bitmap)
    {
        int left = bitmap.Width, top = bitmap.Height, right = -1, bottom = -1;
        for (int y = 0; y < bitmap.Height; y++)
        {
            for (int x = 0; x < bitmap.Width; x++)
            {
                var color = bitmap.GetPixel(x, y);
                if (color.Red <= color.Blue + 70 || color.Green <= color.Blue + 30 || color.Red <= color.Green + 40) continue;
                left = Math.Min(left, x);
                top = Math.Min(top, y);
                right = Math.Max(right, x);
                bottom = Math.Max(bottom, y);
            }
        }

        return new SKRectI(left, top, right, bottom);
    }

    private static RobotArmViewModel CreateRobot()
    {
        var services = new AllServices();
        var upper = new Segment(0, 0, 225, 0, -90, 90);
        var forearm = new Segment(upper, 210, 0, -167, 167);
        var effector = new Segment(forearm, 144, 0, -970, 970);
        return new RobotArmViewModel(0, new KRange(0, 400), 0, new KRange(-500, 500),
            upper, forearm, effector, services, services, services, services);
    }
}
