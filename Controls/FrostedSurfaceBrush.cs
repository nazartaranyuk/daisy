using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Effects;
using Microsoft.UI.Composition;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace Daisy;

// In-app "black frosted glass": samples the content directly behind the element
// (CompositionBackdropBrush), blurs it, and overlays a near-black tint. Used as the
// fill for cards, rows, buttons, chips and inputs so they read as dark glass panes
// floating over the frosted window background. A single instance is shared across
// every surface; the compositor samples the correct region per element.
public sealed class FrostedSurfaceBrush : XamlCompositionBrushBase
{
    public FrostedSurfaceBrush()
    {
        // Rendered if composition/effects are unavailable (e.g. software fallback).
        FallbackColor = Color.FromArgb(255, 20, 19, 17);
    }

    protected override void OnConnected()
    {
        if (CompositionBrush is not null) return;

        var compositor = App.Compositor;
        if (compositor is null)
        {
            DispatcherQueue.GetForCurrentThread()?.TryEnqueue(() =>
            {
                if (CompositionBrush is null) OnConnected();
            });
            return;
        }

        try
        {
            var backdrop = compositor.CreateBackdropBrush();

            var effect = new CompositeEffect
            {
                Mode = CanvasComposite.SourceOver,
                Sources =
                {
                    new GaussianBlurEffect
                    {
                        Name = "Blur",
                        BlurAmount = 20f,
                        BorderMode = EffectBorderMode.Hard,
                        Source = new CompositionEffectSourceParameter("backdrop")
                    },
                    // Near-black tint; slightly lifted so the glass reads as a distinct
                    // pane over the very dark window background.
                    new ColorSourceEffect
                    {
                        Name = "Tint",
                        Color = Color.FromArgb(150, 16, 15, 13)
                    }
                }
            };

            var factory = compositor.CreateEffectFactory(effect);
            var brush = factory.CreateBrush();
            brush.SetSourceParameter("backdrop", backdrop);
            CompositionBrush = brush;
        }
        catch
        {
            // Leave CompositionBrush null → FallbackColor renders instead.
            CompositionBrush = null;
        }
    }

    protected override void OnDisconnected()
    {
        CompositionBrush?.Dispose();
        CompositionBrush = null;
    }
}
