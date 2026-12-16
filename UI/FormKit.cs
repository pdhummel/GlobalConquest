using Microsoft.Xna.Framework;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using Button = Myra.Graphics2D.UI.Button;
using HorizontalAlignment = Myra.Graphics2D.UI.HorizontalAlignment;
using Label = Myra.Graphics2D.UI.Label;
using Panel = Myra.Graphics2D.UI.Panel;
using SolidBrush = Myra.Graphics2D.Brushes.SolidBrush;
using TextBox = Myra.Graphics2D.UI.TextBox;
using Thickness = Myra.Graphics2D.Thickness;
using VerticalAlignment = Myra.Graphics2D.UI.VerticalAlignment;
using static GameConstants;

namespace GlobalConquest.UI;

/// <summary>
/// Layout helpers for the setup screens (host a game, join a game): a card, section
/// headings, hints, label/field rows, input and button styling. Look only: the screens keep
/// their own widgets, values and handlers; these helpers only place and colour them.
/// </summary>
public static class FormKit
{
    static readonly Color InputFill = new Color(13, 16, 21);
    static readonly Color SelectFill = new Color(29, 34, 43);
    static readonly Color InputBorder = new Color(74, 82, 96);
    static readonly Color SecondaryBorder = new Color(96, 106, 122);

    // Text sizes on the setup screens (kept generous for readability)
    public const int TitleSize = 30, SectionSize = 16, LabelSize = 18, HintSize = 14, FieldSize = 18, ButtonSize = 20;
    public const int RowHeight = 40;

    public static VerticalStackPanel Card(int width)
    {
        return new VerticalStackPanel
        {
            Width = width,
            HorizontalAlignment = HorizontalAlignment.Center,
            Background = new SolidBrush(Theme.MenuCard),
            Border = new SolidBrush(Theme.LineStrong),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(24, 14, 24, 16),
            Margin = new Thickness(0, 8, 0, 0),
        };
    }

    public static Label Title(Label label, string text)
    {
        label.Text = text;
        if (Theme.Heading(TitleSize) != null) label.Font = Theme.Heading(TitleSize);
        label.TextColor = Theme.Text;
        return label;
    }

    public static Label Section(string text, int topGap = 6)
    {
        var label = new Label { Text = text, TextColor = Theme.Accent, Margin = new Thickness(0, topGap, 0, 2) };
        if (Theme.Heading(SectionSize) != null) label.Font = Theme.Heading(SectionSize);
        return label;
    }

    public static Label Hint(string text)
    {
        var label = new Label { Text = text, TextColor = Theme.Muted };
        if (Theme.Body(HintSize) != null) label.Font = Theme.Body(HintSize);
        return label;
    }

