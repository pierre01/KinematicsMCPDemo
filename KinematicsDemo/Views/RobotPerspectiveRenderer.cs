using System;
using System.Numerics;
using System.Windows;
using KinematicsDemo.Models;
using KinematicsDemo.ViewModels;
using SkiaSharp;

namespace KinematicsDemo.Views;

/// <summary>Perspective Skia renderer for the rail-mounted robot.</summary>
internal sealed class RobotPerspectiveRenderer : IDisposable
{
    private const float ArmBaseOffsetX = 125;
    private const float DefaultFocalLength = .82f;
    private static readonly Vector3 LightDirection = Vector3.Normalize(new Vector3(-.45f, -.65f, 1f));

    // Shared topology is never sorted or mutated. Per-solid work stays on the stack.
    private static readonly int[][] Faces =
    {
        new[] { 0, 1, 2, 3 }, new[] { 0, 4, 5, 1 }, new[] { 1, 5, 6, 2 },
        new[] { 2, 6, 7, 3 }, new[] { 3, 7, 4, 0 }, new[] { 4, 7, 6, 5 },
    };

    private readonly SKPaint fill = Paint(default, 1);
    private readonly SKPaint edge = new() { Color = new(38, 47, 53, 105), Style = SKPaintStyle.Stroke, StrokeWidth = 1, IsAntialias = true };
    private readonly SKPaint gridPaint = Paint(new(214, 222, 227), 1);
    private readonly SKPaint trailPaint = Paint(new(245, 148, 0, 190), 3);
    private readonly SKPaint textPaint = Paint(new(52, 64, 72), 1);
    private readonly SKPaint jointFill = Paint(new(65, 80, 90), 1);
    private readonly SKPaint jointRim = new() { Color = new(46, 58, 66), Style = SKPaintStyle.Stroke, StrokeWidth = 1.5f, IsAntialias = true };
    private readonly SKPaint palmPaint = Paint(new(45, 54, 59), 7);
    private readonly SKPaint jawPaint = Paint(new(45, 54, 59), 5);
    private readonly SKPaint targetPaint = new() { Color = new(239, 81, 63), StrokeWidth = 2.5f, Style = SKPaintStyle.Stroke, IsAntialias = true };
    private readonly SKTypeface titleTypeface = SKTypeface.FromFamilyName("Segoe UI", SKFontStyle.Bold);
    private readonly SKTypeface bodyTypeface = SKTypeface.FromFamilyName("Segoe UI");
    private readonly SKFont titleFont;
    private readonly SKFont bodyFont;
    private readonly SKPathBuilder facePath = new();

    public RobotPerspectiveRenderer()
    {
        titleFont = new SKFont(titleTypeface, 15);
        bodyFont = new SKFont(bodyTypeface, 12);
    }

    public void Dispose()
    {
        facePath.Dispose();
        titleFont.Dispose();
        bodyFont.Dispose();
        titleTypeface.Dispose();
        bodyTypeface.Dispose();
        fill.Dispose();
        edge.Dispose();
        gridPaint.Dispose();
        trailPaint.Dispose();
        textPaint.Dispose();
        jointFill.Dispose();
        jointRim.Dispose();
        palmPaint.Dispose();
        jawPaint.Dispose();
        targetPaint.Dispose();
    }

    private Vector3 camera, forward, right, up;
    private float focal, cx, cy;

    public float FocalLength { get; set; } = DefaultFocalLength;

