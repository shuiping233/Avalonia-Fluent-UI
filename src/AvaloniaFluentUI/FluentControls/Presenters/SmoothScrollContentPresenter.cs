using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Styling;

namespace AvaloniaFluentUI.Controls;

public class SmoothScrollContentPresenter : Avalonia.Controls.Presenters.ScrollContentPresenter
{
    protected double _remainDelta;
    protected bool _isRunning;

    private Vector _targetOffset;
    private CancellationTokenSource? _cts;

    private const double PerTick = 60;
    private const int AnimDurationMs = 150;

    protected virtual Task Scroll(Orientation orientation)
        => AnimateToAsync(_targetOffset, orientation);

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        var direction = e.KeyModifiers.HasFlag(KeyModifiers.Alt) ? Orientation.Horizontal : Orientation.Vertical;
        double step = -e.Delta.Y * PerTick;
        double max = direction == Orientation.Horizontal
            ? Math.Max(0, Extent.Width - Viewport.Width)
            : Math.Max(0, Extent.Height - Viewport.Height);

        if (_cts == null)
        {
            _targetOffset = Offset;
        }

        double target = direction == Orientation.Horizontal ? _targetOffset.X : _targetOffset.Y;
        target = Math.Clamp(target + step, 0, max);
        _targetOffset = direction == Orientation.Horizontal
            ? _targetOffset.WithX(target)
            : _targetOffset.WithY(target);

        _ = Scroll(direction);

        e.Handled = true;
    }

    private async Task AnimateToAsync(Vector target, Orientation orientation)
    {
        _isRunning = true;
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        var token = _cts.Token;

        var anim = new Animation
        {
            Duration = TimeSpan.FromMilliseconds(AnimDurationMs),
            Easing = new QuadraticEaseOut(),
            FillMode = FillMode.Forward,
            Children =
            {
                new KeyFrame
                {
                    Cue = new Cue(1.0),
                    Setters = { new Setter(OffsetProperty, target) },
                },
            },
        };

        try
        {
            await anim.RunAsync(this, token);
        }
        catch (OperationCanceledException) { }
        finally
        {
            _isRunning = false;
        }
    }
}