    /// <summary>A field's label with a short hint beside it (or under it).</summary>
    public static Widget WithHint(Label label, string hint, bool below = false)
    {
        label.RemoveFromParent();
        label.Visible = true;
        label.HorizontalAlignment = HorizontalAlignment.Left;
        label.VerticalAlignment = VerticalAlignment.Center;
        if (Theme.Body(LabelSize) != null) label.Font = Theme.Body(LabelSize);
        Label h = Hint(hint);
        if (below)
        {
            var stack = new VerticalStackPanel { VerticalAlignment = VerticalAlignment.Center };
            stack.Widgets.Add(label);
            stack.Widgets.Add(h);
            return stack;
        }
        h.VerticalAlignment = VerticalAlignment.Center;
        var row = new HorizontalStackPanel { Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
        row.Widgets.Add(label);
        row.Widgets.Add(h);
        return row;
    }

    /// <summary>One row: label on the left, field on the right.</summary>
    public static Panel Row(int width, Widget label, Widget field, int height = RowHeight)
    {
        if (label is Label plain && Theme.Body(LabelSize) != null)
            plain.Font = Theme.Body(LabelSize);
        var panel = new Panel { Width = width, Height = height };
        label.RemoveFromParent();
        field.RemoveFromParent();
        label.Visible = true;
        field.Visible = true;
        label.HorizontalAlignment = HorizontalAlignment.Left;
        label.VerticalAlignment = VerticalAlignment.Center;
        field.HorizontalAlignment = HorizontalAlignment.Right;
        field.VerticalAlignment = VerticalAlignment.Center;
        panel.Widgets.Add(label);
        panel.Widgets.Add(field);
        return panel;
    }

    /// <summary>Several fields side by side (for example map width and height).</summary>
    public static HorizontalStackPanel Inline(params Widget[] widgets)
    {
        var row = new HorizontalStackPanel { Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
        foreach (Widget w in widgets)
        {
            w.RemoveFromParent();
            w.Visible = true;
            w.VerticalAlignment = VerticalAlignment.Center;
            w.HorizontalAlignment = HorizontalAlignment.Left;
            row.Widgets.Add(w);
        }
        return row;
    }

    public static void Input(TextBox textBox, int width)
    {
        textBox.Width = width;
        textBox.Background = new SolidBrush(InputFill);
        textBox.Border = new SolidBrush(InputBorder);
        textBox.BorderThickness = new Thickness(1);
        textBox.Padding = new Thickness(8, 3, 8, 3);
        if (Theme.Body(FieldSize) != null) textBox.Font = Theme.Body(FieldSize);
    }

    public static void Select(ComboView combo, int width)
    {
        combo.Width = width;
        combo.Background = new SolidBrush(SelectFill);
        combo.Border = new SolidBrush(InputBorder);
        combo.BorderThickness = new Thickness(1);
        if (Theme.Body(FieldSize) != null)
        {
            foreach (Widget item in combo.Widgets)
                if (item is Label choice)
                    choice.Font = Theme.Body(FieldSize);
            // The picker shows its current value on a private button inside Myra's ComboView;
            // give that button's text the same size. Skipped quietly if Myra ever changes.
            try
            {
                var field = typeof(ComboView).GetField("_button",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (field?.GetValue(combo) is ContentControl shown)
                    setFont(shown.Content, Theme.Body(FieldSize)!);
            }
            catch (Exception ex)
            {
                Globals.Log("FormKit.Select(): " + ex.Message);
            }
        }
    }

    static void setFont(Widget? widget, FontStashSharp.SpriteFontBase font)
    {
        switch (widget)
        {
            case Label label:
                label.Font = font;
                break;
            case ContentControl content:
                setFont(content.Content, font);
                break;
            case Container container:
                foreach (Widget child in container.Widgets)
                    setFont(child, font);
                break;
        }
    }

    public static void Button(Button button, string text, bool primary)
    {
        button.Background = new SolidBrush(primary ? Theme.MenuSelect : Color.White * 0.06f);
        button.Border = primary ? null : new SolidBrush(SecondaryBorder);
        button.BorderThickness = new Thickness(primary ? 0 : 1);
        button.Padding = new Thickness(22, 8, 22, 6);
        if (button.Content is Label label)
        {
            label.Text = text;
            label.Width = null;
            label.Border = null;
            label.BorderThickness = new Thickness(0);
            label.TextColor = Color.White;
            if (Theme.Heading(ButtonSize) != null) label.Font = Theme.Heading(ButtonSize);
        }
    }

    /// <summary>
    /// Give every text box, picker and button inside a pop-up window the setup-screen look.
    /// Only fill, border and padding change: texts, widths and text colours (for example the
    /// gold highlight on a build button) stay as the window set them.
    /// </summary>
    /// <summary>
    /// Visual only: turns a message box made as a window with only a title (the message) into a
    /// card: the message as body text, an accent line on top and, if asked, an OK button that
    /// closes it. The window is shown and closed exactly as before.
    /// </summary>
    public static void MessageCard(Window window, bool withOk)
    {
        string message = window.Title ?? "";
        window.Title = "";
        window.MinWidth = 340;
        window.Border = new SolidBrush(Theme.Accent);
        window.BorderThickness = new Thickness(0, 3, 0, 0);
        VerticalStackPanel body = new VerticalStackPanel { Spacing = 12, Padding = new Thickness(18, 4, 18, 14) };
        Label text = new Label { Text = message, Wrap = true, MaxWidth = 460, TextColor = Theme.Text };
        if (Theme.BodySemi(17) != null) text.Font = Theme.BodySemi(17);
        body.Widgets.Add(text);
        if (withOk)
        {
            Button ok = new Button
            {
                Id = "okButton",
                Content = new Label { Text = "OK", HorizontalAlignment = HorizontalAlignment.Center },
                Width = 110,
                HorizontalAlignment = HorizontalAlignment.Right,
            };
            ok.Click += (s, a) => window.Close();
            body.Widgets.Add(ok);
        }
        window.Content = body;
        Restyle(body);
    }

    /// <summary>
    /// Visual only: gives Myra's built-in dialogs (the Save / Load file browser) the same look as
    /// the game's own windows: themed inputs and buttons, OK as the main button, an accent line
    /// on top. What the dialog does is unchanged.
    /// </summary>
    public static void ThemeDialog(Dialog dialog)
    {
        dialog.Border = new SolidBrush(Theme.Accent);
        dialog.BorderThickness = new Thickness(0, 3, 0, 0);
        Restyle(dialog.Content);
        if (dialog.ButtonOk != null)
        {
            dialog.ButtonOk.Background = new SolidBrush(Theme.MenuSelect);
            dialog.ButtonOk.Border = null;
            dialog.ButtonOk.BorderThickness = new Thickness(0);
            dialog.ButtonOk.Padding = new Thickness(14, 3, 14, 2);
        }
        if (dialog.ButtonCancel != null)
        {
            Restyle(dialog.ButtonCancel);
            dialog.ButtonCancel.Padding = new Thickness(14, 3, 14, 2);
        }
    }

    public static void Restyle(Widget? widget)
    {
        switch (widget)
        {
            case null:
                return;
            case TextBox textBox:
                textBox.Background = new SolidBrush(InputFill);
                textBox.Border = new SolidBrush(InputBorder);
                textBox.BorderThickness = new Thickness(1);
                textBox.Padding = new Thickness(6, 2, 6, 2);
                return;
            case ComboView combo:
                combo.Background = new SolidBrush(SelectFill);
                combo.Border = new SolidBrush(InputBorder);
                combo.BorderThickness = new Thickness(1);
                return;
            case Button button:
                bool primary = "okButton".Equals(button.Id);
                button.Background = new SolidBrush(primary ? Theme.MenuSelect : Color.White * 0.06f);
                button.Border = primary ? null : new SolidBrush(SecondaryBorder);
                button.BorderThickness = new Thickness(primary ? 0 : 1);
                button.Padding = new Thickness(8, 3, 8, 2);
                if (button.Content is Label label)
                {
                    label.Border = null;
                    label.BorderThickness = new Thickness(0);
                    label.HorizontalAlignment = HorizontalAlignment.Center;
                }
                return;
            case ContentControl content:
                Restyle(content.Content);
                return;
            case Container container:
                foreach (Widget child in container.Widgets)
                    Restyle(child);
                return;
        }
    }

    /// <summary>One plain-English line saying what an execution mode does.</summary>
    public static string ExecutionHint(string? mode)
    {
        if (EXECUTION_QUORUM.Equals(mode)) return "Each turn runs when the human players press Execute.";
        if (EXECUTION_IMMEDIATE.Equals(mode)) return "Each turn runs as soon as any player presses Execute.";
        if (EXECUTION_TIMED.Equals(mode)) return "Turns run on their own when the Seconds countdown ends.";
        if (EXECUTION_GRACE.Equals(mode)) return "Countdown of Seconds starts when someone presses Execute.";
        return "";
    }

    /// <summary>Style a label as the small grey line under a picker.</summary>
    public static void HintStyle(Label label)
    {
        label.TextColor = Theme.Muted;
        if (Theme.Body(HintSize) != null) label.Font = Theme.Body(HintSize);
    }

    /// <summary>Thin line above the buttons.</summary>
    public static Panel Divider(int width)
    {
        return new Panel { Width = width, Height = 1, Background = new SolidBrush(Theme.Line), Margin = new Thickness(0, 12, 0, 12) };
    }

    /// <summary>Back and continue buttons, right-aligned.</summary>
    public static HorizontalStackPanel Buttons(Button secondary, Button primary)
    {
        var row = new HorizontalStackPanel { Spacing = 10, HorizontalAlignment = HorizontalAlignment.Right };
        secondary.RemoveFromParent();
        primary.RemoveFromParent();
        secondary.Visible = true;
        primary.Visible = true;
        row.Widgets.Add(secondary);
        row.Widgets.Add(primary);
        return row;
    }
}