    public void Draw(SKCanvas c, SKImageInfo info, RobotArmViewModel vm)
    {
        c.ResetMatrix();
        c.Clear(new SKColor(245, 248, 250));
        SetCamera(info, vm);
        float min = (float)(vm.RailPositionRange?.Min ?? -500);
        float max = (float)(vm.RailPositionRange?.Max ?? 500);
        if (max - min < 1) { min -= 400; max += 400; }
        float bx = (float)vm.ArmRailPosition;
        float z = 150 + (float)vm.ArmHeightPosition;
        float mast = 280 + (float)Math.Max(400, vm.MastPositionRange.ZeroMax);

        Grid(c, min, max);
        Box(c, new((min + max) / 2, 0, 24), new(max - min + 160, 90, 48), new(120, 134, 143));
        Box(c, new(bx, 0, 65), new(150, 130, 45), new(166, 178, 186));
        Box(c, new(bx, 0, 70 + mast / 2), new(105, 105, mast), new(190, 198, 204));

        // Recessed vertical guides on the rail-facing side of the mast.
        Box(c, new(bx + 54, -25, 82 + mast / 2), new(4, 10, mast - 34), new(47, 54, 58));
        Box(c, new(bx + 54, 25, 82 + mast / 2), new(4, 10, mast - 34), new(47, 54, 58));

        // The carriage projects out from the mast. The shoulder axis sits in
        // front of this housing rather than inside the mast column.
        Box(c, new(bx + 82, 0, z), new(66, 112, 105), new(109, 122, 131));
        Box(c, new(bx + 112, 0, z), new(28, 96, 78), new(76, 89, 98));

        Point o = vm.RobotArmOriginPosition;
        Vector3 shoulder = World(vm.UpperArmSegment.PointA, o, bx, z);
        Vector3 elbow = World(vm.UpperArmSegment.PointB, o, bx, z);
        Vector3 wrist = World(vm.ForearmSegment.PointB, o, bx, z);
        Vector3 grip = World(vm.EffectorSegment.PointB, o, bx, z);
        Link(c, shoulder, elbow, 58, new(78, 98, 112)); Joint(c, shoulder, 12);
        Link(c, elbow, wrist, 46, new(111, 134, 150)); Joint(c, elbow, 10);
        Link(c, wrist, grip, 29, new(154, 181, 199)); Joint(c, wrist, 8);
        Gripper(c, wrist, grip, vm.IsEffectorGripped);

        Vector3? previous = null;
        foreach (var p in vm.RecordedMetaPoints.Points)
        {
            var current = RecordedWorld(p);
            if (previous.HasValue) Line(c, previous.Value, current, trailPaint);
            previous = current;
        }
        Target(c, World(vm.MousePoint, o, bx, z));
        c.DrawText("PERSPECTIVE ROBOT VIEW", 22, 32, SKTextAlign.Left, titleFont, textPaint);
        double reach = vm.UpperArmSegment.Length + vm.ForearmSegment.Length + vm.EffectorSegment.Length;
        c.DrawText(
            $"3-axis arm  |  Reach {reach:0} mm  |  Links {vm.UpperArmSegment.Length:0} / {vm.ForearmSegment.Length:0} / {vm.EffectorSegment.Length:0} mm",
            22, 53, SKTextAlign.Left, bodyFont, textPaint);
        c.DrawText(
            $"Rail travel {vm.RailPositionRange?.ZeroMax ?? 0:0} mm  |  Mast travel {vm.MastPositionRange.ZeroMax:0} mm",
            22, 71, SKTextAlign.Left, bodyFont, textPaint);
        c.DrawText(
            $"Position  Rail {vm.ArmRailPosition:0.0} mm  |  Height {vm.ArmHeightPosition:0.0} mm",
            22, 89, SKTextAlign.Left, bodyFont, textPaint);
        c.DrawText("Click the arm plane to set the target", 22, info.Height - 22, SKTextAlign.Left, bodyFont, textPaint);
    }

    public Point ScreenToRobotPlane(
        Point p,
        double viewWidth,
        double viewHeight,
        double dpiScaleX,
        double dpiScaleY,
        RobotArmViewModel vm)
    {
        // WPF reports the pointer and ActualWidth/Height in device-independent
        // units. SKElement renders in physical pixels when IgnorePixelScaling is
        // false, so apply the same per-monitor DPI transform to both.
        float surfaceWidth = (float)(viewWidth * dpiScaleX);
        float surfaceHeight = (float)(viewHeight * dpiScaleY);
        SetCamera(surfaceWidth, surfaceHeight, vm);
        float surfaceX = (float)(p.X * dpiScaleX);
        float surfaceY = (float)(p.Y * dpiScaleY);
        Vector3 ray = Vector3.Normalize(
            forward
            + (((surfaceX - cx) / focal) * right)
            - (((surfaceY - cy) / focal) * up));
        float planeZ = 150 + (float)vm.ArmHeightPosition;
        if (Math.Abs(ray.Z) < .0001f) return vm.MousePoint;
        Vector3 hit = camera + ray * ((planeZ - camera.Z) / ray.Z);
        Point o = vm.RobotArmOriginPosition;
        // The legacy kinematics plane uses screen coordinates (positive Y is down).
        // The 3D world uses a conventional horizontal Y axis, so the Y component
        // must be reflected when crossing the boundary in either direction.
        return new(o.X + hit.X - vm.ArmRailPosition - ArmBaseOffsetX, o.Y - hit.Y);
    }

