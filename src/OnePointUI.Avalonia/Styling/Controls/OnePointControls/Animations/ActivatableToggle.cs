using System.ComponentModel;
using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace OnePointUI.Avalonia.Styling.Controls.OnePointControls.Animations;

/// <summary>
///     可保持激活态的动画层：激活时持续显示底色，未激活时只在鼠标悬停显示。
/// </summary>
public sealed partial class ActivatableToggle : AnimationLayer
{
    public static readonly StyledProperty<IBrush?> ActiveBrushProperty =
        AvaloniaProperty.Register<ActivatableToggle, IBrush?>(
            nameof(ActiveBrush),
            new ImmutableSolidColorBrush(Color.FromArgb(64, 0, 0, 0)));

    public static readonly StyledProperty<bool> ActivatedProperty =
        AvaloniaProperty.Register<ActivatableToggle, bool>(nameof(Activated));

    [Category("Animation")]
    public IBrush? ActiveBrush
    {
        get => GetValue(ActiveBrushProperty);
        set => SetValue(ActiveBrushProperty, value);
    }

    public bool Activated
    {
        get => GetValue(ActivatedProperty);
        set => SetValue(ActivatedProperty, value);
    }

    protected override Type StyleKeyOverride => typeof(AnimationLayer);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        OnActivatedChanged();
    }

    protected override void BeginMouseEnterAnim(PointerEventArgs? e)
    {
        if (!MouseEnterAnimation) return;
        if (ActiveRect != null && !Activated)
            ActiveRect.Opacity = 1;
    }

    protected override void BeginMouseLeaveAnim(PointerEventArgs? e)
    {
        if (!MouseEnterAnimation) return;
        if (ActiveRect != null && !Activated)
            ActiveRect.Opacity = 0;
    }

    private void OnActivatedChanged()
    {
        if (ActiveRect == null)
            return;

        if (Activated)
        {
            // 未设置激活底色时回退到悬停底色
            ActiveRect.ClearValue(Shape.FillProperty);
            ActiveRect.Bind(Shape.FillProperty,
                ActiveBrush == null
                    ? this.GetObservable(MouseOnBrushProperty)
                    : new MappedObservable<IBrush?, IBrush>(
                        this.GetObservable(ActiveBrushProperty), v => v ?? MouseOnBrush));
        }
        else
        {
            ActiveRect.ClearValue(Shape.FillProperty);
            ActiveRect.Bind(Shape.FillProperty, this.GetObservable(MouseOnBrushProperty));
        }

        if (Activated)
            ActiveRect.Opacity = 1;
        else
            ActiveRect.Opacity = IsPointerOver && MouseEnterAnimation ? 1 : 0;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        if (change.Property == ActivatedProperty)
            OnActivatedChanged();

        base.OnPropertyChanged(change);
    }

    /// <summary>
    ///     对源序列的每个值做映射后转发。
    /// </summary>
    private sealed class MappedObservable<TIn, TOut> : IObservable<TOut>, IObserver<TIn>
    {
        private readonly IObservable<TIn> _source;
        private readonly Func<TIn, TOut> _selector;
        private IObserver<TOut>? _observer;

        public MappedObservable(IObservable<TIn> source, Func<TIn, TOut> selector)
        {
            _source = source;
            _selector = selector;
        }

        public IDisposable Subscribe(IObserver<TOut> observer)
        {
            _observer = observer;
            return _source.Subscribe(this);
        }

        public void OnNext(TIn value)
        {
            _observer?.OnNext(_selector(value));
        }

        public void OnError(Exception error)
        {
            _observer?.OnError(error);
        }

        public void OnCompleted()
        {
            _observer?.OnCompleted();
        }
    }
}
