/*
 * BedrockBoot - A launcher for Minecraft Bedrock Edition.
 * Copyright (C) 2025-2026 Round-Studio
 *
 * This program is free software: you can redistribute it and/or modify
 * it under the terms of the GNU General Public License as published by
 * the Free Software Foundation, either version 3 of the License, or
 * (at your option) any later version.
 *
 * This program is distributed in the hope that it will be useful,
 * but WITHOUT ANY WARRANTY; without even the implied warranty of
 * MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
 * GNU General Public License for more details.
 *
 * You should have received a copy of the GNU General Public License
 * along with this program.  If not, see <https://www.gnu.org/licenses/>.
 */

using System;
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace OnePointUI.Avalonia.Styling.Controls.OnePointControls;

/// <summary>
///     不定进度条里来回滑动的指示条。与 <see cref="ProgressRing" /> 同理不使用样式动画：
///     INFINITE 关键帧动画在 UI 线程洪峰（如下载进度高频回调）下会永久饿死，条子停在某一帧
///     不再移动。改用 DispatcherTimer + Stopwatch 按真实时间插值，洪峰过后自动续播。
///     运动轨迹与原关键帧一致：在 <see cref="MoveStartMs" /> 前停在起点，到 <see cref="MoveEndMs" />
///     时到达终点，途中按三次贝塞尔 (0.4,0)-(0.6,1) 缓动，每 2 秒一轮。
/// </summary>
public class IndeterminateIndicator : Border
{
    public static readonly StyledProperty<double> StartPositionProperty =
        AvaloniaProperty.Register<IndeterminateIndicator, double>(nameof(StartPosition));

    public static readonly StyledProperty<double> EndPositionProperty =
        AvaloniaProperty.Register<IndeterminateIndicator, double>(nameof(EndPosition));

    public static readonly StyledProperty<double> MoveStartMsProperty =
        AvaloniaProperty.Register<IndeterminateIndicator, double>(nameof(MoveStartMs));

    public static readonly StyledProperty<double> MoveEndMsProperty =
        AvaloniaProperty.Register<IndeterminateIndicator, double>(nameof(MoveEndMs), 1500);

    public static readonly StyledProperty<bool> IsRunningProperty =
        AvaloniaProperty.Register<IndeterminateIndicator, bool>(nameof(IsRunning));

    public static readonly StyledProperty<Orientation> OrientationProperty =
        AvaloniaProperty.Register<IndeterminateIndicator, Orientation>(nameof(Orientation), Orientation.Horizontal);

    private const double DurationMs = 2000;

    private readonly TranslateTransform _transform = new();
    private DispatcherTimer? _timer;
    private Stopwatch? _stopwatch;

    public double StartPosition
    {
        get => GetValue(StartPositionProperty);
        set => SetValue(StartPositionProperty, value);
    }

    public double EndPosition
    {
        get => GetValue(EndPositionProperty);
        set => SetValue(EndPositionProperty, value);
    }

    /// <summary>一轮内开始移动的时刻（毫秒）。</summary>
    public double MoveStartMs
    {
        get => GetValue(MoveStartMsProperty);
        set => SetValue(MoveStartMsProperty, value);
    }

    /// <summary>一轮内到达终点的时刻（毫秒）。</summary>
    public double MoveEndMs
    {
        get => GetValue(MoveEndMsProperty);
        set => SetValue(MoveEndMsProperty, value);
    }

    /// <summary>宿主进度条处于不定态时为 true；为 false 时停在起点且不计时。</summary>
    public bool IsRunning
    {
        get => GetValue(IsRunningProperty);
        set => SetValue(IsRunningProperty, value);
    }

    public Orientation Orientation
    {
        get => GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    public IndeterminateIndicator()
    {
        RenderTransform = _transform;
    }

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        UpdateTimer();
    }

    protected override void OnUnloaded(RoutedEventArgs e)
    {
        base.OnUnloaded(e);
        UpdateTimer();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == IsRunningProperty)
        {
            UpdateTimer();
        }
        else if (change.Property == StartPositionProperty || change.Property == EndPositionProperty ||
                 change.Property == OrientationProperty)
        {
            UpdatePosition();
        }
    }

    private bool ShouldRun => IsRunning && IsLoaded;

    private void UpdateTimer()
    {
        if (!ShouldRun)
        {
            _timer?.Stop();
            UpdatePosition();
            return;
        }

        _stopwatch ??= new Stopwatch();
        _stopwatch.Restart();
        if (_timer != null)
        {
            if (!_timer.IsEnabled) _timer.Start();
            return;
        }

        // Render 优先级：低于常规输入/布局回调，UI 线程繁忙时动画帧主动让路，
        // 空闲恢复后按 Stopwatch 真实时间对齐相位，不会出现“停在同一帧”
        _timer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(16) };
        _timer.Tick += (_, _) => UpdatePosition();
        _timer.Start();
    }

    private void UpdatePosition()
    {
        var start = StartPosition;
        double offset;
        if (ShouldRun && _stopwatch != null)
        {
            // 祖先不可见时不动，计时照走，重新可见时相位仍然正确
            if (!IsEffectivelyVisible) return;

            var time = _stopwatch.ElapsedMilliseconds % DurationMs;
            var span = MoveEndMs - MoveStartMs;
            var local = span <= 0 ? 1 : Math.Clamp((time - MoveStartMs) / span, 0, 1);
            offset = start + (EndPosition - start) * Ease(local);
        }
        else
        {
            offset = start;
        }

        if (Orientation == Orientation.Horizontal)
        {
            _transform.X = offset;
            _transform.Y = 0;
        }
        else
        {
            _transform.X = 0;
            _transform.Y = offset;
        }
    }

    // 三次贝塞尔 (0.4,0)-(0.6,1)：先对 x(t) = t 反解参数，再取 y(t)
    private static double Ease(double t)
    {
        const double x1 = 0.4;
        const double x2 = 0.6;

        var u = t;
        for (var i = 0; i < 8; i++)
        {
            var residual = Bezier(u, x1, x2) - t;
            if (Math.Abs(residual) < 1e-5) break;

            var derivative = 3 * (1 - u) * (1 - u) * x1 + 6 * (1 - u) * u * (x2 - x1) + 3 * u * u * (1 - x2);
            if (Math.Abs(derivative) < 1e-6) break;

            u = Math.Clamp(u - residual / derivative, 0, 1);
        }

        return Bezier(u, 0, 1);
    }

    private static double Bezier(double t, double p1, double p2) =>
        3 * (1 - t) * (1 - t) * t * p1 + 3 * (1 - t) * t * t * p2 + t * t * t;
}
