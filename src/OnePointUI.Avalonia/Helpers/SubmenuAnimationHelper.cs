using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;

namespace OnePointUI.Avalonia.Helpers;

/// <summary>
///     在 <see cref="MenuItem.IsSubMenuOpen" /> 变为 false 后让子菜单弹层多存活一小会儿，
///     使其内容能完成不透明度过渡。
/// </summary>
public static class SubmenuAnimationHelper
{
    public static readonly TimeSpan FadeDuration = TimeSpan.FromMilliseconds(120);

    public static readonly AttachedProperty<bool> IsEnabledProperty =
        AvaloniaProperty.RegisterAttached<MenuItem, bool>("IsEnabled", typeof(SubmenuAnimationHelper));

    public static readonly AttachedProperty<bool> IsPopupOpenProperty =
        AvaloniaProperty.RegisterAttached<MenuItem, bool>("IsPopupOpen", typeof(SubmenuAnimationHelper));

    public static readonly AttachedProperty<double> OpacityProperty =
        AvaloniaProperty.RegisterAttached<MenuItem, double>("Opacity", typeof(SubmenuAnimationHelper));

    private static readonly AttachedProperty<AnimationState?> StateProperty =
        AvaloniaProperty.RegisterAttached<MenuItem, AnimationState?>(
            "State",
            typeof(SubmenuAnimationHelper));

    static SubmenuAnimationHelper()
    {
        IsEnabledProperty.Changed.AddClassHandler<MenuItem>(OnIsEnabledChanged);
        MenuItem.IsSubMenuOpenProperty.Changed.AddClassHandler<MenuItem>(OnIsSubMenuOpenChanged);
    }

    public static bool GetIsEnabled(MenuItem element)
    {
        return element.GetValue(IsEnabledProperty);
    }

    public static void SetIsEnabled(MenuItem element, bool value)
    {
        element.SetValue(IsEnabledProperty, value);
    }

    public static bool GetIsPopupOpen(MenuItem element)
    {
        return element.GetValue(IsPopupOpenProperty);
    }

    public static void SetIsPopupOpen(MenuItem element, bool value)
    {
        element.SetValue(IsPopupOpenProperty, value);
    }

    public static double GetOpacity(MenuItem element)
    {
        return element.GetValue(OpacityProperty);
    }

    public static void SetOpacity(MenuItem element, double value)
    {
        element.SetValue(OpacityProperty, value);
    }

    private static void OnIsEnabledChanged(MenuItem menuItem, AvaloniaPropertyChangedEventArgs args)
    {
        if (args.OldValue is true && menuItem.GetValue(StateProperty) is { } oldState)
        {
            oldState.CancelPendingClose();
            menuItem.ClearValue(StateProperty);
        }

        if (args.NewValue is not true)
            return;

        menuItem.SetValue(StateProperty, new AnimationState());
        SetIsPopupOpen(menuItem, menuItem.IsSubMenuOpen);
        SetOpacity(menuItem, menuItem.IsSubMenuOpen ? 1 : 0);
    }

    private static void OnIsSubMenuOpenChanged(MenuItem menuItem, AvaloniaPropertyChangedEventArgs args)
    {
        if (!GetIsEnabled(menuItem) || menuItem.GetValue(StateProperty) is not { } state)
            return;

        if (args.NewValue is true)
            BeginOpen(menuItem, state);
        else
            BeginClose(menuItem, state);
    }

    private static void BeginOpen(MenuItem menuItem, AnimationState state)
    {
        state.CancelPendingClose();
        SetOpacity(menuItem, 0);
        SetIsPopupOpen(menuItem, true);

        Dispatcher.UIThread.Post(() =>
        {
            if (menuItem.IsSubMenuOpen && ReferenceEquals(menuItem.GetValue(StateProperty), state))
                SetOpacity(menuItem, 1);
        }, DispatcherPriority.Render);
    }

    private static void BeginClose(MenuItem menuItem, AnimationState state)
    {
        if (!GetIsPopupOpen(menuItem))
            return;

        SetOpacity(menuItem, 0);
        var token = state.BeginPendingClose();
        _ = FinishCloseAsync(menuItem, state, token);
    }

    private static async Task FinishCloseAsync(
        MenuItem menuItem,
        AnimationState state,
        CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(FadeDuration, cancellationToken).ConfigureAwait(false);
            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                if (cancellationToken.IsCancellationRequested ||
                    menuItem.IsSubMenuOpen ||
                    !ReferenceEquals(menuItem.GetValue(StateProperty), state))
                    return;

                SetIsPopupOpen(menuItem, false);
            });
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Reopening a submenu cancels its pending close without flashing.
        }
    }

    private sealed class AnimationState
    {
        private CancellationTokenSource? _closeCancellation;

        public CancellationToken BeginPendingClose()
        {
            CancelPendingClose();
            _closeCancellation = new CancellationTokenSource();
            return _closeCancellation.Token;
        }

        public void CancelPendingClose()
        {
            if (_closeCancellation is not { } cancellation)
                return;

            _closeCancellation = null;
            cancellation.Cancel();
            cancellation.Dispose();
        }
    }
}
