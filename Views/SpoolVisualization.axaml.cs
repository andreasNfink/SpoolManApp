using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using System;

namespace SpoolManApp.Views;

public partial class SpoolVisualization : UserControl
{
    public static readonly StyledProperty<string> FilamentColorHexProperty =
        AvaloniaProperty.Register<SpoolVisualization, string>(nameof(FilamentColorHex), "#FF0000");

    public static readonly StyledProperty<double> FillPercentageProperty =
        AvaloniaProperty.Register<SpoolVisualization, double>(nameof(FillPercentage), 0.5);

    public string FilamentColorHex
    {
        get => GetValue(FilamentColorHexProperty);
        set => SetValue(FilamentColorHexProperty, value);
    }

    public double FillPercentage
    {
        get => GetValue(FillPercentageProperty);
        set => SetValue(FillPercentageProperty, value);
    }

    public SpoolVisualization()
    {
        InitializeComponent();
        this.PropertyChanged += OnPropertyChanged;
    }

    private void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == FilamentColorHexProperty || e.Property == FillPercentageProperty)
        {
            DrawSpool();
        }
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        DrawSpool();
    }

    private void DrawSpool()
    {
        if (SpoolCanvas == null) return;

        SpoolCanvas.Children.Clear();

        var width = 300.0;
        var height = 300.0;
        var centerX = width / 2;
        var centerY = height / 2;

        // Spool dimensions
        var outerRadius = 130.0;
        var innerRadius = 60.0;
        var fillPercentage = Math.Max(0, Math.Min(1, FillPercentage));
        
        // Realistic radius calculation: outer windings contain more weight per mm diameter
        // Use area-based calculation since circumference increases with radius
        var maxFilamentRadius = outerRadius - 8;
        var radiusSquared = innerRadius * innerRadius + fillPercentage * (maxFilamentRadius * maxFilamentRadius - innerRadius * innerRadius);
        var filamentRadius = Math.Sqrt(radiusSquared);

        // Parse filament color
        Color filamentColor;
        try
        {
            filamentColor = Color.Parse("#" + FilamentColorHex.TrimStart('#'));
        }
        catch
        {
            filamentColor = Colors.Red;
        }

        // Draw grey outer rim (same color as spokes)
        DrawEllipse(SpoolCanvas, centerX, centerY, outerRadius + 8, outerRadius + 8, 
                    new SolidColorBrush(Color.FromRgb(180, 180, 180)), null, 0);

        // Draw dark background circle (UI card background color)
        DrawEllipse(SpoolCanvas, centerX, centerY, outerRadius, outerRadius, 
                    new SolidColorBrush(Color.FromRgb(45, 45, 48)), null, 0);

        // Draw 4 colored filament segments in the gaps
        var spokeAngle = 25.0;    // width of grey structural spokes
        var filamentGap = 65.0;   // gap where filament is visible

        for (int i = 0; i < 4; i++)
        {
            var startAngle = i * 90.0 + spokeAngle;
            var endAngle = startAngle + filamentGap;
            
            // Draw bright outer edge of filament for contrast (especially for dark colors)
            if (filamentRadius > innerRadius)
            {
                var brighterColor = Color.FromRgb(
                    (byte)Math.Min(255, filamentColor.R + 40),
                    (byte)Math.Min(255, filamentColor.G + 40),
                    (byte)Math.Min(255, filamentColor.B + 40)
                );
                DrawArcSegment(SpoolCanvas, centerX, centerY, filamentRadius + 1.5, startAngle, endAngle, 
                               new SolidColorBrush(brighterColor));
            }
            
            // Draw gradient layers for 3D filament effect
            for (int layer = 0; layer < 5; layer++)
            {
                var layerRadius = filamentRadius - (layer * (filamentRadius - innerRadius) / 6.0);
                if (layerRadius <= innerRadius) continue;

                var brightness = 1.0 - (layer * 0.08);
                var layerColor = Color.FromRgb(
                    (byte)(filamentColor.R * brightness),
                    (byte)(filamentColor.G * brightness),
                    (byte)(filamentColor.B * brightness)
                );

                DrawArcSegment(SpoolCanvas, centerX, centerY, layerRadius, startAngle, endAngle, 
                               new SolidColorBrush(layerColor));
            }
        }

        // Draw 4 grey structural spokes on top
        for (int i = 0; i < 4; i++)
        {
            var startAngle = i * 90.0;
            var endAngle = startAngle + spokeAngle;
            
            // Main grey spoke
            DrawArcSegment(SpoolCanvas, centerX, centerY, outerRadius, startAngle, endAngle, 
                           new SolidColorBrush(Color.FromRgb(180, 180, 180)));
            
            // Darker shadow on spoke edge for depth
            DrawArcSegment(SpoolCanvas, centerX, centerY, outerRadius, endAngle - 2, endAngle, 
                           new SolidColorBrush(Color.FromRgb(140, 140, 140)));
        }

        // Draw center ring (light grey)
        DrawEllipse(SpoolCanvas, centerX, centerY, innerRadius, innerRadius, 
                    new SolidColorBrush(Color.FromRgb(200, 200, 200)), null, 0);

        // Draw center circle (UI card background color)
        DrawEllipse(SpoolCanvas, centerX, centerY, innerRadius - 15, innerRadius - 15, 
                    new SolidColorBrush(Color.FromRgb(45, 45, 48)), null, 0);
    }

    private void DrawEllipse(Canvas canvas, double centerX, double centerY, double radiusX, double radiusY, 
                            IBrush? fill, IBrush? stroke, double strokeThickness)
    {
        var ellipse = new Avalonia.Controls.Shapes.Ellipse
        {
            Width = radiusX * 2,
            Height = radiusY * 2,
            Fill = fill,
            Stroke = stroke,
            StrokeThickness = strokeThickness
        };

        Canvas.SetLeft(ellipse, centerX - radiusX);
        Canvas.SetTop(ellipse, centerY - radiusY);
        canvas.Children.Add(ellipse);
    }

    private void DrawArcSegment(Canvas canvas, double centerX, double centerY, double radius, 
                                double startAngle, double endAngle, IBrush fill)
    {
        var path = new Avalonia.Controls.Shapes.Path
        {
            Fill = fill
        };

        var geometry = new PathGeometry();
        var figure = new PathFigure
        {
            StartPoint = new Point(centerX, centerY),
            IsClosed = true
        };

        // Create arc
        var startRad = startAngle * Math.PI / 180.0;
        var endRad = endAngle * Math.PI / 180.0;

        var startPoint = new Point(
            centerX + radius * Math.Cos(startRad),
            centerY + radius * Math.Sin(startRad)
        );

        figure.Segments = new PathSegments();
        figure.Segments.Add(new LineSegment { Point = startPoint });
        figure.Segments.Add(new ArcSegment
        {
            Point = new Point(
                centerX + radius * Math.Cos(endRad),
                centerY + radius * Math.Sin(endRad)
            ),
            Size = new Size(radius, radius),
            SweepDirection = SweepDirection.Clockwise,
            IsLargeArc = (endAngle - startAngle) > 180
        });
        figure.Segments.Add(new LineSegment { Point = new Point(centerX, centerY) });

        if (figure.Segments != null)
        {
            geometry.Figures.Add(figure);
            path.Data = geometry;
            canvas.Children.Add(path);
        }
    }
}
