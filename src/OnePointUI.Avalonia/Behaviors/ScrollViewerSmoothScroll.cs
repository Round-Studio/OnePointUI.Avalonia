using System;
using Avalonia;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace OnePointUI.Avalonia.Behaviors
{
    public static class ScrollViewerSmoothScroll
    {
        public static readonly AttachedProperty<bool> EnableSmoothScrollProperty =
            AvaloniaProperty.RegisterAttached<StyledElement, bool>(
                "EnableSmoothScroll",
                typeof(ScrollViewerSmoothScroll));

        private static readonly AttachedProperty<ScrollAnimationState?> AnimationStateProperty =
            AvaloniaProperty.RegisterAttached<StyledElement, ScrollAnimationState?>(
                "AnimationState",
                typeof(ScrollViewerSmoothScroll));

        static ScrollViewerSmoothScroll()
        {
            EnableSmoothScrollProperty.Changed.AddClassHandler<ScrollViewer>(OnEnableSmoothScrollChanged);
        }

        public static void SetEnableSmoothScroll(StyledElement element, bool value)
            => element.SetValue(EnableSmoothScrollProperty, value);

        public static bool GetEnableSmoothScroll(StyledElement element)
            => element.GetValue(EnableSmoothScrollProperty);

        private static void OnEnableSmoothScrollChanged(ScrollViewer sv, AvaloniaPropertyChangedEventArgs e)
        {
            if ((bool)e.NewValue!)
            {
                sv.AddHandler(InputElement.PointerWheelChangedEvent, OnPointerWheelChanged, RoutingStrategies.Tunnel);
                sv.EffectiveViewportChanged += OnEffectiveViewportChanged;
                sv.DetachedFromVisualTree += OnDetachedFromVisualTree;
            }
            else
            {
                sv.RemoveHandler(InputElement.PointerWheelChangedEvent, OnPointerWheelChanged);
                sv.EffectiveViewportChanged -= OnEffectiveViewportChanged;
                sv.DetachedFromVisualTree -= OnDetachedFromVisualTree;
                var state = sv.GetValue(AnimationStateProperty);
                state?.Stop();
                sv.SetValue(AnimationStateProperty, null);
            }
        }

        private static void OnDetachedFromVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
        {
            if (sender is ScrollViewer sv)
            {
                sv.RemoveHandler(InputElement.PointerWheelChangedEvent, OnPointerWheelChanged);
                sv.EffectiveViewportChanged -= OnEffectiveViewportChanged;
                sv.DetachedFromVisualTree -= OnDetachedFromVisualTree;
                var state = sv.GetValue(AnimationStateProperty);
                state?.Stop();
                sv.SetValue(AnimationStateProperty, null);
            }
        }

        /// <summary>
        ///     选中 ComboBox 等操作会让内容/视口剧变（extent 收缩、面板隐藏）。
        ///     动画若继续按旧目标写入 Offset，页面会被拉向过期位置，表现为“选中后跳变”。
        ///     视口一旦失效，立即终止动画，把控制权还给布局与用户。
        /// </summary>
        private static void OnEffectiveViewportChanged(object? sender, EffectiveViewportChangedEventArgs e)
        {
            if (sender is not ScrollViewer sv) return;
            var state = sv.GetValue(AnimationStateProperty);
            if (state is { IsActive: true })
            {
                state.Stop();
                sv.SetValue(AnimationStateProperty, null);
            }
        }

        private static void OnPointerWheelChanged(object? sender, RoutedEventArgs e)
        {
            var args = (PointerWheelEventArgs)e;
            if (args.Handled) return;
            var sv = (ScrollViewer)sender!;

            // 平滑滚动现在对所有 ScrollViewer 生效，嵌套时（页面里套列表、文本框等）
            // 隧道阶段外层会先收到事件。鼠标下方如果还有能朝这个方向滚动的内层 ScrollViewer，
            // 这里放行，让内层去处理；内层滚到头后外层再接管。
            if (HasNestedScrollable(sv, args))
                return;

            // ComboBox 不是 ScrollViewer，但它会在自己展开或聚焦时处理滚轮（展开时吞掉
            // 滚轮防止弹层漂移，聚焦时切换选中项）。本处理器在隧道阶段先于它执行，
            // 若不放行会把事件吞掉导致页面滚动、下拉跟随页面漂移，因此这里主动让路。
            if (HasWheelHandlingComboBox(sv, args))
                return;

            args.Handled = true;

            var delta = args.Delta;
            const double scrollAmount = 100;

            var offset = sv.Offset;
            var extent = sv.Extent;
            var viewport = sv.Viewport;
            var maxX = Math.Max(0, extent.Width - viewport.Width);
            var maxY = Math.Max(0, extent.Height - viewport.Height);
            var targetX = Math.Clamp(offset.X - delta.X * scrollAmount, 0, maxX);
            var targetY = Math.Clamp(offset.Y - delta.Y * scrollAmount, 0, maxY);
            var target = new Vector(targetX, targetY);

            var state = sv.GetValue(AnimationStateProperty);
            if (state == null)
            {
                state = new ScrollAnimationState(sv);
                sv.SetValue(AnimationStateProperty, state);
            }
            state.StartAnimation(target);
        }

        /// <summary>
        ///     从事件源往上找到 <paramref name="sv" /> 为止，中间是否存在能朝滚轮方向滚动的 ScrollViewer。
        /// </summary>
        private static bool HasNestedScrollable(ScrollViewer sv, PointerWheelEventArgs args)
        {
            for (var visual = args.Source as Visual; visual != null && visual != sv; visual = visual.GetVisualParent())
            {
                if (visual is ScrollViewer nested && CanScroll(nested, args.Delta))
                    return true;
            }

            return false;
        }

        /// <summary>
        ///     从事件源往上找到 <paramref name="sv" /> 为止，中间是否存在会消费滚轮的 ComboBox。
        ///     与 Avalonia ComboBox.OnPointerWheelChanged 的条件保持一致：
        ///     下拉展开时无条件处理滚轮；关闭时仅在持有焦点时用它切换选中项。
        /// </summary>
        private static bool HasWheelHandlingComboBox(ScrollViewer sv, PointerWheelEventArgs args)
        {
            for (var visual = args.Source as Visual; visual != null && visual != sv; visual = visual.GetVisualParent())
            {
                if (visual is ComboBox comboBox && (comboBox.IsDropDownOpen || comboBox.IsFocused))
                    return true;
            }

            return false;
        }

        private static bool CanScroll(ScrollViewer sv, Vector delta)
        {
            const double epsilon = 0.01;
            var maxX = Math.Max(0, sv.Extent.Width - sv.Viewport.Width);
            var maxY = Math.Max(0, sv.Extent.Height - sv.Viewport.Height);

            if (Math.Abs(delta.Y) > 0)
                return delta.Y < 0 ? sv.Offset.Y < maxY - epsilon : sv.Offset.Y > epsilon;

            if (Math.Abs(delta.X) > 0)
                return delta.X < 0 ? sv.Offset.X < maxX - epsilon : sv.Offset.X > epsilon;

            return false;
        }

        private class ScrollAnimationState
        {
            private readonly ScrollViewer _sv;
            private DispatcherTimer? _timer;
            private Vector _from;
            private Vector _to;
            private long _startTicks;
            private readonly long _durationTicks = TimeSpan.FromMilliseconds(300).Ticks;
            private readonly Easing _easing = new ExponentialEaseOut();
            private readonly System.Diagnostics.Stopwatch _stopwatch = System.Diagnostics.Stopwatch.StartNew();

            public ScrollAnimationState(ScrollViewer sv)
            {
                _sv = sv;
            }

            public bool IsActive => _timer != null;

            public void StartAnimation(Vector target)
            {
                _from = _sv.Offset;
                _to = target;
                _startTicks = _stopwatch.ElapsedTicks;

                if (_timer == null)
                {
                    _timer = new DispatcherTimer(TimeSpan.FromMilliseconds(16), DispatcherPriority.Render, OnTick);
                    _timer.Start();
                }
            }

            public void Stop()
            {
                _timer?.Stop();
                _timer = null;
            }

            private void OnTick(object? sender, EventArgs e)
            {
                var elapsedTicks = _stopwatch.ElapsedTicks - _startTicks;
                if (elapsedTicks >= _durationTicks)
                {
                    _sv.Offset = ClampToContent(_to);
                    _timer?.Stop();
                    _timer = null;
                    return;
                }

                var t = (double)elapsedTicks / _durationTicks;
                var easedT = _easing.Ease((float)t);
                _sv.Offset = ClampToContent(_from + (_to - _from) * easedT);
            }

            /// <summary>
            ///     动画期间布局剧变会让 extent/viewport 失真，按最新内容范围收敛目标，
            ///     避免硬写过期偏移。
            /// </summary>
            private Vector ClampToContent(Vector value)
            {
                var sv = _sv;
                var maxX = Math.Max(0, sv.Extent.Width - sv.Viewport.Width);
                var maxY = Math.Max(0, sv.Extent.Height - sv.Viewport.Height);
                return new Vector(Math.Clamp(value.X, 0, maxX), Math.Clamp(value.Y, 0, maxY));
            }
        }
    }
}
