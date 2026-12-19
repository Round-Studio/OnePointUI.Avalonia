using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using OnePointUI.Avalonia.Styling.Controls.OnePointControls;

namespace OnePointUI.Avalonia.Helpers;

internal sealed class TextBoxContextFlyout : MenuFlyout
{
    private int _request;

    protected override bool ShowAtCore(Control target, bool showAtPointer)
    {
        if (target is not TextBox box) return false;

        var request = ++_request;
        var clipboard = TopLevel.GetTopLevel(box)?.Clipboard;
        if (!box.CanPaste || clipboard is null)
            return ShowMenu(box, showAtPointer, false);

        var hasText = HasTextAsync(clipboard);
        if (hasText.IsCompletedSuccessfully)
            return ShowMenu(box, showAtPointer, hasText.Result);

        _ = ShowWhenReadyAsync();
        return true;

        async Task ShowWhenReadyAsync()
        {
            var canPaste = await hasText;
            // 主题菜单由多个输入框共享，忽略已经过时的剪贴板查询。
            if (request == _request && box.IsFocused && box.ContextFlyout == this)
                ShowMenu(box, showAtPointer, canPaste);
        }
    }

    private static async Task<bool> HasTextAsync(IClipboard clipboard)
    {
        try
        {
            return (await clipboard.GetDataFormatsAsync()).Contains(DataFormat.Text);
        }
        catch (Exception)
        {
            // 剪贴板被其他程序占用时，其余编辑操作仍然可用。
            return false;
        }
    }

    private bool ShowMenu(TextBox box, bool showAtPointer, bool hasText)
    {
        var keys = Application.Current?.PlatformSettings?.HotkeyConfiguration;
        Items.Clear();
        AddAction(box, "Shared.Action.Undo", "撤销", "\uE7A7", keys?.Undo.FirstOrDefault(),
            b => !b.IsReadOnly && b.CanUndo, b => b.Undo());
        AddAction(box, "Shared.Action.Redo", "重做", "\uE7A6", keys?.Redo.FirstOrDefault(),
            b => !b.IsReadOnly && b.CanRedo, b => b.Redo());

        var historyCount = Items.Count;
        AddAction(box, "Shared.Action.Cut", "剪切", "\uE8C6", TextBox.CutGesture,
            b => b.PasswordChar == default && b.CanCut, b => b.Cut());
        AddAction(box, "Shared.Action.Copy", "复制", "\uE8C8", TextBox.CopyGesture,
            b => b.PasswordChar == default && b.CanCopy, b => b.Copy());
        if (hasText)
            AddAction(box, "Shared.Action.Paste", "粘贴", "\uE77F", TextBox.PasteGesture,
                b => b.CanPaste, b => b.Paste());
        AddAction(box, "Shared.Action.Delete", "删除", "\uE74D", new KeyGesture(Key.Delete),
            b => !b.IsReadOnly && b.SelectionStart != b.SelectionEnd, b => b.SelectedText = string.Empty);

        var editCount = Items.Count;
        AddAction(box, "Shared.Action.SelectAll", "全选", "\uE8B3", keys?.SelectAll.FirstOrDefault(),
            b => Math.Abs(b.SelectionEnd - b.SelectionStart) < (b.Text?.Length ?? 0), b => b.SelectAll());

        if (editCount > historyCount && Items.Count > editCount)
            Items.Insert(editCount, new Separator());
        if (historyCount > 0 && Items.Count > historyCount)
            Items.Insert(historyCount, new Separator());

        return Items.Count > 0 && base.ShowAtCore(box, showAtPointer);
    }

    private void AddAction(TextBox box, string resourceKey, string fallback, string glyph, KeyGesture? gesture,
        Func<TextBox, bool> canExecute, Action<TextBox> execute)
    {
        if (!canExecute(box)) return;

        var item = new MenuItem
        {
            Header = box.TryFindResource(resourceKey, out var value) && value is string text ? text : fallback,
            Icon = new FontIcon { Glyph = glyph, FontSize = 16 },
            InputGesture = gesture
        };
        item.Click += (_, _) =>
        {
            if (Target is TextBox current && canExecute(current))
                execute(current);
        };
        Items.Add(item);
    }
}
