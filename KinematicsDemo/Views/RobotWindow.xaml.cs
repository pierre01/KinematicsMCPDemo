using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using KinematicsDemo.Models;
using KinematicsDemo.ViewModels;
using SkiaSharp;

namespace KinematicsDemo.Views;

/// <summary>
/// Interaction logic for RobotWindow.xaml
/// </summary>
public partial class RobotWindow : Window
{
    private RobotArmViewModel _robotViewModel;
    private Point _mousePointOld = RobotArmViewModel.DefaultRandomPoint;
    private readonly RobotPerspectiveRenderer _perspectiveRenderer = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="RobotWindow"/> class.
    /// </summary>
    /// <param name="robotArmViewModel">the view model</param>
    public RobotWindow(RobotArmViewModel robotArmViewModel)
    {
        _robotViewModel = robotArmViewModel;
        _robotViewModel.Refresh += ArmView_Refresh;
        DataContext = _robotViewModel;
        InitializeComponent();
    }

    /// <summary>
    /// Called by the view model to notify that we need to refresh the view
    /// </summary>
    private void ArmView_Refresh(object? sender, RefreshDrawingEventArgs args)
    {
        if (args.Point != null)
        {
            // Playback already applied this pose; do not solve it again after stopping.
            _mousePointOld = _robotViewModel.MousePoint;
            _robotViewModel.LastSurfacePoint = _mousePointOld;
        }

        Robot3DSurface.InvalidateVisual();
    }

    private void SKSurface_MouseDown(object sender, MouseButtonEventArgs e)
    {
        DpiScale dpi = VisualTreeHelper.GetDpi(Robot3DSurface);
        _robotViewModel.MousePoint = _perspectiveRenderer.ScreenToRobotPlane(
            e.GetPosition(Robot3DSurface),
            Robot3DSurface.ActualWidth,
            Robot3DSurface.ActualHeight,
            dpi.DpiScaleX,
            dpi.DpiScaleY,
            _robotViewModel);
        _robotViewModel.IsMousePointInRobotCoordinates = true;
        Robot3DSurface.InvalidateVisual();
    }

    private void Robot3DSurface_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        Robot3DSurface.InvalidateVisual();
    }

    private void FocalLengthSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        _perspectiveRenderer.FocalLength = (float)e.NewValue;
        Robot3DSurface?.InvalidateVisual();
    }

    private void DrawSegments(object sender, SkiaSharp.Views.Desktop.SKPaintSurfaceEventArgs e)
    {
        var precision =_robotViewModel.Precision; // in mm

        if (_robotViewModel == null)
        {
            return;
        }

        SKImageInfo info = e.Info;
        SKSurface surface = e.Surface;
        SKCanvas canvas = surface.Canvas;
        Rect rc = new Rect(0, 0, info.Width, info.Height);

        float xRatio = 4f;
        float yRatio = 2f;
        TranslateTextBlock.Text = $"trans: {(float)info.Width / xRatio:F}, {info.Height / yRatio:F} - {rc}";

        // if we play, draw the active point in the path instead of following the mouse
        if (_robotViewModel.IsPlaying)
        {
            _mousePointOld = _robotViewModel.MousePoint;
            _robotViewModel.LastSurfacePoint = _mousePointOld;
            _perspectiveRenderer.Draw(canvas, info, _robotViewModel);
            return;
        }

        // follow the mouse if it changed position
        if (_mousePointOld != _robotViewModel.MousePoint)
        {
            if (!_robotViewModel.IsPlaying)
            {
                if (!_robotViewModel.IsMousePointInRobotCoordinates)
                {
                    _robotViewModel.MousePoint = new Point(
                        _robotViewModel.MousePoint.X - (info.Width / xRatio),
                        _robotViewModel.MousePoint.Y - (info.Height / yRatio));
                }

                _robotViewModel.IsMousePointInRobotCoordinates = false;
                _robotViewModel.LastSurfacePoint = _robotViewModel.MousePoint;
                _mousePointOld = _robotViewModel.MousePoint;
            }

            _robotViewModel.RunInverseKinematics(precision, null);

            // TODO: If on rail see if we can get closer to the mouse
            // var xDistanceToMouse = _mousePoint.X - _effectorSegment.PointB.X ;
            if (_robotViewModel.IsRecording && !_robotViewModel.IsPlaying)
            {
                //RecordMetaPoint(new Point(_mousePoint.X, _mousePoint.Y));
                // angleLock combines _isElbowLocked and _isWristLocked and _isShoulderLocked
                var angleLock = (JointsLocks)(_robotViewModel.IsShoulderLocked ? 1 : 0) + (_robotViewModel.IsElbowLocked ? 2 : 0) + (_robotViewModel.IsWristLocked ? 4 : 0);

                //_recordedMetaPoints.Add(new MetaPoint( new Point(_mousePoint.X, _mousePoint.Y),1,angleLock));
                _robotViewModel.RecordPoint(new MetaPoint(
                    new Point(_robotViewModel.MousePoint.X, _robotViewModel.MousePoint.Y), 
                    1, // speed (not used)
                    angleLock, 
                    KUtils.NormalizeAngle(_robotViewModel.UpperArmSegment.RelativeAngle),
                    KUtils.NormalizeAngle(_robotViewModel.ForearmSegment.RelativeAngle),
                    KUtils.NormalizeAngle(_robotViewModel.EffectorSegment.RelativeAngle),
                    _robotViewModel.ArmHeightPosition, 
                    _robotViewModel.ArmRailPosition, 
                    _robotViewModel.EffectorSegment.PointB));
            }
        }

        MousePosTextBlock.Text = $"Mouse : X = {_mousePointOld.X:.00},   Y = {_mousePointOld.Y:.00}";
        GripPosTextBlock.Text = $"Grip : X = {_robotViewModel.EffectorSegment.PointB.X:.00},   Y = {_robotViewModel.EffectorSegment.PointB.Y:.00}";
        _perspectiveRenderer.Draw(canvas, info, _robotViewModel);
    }

    protected override void OnActivated(EventArgs e)
    {
        base.OnActivated(e);
        Robot3DSurface.InvalidateVisual();

        //if (_robotArmCanvasOrigin == new Point(0, 0))
        //{
        //    var top = Canvas.GetTop(RobotArmCanvas);
        //    var left = Canvas.GetLeft(RobotArmCanvas);
        //    _robotArmCanvasOrigin = new Point(left, top);
        //}
    }

    protected override void OnClosed(EventArgs e)
    {
        _robotViewModel.Refresh -= ArmView_Refresh;
        _perspectiveRenderer.Dispose();
        base.OnClosed(e);
    }
}
