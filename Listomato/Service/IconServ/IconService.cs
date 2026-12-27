using Avalonia;
using Avalonia.Media;

using Listomato.Data.Icons;
using Listomato.Repository.IconRepo;

namespace Listomato.Service.IconServ;

public sealed class IconService : IIconService
{
    /// <summary>The icons are drawn on a square of this size.</summary>
    private const double CanvasSize = 128;

    private readonly IIconRepository _repository;
    private readonly Dictionary<string, IImage?> _images = [];

    public IconService(IIconRepository repository)
    {
        _repository = repository;
    }

    public IImage? GetImage(string? name)
    {
        if (name is null)
            return null;

        if (!_images.TryGetValue(name, out var image))
            _images[name] = image = _repository.Find(name) is { } layers ? CreateImage(layers) : null;

        return image;
    }

    private static DrawingImage CreateImage(IReadOnlyList<IconLayer> layers)
    {
        var drawing = new DrawingGroup();
        foreach (var layer in layers)
            drawing.Children.Add(CreateDrawing(layer));
        return new DrawingImage(drawing) { Viewbox = new Rect(0, 0, CanvasSize, CanvasSize) };
    }

    private static Drawing CreateDrawing(IconLayer layer)
    {
        var shape = new GeometryDrawing { Geometry = ParsePath(layer.Path, layer.IsEvenOdd), Brush = CreateBrush(layer), Pen = CreatePen(layer.Stroke) };
        return layer is { Opacity: 1, Clip: null }
            ? shape
            : new DrawingGroup { Opacity = layer.Opacity, ClipGeometry = layer.Clip is null ? null : ParsePath(layer.Clip, isEvenOdd: false), Children = { shape } };
    }

    private static Geometry ParsePath(string path, bool isEvenOdd) => Geometry.Parse((isEvenOdd ? "F0 " : "F1 ") + path);

    private static IBrush? CreateBrush(IconLayer layer)
        => layer.Gradient is { } gradient ? CreateGradient(gradient) : layer.Fill is { } fill ? Brush.Parse(fill) : null;

    private static Pen? CreatePen(IconStroke? stroke)
        => stroke is null ? null : new Pen(Brush.Parse(stroke.Color), stroke.Width, lineCap: stroke.IsRound ? PenLineCap.Round : PenLineCap.Flat, lineJoin: stroke.IsRound ? PenLineJoin.Round : PenLineJoin.Miter);

    private static GradientBrush CreateGradient(IconGradient gradient)
    {
        GradientBrush brush = gradient.Center is { } center
            ? new RadialGradientBrush { Center = ToPoint(center), GradientOrigin = ToPoint(gradient.Focus ?? center), RadiusX = ToLength(gradient.Radius), RadiusY = ToLength(gradient.Radius) }
            : new LinearGradientBrush { StartPoint = ToPoint(gradient.Start), EndPoint = ToPoint(gradient.End) };

        foreach (var stop in gradient.Stops)
            brush.GradientStops.Add(new GradientStop(Color.Parse(stop.Color), stop.Offset));

        if (gradient.Transform is [var m11, var m12, var m21, var m22, var x, var y])
        {
            brush.Transform = new MatrixTransform(new Matrix(m11, m12, m21, m22, x, y));
            brush.TransformOrigin = new RelativePoint(0, 0, RelativeUnit.Absolute);
        }

        return brush;
    }

    private static RelativePoint ToPoint(double[]? coordinates)
        => coordinates is [var x, var y] ? new RelativePoint(x, y, RelativeUnit.Absolute) : throw new FormatException("A gradient of a product icon lacks a point.");

    private static RelativeScalar ToLength(double length) => new(length, RelativeUnit.Absolute);
}
