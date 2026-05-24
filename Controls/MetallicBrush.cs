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

// Brushed-steel button fill. TurbulenceEffect is NOT supported by the
// Composition effect graph, so the noise is baked into a texture with a Win2D
// drawing session (where every effect is available) and the result is exposed
// as a plain CompositionSurfaceBrush.
public sealed class MetallicBrush : XamlCompositionBrushBase
{
    private CompositionGraphicsDevice? _graphicsDevice;
    private CompositionDrawingSurface? _surface;

    public MetallicBrush()
    {
        // Used automatically if composition setup ever fails.
        FallbackColor = Color.FromArgb(255, 184, 184, 194);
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
            var surface = BuildMetallicSurface(compositor);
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

    private CompositionDrawingSurface BuildMetallicSurface(Compositor compositor)
    {
        const float w = 320f, h = 96f;

        var device = CanvasDevice.GetSharedDevice();
        _graphicsDevice = CanvasComposition.CreateCompositionGraphicsDevice(compositor, device);
        _surface = _graphicsDevice.CreateDrawingSurface(
            new Size(w, h),
            DirectXPixelFormat.B8G8R8A8UIntNormalized,
            DirectXAlphaMode.Premultiplied);

        // Light steel gradient baked to a command list so it can feed a BlendEffect.
        using var gradientList = new CanvasCommandList(device);
        using (var gds = gradientList.CreateDrawingSession())
        {
            var stops = new CanvasGradientStop[]
            {
                new() { Position = 0.00f, Color = Color.FromArgb(255,  28,  28,  36) },
                new() { Position = 0.20f, Color = Color.FromArgb(255,  44,  44,  54) },
                new() { Position = 0.45f, Color = Color.FromArgb(255,  58,  58,  70) },
                new() { Position = 0.55f, Color = Color.FromArgb(255,  64,  64,  78) },
                new() { Position = 0.80f, Color = Color.FromArgb(255,  42,  42,  52) },
                new() { Position = 1.00f, Color = Color.FromArgb(255,  22,  22,  30) },
            };
            using var gradient = new CanvasLinearGradientBrush(device, stops)
            {
                StartPoint = new Vector2(0f, 0f),
                EndPoint = new Vector2(0f, h)
            };
            gds.FillRectangle(0f, 0f, w, h, gradient);
        }

        // Fine horizontal scratch grain (low X freq, high Y freq → horizontal lines).
        var scratches = new TurbulenceEffect
        {
            Frequency = new Vector2(0.012f, 0.30f),
            Octaves = 2,
            Size = new Vector2(w, h)
        };
        var scratchDim = new OpacityEffect
        {
            Source = new GrayscaleEffect { Source = scratches },
            Opacity = 0.18f
        };

        // Large soft "wear" variation for depth.
        var wear = new TurbulenceEffect
        {
            Frequency = new Vector2(0.02f, 0.03f),
            Octaves = 2,
            Size = new Vector2(w, h)
        };
        var wearDim = new OpacityEffect
        {
            Source = new GrayscaleEffect { Source = wear },
            Opacity = 0.10f
        };

        // base → wear (SoftLight) → scratches (HardLight)
        var withWear = new BlendEffect
        {
            Background = gradientList,
            Foreground = wearDim,
            Mode = BlendEffectMode.SoftLight
        };
        var withScratches = new BlendEffect
        {
            Background = withWear,
            Foreground = scratchDim,
            Mode = BlendEffectMode.HardLight
        };

        using (var ds = CanvasComposition.CreateDrawingSession(_surface))
        {
            ds.Clear(Color.FromArgb(0, 0, 0, 0));
            ds.DrawImage(withScratches);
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