    private void SetCamera(SKImageInfo i, RobotArmViewModel vm)
    {
        SetCamera(i.Width, i.Height, vm);
    }

    private void SetCamera(float width, float height, RobotArmViewModel vm)
    {
        float span = (float)Math.Max(850, vm.RailPositionRange?.ZeroMax ?? 1000);
        float center = (float)((vm.RailPositionRange?.Min + vm.RailPositionRange?.Max) / 2 ?? 0);
        Vector3 target = new(center, 0, 270);
        // Dolly the camera along with focal-length changes. This preserves useful
        // subject framing while still allowing shorter lenses to produce stronger
        // near/far perspective. The minimum avoids entering the robot at 0.2.
        float focalRatio = Math.Max(.45f, Math.Clamp(FocalLength, .2f, 1.5f) / DefaultFocalLength);
        float framingDistance = span * .76f * focalRatio;
        camera = target + new Vector3(framingDistance * .95f, -framingDistance * 1.25f, framingDistance * .78f);
        forward = Vector3.Normalize(target - camera);
        right = Vector3.Normalize(Vector3.Cross(forward, Vector3.UnitZ));
        up = Vector3.Normalize(Vector3.Cross(right, forward));
        focal = Math.Min(width, height) * Math.Clamp(FocalLength, .2f, 1.5f);
        cx = width * .5f;
        cy = height * .45f;
    }

    private static Vector3 World(Point p, Point o, float bx, float z) => new(bx + ArmBaseOffsetX + (float)(p.X - o.X), -(float)(p.Y - o.Y), z);

    internal static Vector3 RecordedWorld(MetaPoint point)
    {
        // Recorded XY includes the legacy rail/mast origin at capture time.
        // Use that saved origin and height, never the live carriage's plane.
        return World(point.MousePoint, new Point(point.RailPosition, point.ZPosition),
            (float)point.RailPosition, 150 + (float)point.ZPosition);
    }

    private SKPoint Project(Vector3 p, out float depth) { Vector3 d = p - camera; depth = Vector3.Dot(d, forward); float q = focal / Math.Max(1, depth); return new(cx + Vector3.Dot(d, right) * q, cy - Vector3.Dot(d, up) * q); }
    private static SKPaint Paint(SKColor color, float width) => new() { Color = color, StrokeWidth = width, StrokeCap = SKStrokeCap.Round, IsAntialias = true };
    private void Line(SKCanvas c, Vector3 a, Vector3 b, SKPaint paint) { SKPoint p1 = Project(a, out _), p2 = Project(b, out _); c.DrawLine(p1, p2, paint); }

    private void Grid(SKCanvas c, float min, float max)
    {
        for (float x = min - 200; x <= max + 200; x += 100) Line(c, new(x, -500, 0), new(x, 500, 0), gridPaint);
        for (float y = -500; y <= 500; y += 100) Line(c, new(min - 200, y, 0), new(max + 200, y, 0), gridPaint);
    }

    private void Box(SKCanvas c, Vector3 center, Vector3 size, SKColor color)
    {
        Vector3 h = size / 2;
        ReadOnlySpan<Vector3> v = stackalloc Vector3[]
        {
            center + new Vector3(-h.X, -h.Y, -h.Z),
            center + new Vector3(h.X, -h.Y, -h.Z),
            center + new Vector3(h.X, h.Y, -h.Z),
            center + new Vector3(-h.X, h.Y, -h.Z),
            center + new Vector3(-h.X, -h.Y, h.Z),
            center + new Vector3(h.X, -h.Y, h.Z),
            center + new Vector3(h.X, h.Y, h.Z),
            center + new Vector3(-h.X, h.Y, h.Z),
        };
        Solid(c, v, color);
    }

