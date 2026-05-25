using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Brushes;
using Microsoft.Graphics.Canvas.Effects;
using Microsoft.Graphics.Canvas.UI.Composition;
using Microsoft.UI.Composition;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Media;
using Microsoft.Graphics.DirectX;
using System.Numerics;
using Windows.Foundation;
using Windows.UI;

namespace Daisy;

// Whole-window "frosted glass" background: a dark vertical gradient with a soft
// luminous bloom and fine baked noise grain. Replaces the desktop-blur backdrop
// with a self-contained surface (it does not blur whatever is behind the window).
// The texture is baked once with a Win2D drawing session (TurbulenceEffect is not
// available in the Composition effect graph) and exposed as a CompositionSurfaceBrush.
public sealed class FrostedGlassBrush : XamlCompositionBrushBase
{
    private CompositionGraphicsDevice? _graphicsDevice;
    private CompositionDrawingSurface? _surface;

    public FrostedGlassBrush()
    {
        // Used automatically if composition setup ever fails.
        FallbackColor = Color.FromArgb(255, 14, 16, 20);
    }

    protected override void OnConnected()
    {
        if (CompositionBrush is not null) return;

        var compositor = App.Compositor;
        if (compositor is null)
        {
            // App.Compositor is assigned right after MainWindow.InitializeComponent.
            // If the brush connects first, retry on the next dispatcher tick.
            DispatcherQueue.GetForCurrentThread()?.TryEnqueue(() =>
            {
                if (CompositionBrush is null) OnConnected();
            });
            return;
        }

        try
        {
            var surface = BuildSurface(compositor);
            var surfaceBrush = compositor.CreateSurfaceBrush(surface);
            surfaceBrush.Stretch = CompositionStretch.Fill;
            CompositionBrush = surfaceBrush;
        }
        catch
        {
            // Leave CompositionBrush null → FallbackColor renders instead.
            CompositionBrush = null;
        }
    }

    private CompositionDrawingSurface BuildSurface(Compositor compositor)
    {
        const float w = 1320f, h = 900f;

        var device = CanvasDevice.GetSharedDevice();
        _graphicsDevice = CanvasComposition.CreateCompositionGraphicsDevice(compositor, device);
        _surface = _graphicsDevice.CreateDrawingSurface(
            new Size(w, h),
            DirectXPixelFormat.B8G8R8A8UIntNormalized,
            DirectXAlphaMode.Premultiplied);

        // Base gradient (top slightly lighter → bottom darker) plus a soft upper-left
        // bloom for the frosted "glass" sheen, baked to a command list to feed a blend.
        using var baseList = new CanvasCommandList(device);
        using (var ds = baseList.CreateDrawingSession())
        {
            // Near-black base, barely warm (top a touch warmer → bottom pure black).
            var stops = new CanvasGradientStop[]
            {
                new() { Position = 0.00f, Color = Color.FromArgb(255, 13,  9,  6) },
                new() { Position = 0.55f, Color = Color.FromArgb(255,  8,  6,  4) },
                new() { Position = 1.00f, Color = Color.FromArgb(255,  3,  2,  1) },
            };
            using var grad = new CanvasLinearGradientBrush(device, stops)
            {
                StartPoint = new Vector2(0f, 0f),
                EndPoint = new Vector2(0f, h)
            };
            ds.FillRectangle(0f, 0f, w, h, grad);

            // Primary amber glow (top-left): the main orange tint — kept subtle so black
            // dominates and the glow only warms the corner.
            using var bloom = new CanvasRadialGradientBrush(
                device,
                Color.FromArgb(55, 240, 150, 50),
                Color.FromArgb(0, 240, 150, 50))
            {
                Center = new Vector2(w * 0.24f, h * 0.06f),
                RadiusX = w * 0.7f,
                RadiusY = h * 0.7f
            };
            ds.FillRectangle(0f, 0f, w, h, bloom);

            // Deeper ember glow (bottom-right): faint secondary warm tint for depth.
            using var ember = new CanvasRadialGradientBrush(
                device,
                Color.FromArgb(32, 200, 90, 25),
                Color.FromArgb(0, 200, 90, 25))
            {
                Center = new Vector2(w * 0.92f, h * 0.98f),
                RadiusX = w * 0.5f,
                RadiusY = h * 0.5f
            };
            ds.FillRectangle(0f, 0f, w, h, ember);
        }

        // Grain: grayscale turbulence drawn OVER the gradient with normal (source-over)
        // alpha. On a near-black surface a SoftLight blend is invisible, so the speckle
        // is composited directly at a low opacity to read as fine frosted noise.
        var noise = new TurbulenceEffect
        {
            Frequency = new Vector2(0.5f, 0.5f),
            Octaves = 2,
            Size = new Vector2(w, h)
        };
        var grain = new OpacityEffect
        {
            Source = new GrayscaleEffect { Source = noise },
            Opacity = 0.11f
        };

        using (var ds = CanvasComposition.CreateDrawingSession(_surface))
        {
            ds.Clear(Color.FromArgb(0, 0, 0, 0));
            ds.DrawImage(baseList);
            ds.DrawImage(grain);
        }

        return _surface;
    }

    protected override void OnDisconnected()
    {
        CompositionBrush?.Dispose();
        CompositionBrush = null;
        _surface?.Dispose();
        _surface = null;
        _graphicsDevice?.Dispose();
        _graphicsDevice = null;
    }
}
