using System;
using System.Collections.Generic;
using Godot;

namespace MaxGodotUI;

/// <summary>Layout and interactions for data-driven forms. The host supplies all text and resources.</summary>
public static class UiForms
{
    public static HBoxContainer LabeledRow(Control parent, string labelText, Control editorControl, float labelWidth = 150f)
    {
        var row = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        row.AddThemeConstantOverride("separation", 8);
        var lbl = new Label
        {
            Text = labelText,
            CustomMinimumSize = new Vector2(labelWidth, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        row.AddChild(lbl);
        editorControl.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        row.AddChild(editorControl);
        parent.AddChild(row);
        return row;
    }

    public static void ClearChildren(Node parent)
    {
        for (int i = parent.GetChildCount() - 1; i >= 0; i--)
        {
            var child = parent.GetChild(i);
            parent.RemoveChild(child);
            child.QueueFree();
        }
    }

    public static OptionButton EnumDropdown<TEnum>(TEnum current, Action<TEnum> onChanged) where TEnum : struct, Enum
    {
        var btn = new OptionButton();
        var values = Enum.GetValues<TEnum>();
        int selected = 0;
        for (int i = 0; i < values.Length; i++)
        {
            btn.AddItem(values[i].ToString(), i);
            if (EqualityComparer<TEnum>.Default.Equals(values[i], current))
                selected = i;
        }
        btn.Selected = selected;
        btn.ItemSelected += idx => onChanged(values[(int)idx]);
        return btn;
    }

    public static SpinBox IntSpin(int value, int min, int max, Action<int> onChanged)
    {
        var spin = new SpinBox
        {
            MinValue = min,
            MaxValue = max,
            Step = 1,
            Value = value,
            CustomMinimumSize = new Vector2(96, 0)
        };
        spin.ValueChanged += v => onChanged((int)Math.Round(v));
        return spin;
    }

    public static SpinBox DoubleSpin(double value, double min, double max, double step, Action<double> onChanged)
    {
        var spin = new SpinBox
        {
            MinValue = min,
            MaxValue = max,
            Step = step,
            Value = value,
            CustomMinimumSize = new Vector2(108, 0)
        };
        spin.ValueChanged += v => onChanged(Math.Round(v, 4));
        return spin;
    }

    public static Control TexturePicker(Control dialogOwner, string initialPath, Action<string> onChanged,
        string directory, string[] filters, Vector2 previewSize, string placeholder, string browseText)
    {
        var box = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        box.AddThemeConstantOverride("separation", 6);

        var row = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        row.AddThemeConstantOverride("separation", 6);
        var pathEdit = new LineEdit
        {
            Text = initialPath,
            PlaceholderText = placeholder,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
        };
        var browseBtn = new Button { Text = browseText };
        row.AddChild(pathEdit);
        row.AddChild(browseBtn);
        box.AddChild(row);

        var preview = new TextureRect
        {
            CustomMinimumSize = previewSize,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered
        };
        box.AddChild(preview);

        void RefreshPreview(string p)
        {
            preview.Texture = !string.IsNullOrWhiteSpace(p) && ResourceLoader.Exists(p)
                ? ResourceLoader.Load<Texture2D>(p)
                : null;
        }

        RefreshPreview(initialPath);
        pathEdit.TextChanged += txt =>
        {
            RefreshPreview(txt.Trim());
            onChanged(txt.Trim());
        };
        browseBtn.Pressed += () =>
        {
            var dlg = new FileDialog
            {
                FileMode = FileDialog.FileModeEnum.OpenFile,
                Access = FileDialog.AccessEnum.Resources,
                CurrentDir = directory,
                Filters = filters
            };
            dialogOwner.AddChild(dlg);
            dlg.FileSelected += selected =>
            {
                pathEdit.Text = selected;
                RefreshPreview(selected);
                onChanged(selected);
                dlg.QueueFree();
            };
            dlg.Canceled += () => dlg.QueueFree();
            dlg.PopupCentered(new Vector2I(820, 540));
        };

        return box;
    }

    public static Button ActionButton(Control row, string text, Action pressed)
    {
        var button = new Button { Text = text, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        button.Pressed += pressed;
        row.AddChild(button);
        return button;
    }

    public static AcceptDialog Message(Node owner, string title, string message, Action? confirm = null)
    {
        AcceptDialog dialog = confirm == null ? new AcceptDialog() : new ConfirmationDialog();
        dialog.Title = title;
        dialog.DialogText = message;
        owner.AddChild(dialog);
        dialog.Confirmed += () => { dialog.QueueFree(); confirm?.Invoke(); };
        dialog.Canceled += dialog.QueueFree;
        dialog.PopupCentered();
        return dialog;
    }

    public static bool Matches(string query, params string[] fields)
        => string.IsNullOrEmpty(query) || Array.Exists(fields, f => f.Contains(query, StringComparison.OrdinalIgnoreCase));

    /// <summary>Rebuild items, retaining the selected key or selecting the first available row.</summary>
    public static string? Populate(ItemList list, string? selected, List<int> indices,
        IEnumerable<(int Index, string Key, string Text)> rows)
    {
        list.Clear();
        indices.Clear();
        int match = -1;
        string? first = null;
        foreach (var (index, key, label) in rows)
        {
            first ??= key;
            if (key == selected) match = indices.Count;
            indices.Add(index);
            list.AddItem(label);
        }
        if (indices.Count > 0) list.Select(Math.Max(0, match));
        return match >= 0 ? selected : first;
    }
}