    private void Solid(SKCanvas c, ReadOnlySpan<Vector3> vertices, SKColor color)
    {
        Span<SKPoint> projected = stackalloc SKPoint[8];
        for (int i = 0; i < vertices.Length; i++)
        {
            projected[i] = Project(vertices[i], out _);
        }

        Span<int> order = stackalloc int[6];
        Span<float> depths = stackalloc float[6];
        Span<float> lighting = stackalloc float[6];
        int count = 0;
        for (int i = 0; i < Faces.Length; i++)
        {
            var f = Faces[i];
            // Face indices use clockwise winding when seen from outside.
            Vector3 normal = -Vector3.Normalize(Vector3.Cross(vertices[f[1]] - vertices[f[0]], vertices[f[2]] - vertices[f[0]]));
            Vector3 center = (vertices[f[0]] + vertices[f[1]] + vertices[f[2]] + vertices[f[3]]) / 4;
            if (Vector3.Dot(normal, camera - center) <= 0) continue;

            depths[i] = Vector3.Dot(center - camera, forward);
            lighting[i] = .55f + .45f * Math.Max(0, Vector3.Dot(normal, LightDirection));
            int insert = count;
            while (insert > 0 && depths[order[insert - 1]] < depths[i])
            {
                order[insert] = order[insert - 1];
                insert--;
            }

            order[insert] = i;
            count++;
        }

        for (int i = 0; i < count; i++)
        {
            int index = order[i];
            var f = Faces[index];
            facePath.MoveTo(projected[f[0]]);
            for (int n = 1; n < 4; n++) facePath.LineTo(projected[f[n]]);
            facePath.Close();
            // Detach transfers the path and resets the reusable builder.
            using var path = facePath.Detach();
            fill.Color = Shade(color, lighting[index]);
            c.DrawPath(path, fill);
            c.DrawPath(path, edge);
        }
    }

    private static SKColor Shade(SKColor color, float amount) => new(
        (byte)Math.Clamp(color.Red * amount, 0, 255),
        (byte)Math.Clamp(color.Green * amount, 0, 255),
        (byte)Math.Clamp(color.Blue * amount, 0, 255),
        color.Alpha);

    private void Link(SKCanvas c, Vector3 a, Vector3 b, float width, SKColor color)
    {
        Vector3 axis = b - a;
        Vector3 side = Vector3.Cross(Vector3.UnitZ, Vector3.Normalize(axis));
        if (side.LengthSquared() < .0001f)
        {
            side = Vector3.UnitY;
        }
        else
        {
            side = Vector3.Normalize(side);
        }

        Vector3 across = side * (width / 2);
        Vector3 vertical = Vector3.UnitZ * (width * .22f);
        ReadOnlySpan<Vector3> vertices = stackalloc Vector3[]
        {
            a - across - vertical,
            b - across - vertical,
            b + across - vertical,
            a + across - vertical,
            a - across + vertical,
            b - across + vertical,
            b + across + vertical,
            a + across + vertical,
        };
        Solid(c, vertices, color);
    }
    private void Joint(SKCanvas c, Vector3 v, float radius)
    {
        SKPoint p = Project(v, out float d);
        float r = radius * focal / Math.Max(1, d);

        // Keep the joint face uniformly shaded. A curved specular highlight here
        // makes the circular pivot read as a ball instead of a flat mechanical disc.
        c.DrawCircle(p, r, jointFill);
        c.DrawCircle(p, r, jointRim);
    }
    private void Gripper(SKCanvas c, Vector3 wrist, Vector3 grip, bool closed)
    {
        Vector3 direction = Vector3.Normalize(grip - wrist);
        Vector3 side = Vector3.Normalize(Vector3.Cross(direction, Vector3.UnitZ));
        float jawOffset = closed ? 9 : 28;
        Vector3 jawBase = grip + (direction * 8);
        Vector3 jawTipOffset = direction * 38;

        // The palm remains rigidly anchored to the kinematic endpoint. Only the
        // two jaws translate sideways, symmetrically, when gripping.
        Line(c, grip - (side * 34), grip + (side * 34), palmPaint);
        Line(c, jawBase - (side * jawOffset), jawBase - (side * jawOffset) + jawTipOffset, jawPaint);
        Line(c, jawBase + (side * jawOffset), jawBase + (side * jawOffset) + jawTipOffset, jawPaint);
    }
    private void Target(SKCanvas c, Vector3 v)
    {
        SKPoint p = Project(v, out _);
        c.DrawCircle(p, 8, targetPaint);
        c.DrawLine(p.X - 12, p.Y, p.X + 12, p.Y, targetPaint);
        c.DrawLine(p.X, p.Y - 12, p.X, p.Y + 12, targetPaint);
    }
}
