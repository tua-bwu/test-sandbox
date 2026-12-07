using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace RichTextEditorTest;

public partial class EditorWindow : Window
{
    private static readonly double[] FontSizes =
        { 8, 9, 10, 10.5, 11, 12, 14, 16, 18, 20, 22, 24, 28, 36, 48, 72 };

    private readonly List<ColorItem> _colors = new()
    {
        new ColorItem("黒", Brushes.Black),
        new ColorItem("赤", Brushes.Red),
        new ColorItem("緑", Brushes.Lime),
        new ColorItem("青", Brushes.Blue),
        new ColorItem("オレンジ", Brushes.Orange),
        new ColorItem("紫", Brushes.Purple),
        new ColorItem("灰色", Brushes.Gray),
    };

    // true の間は「選択変化に合わせて表示を更新するだけ」で書式は適用しない
    private bool _initializing = true;

    public EditorWindow(byte[] initialContent)
    {
        InitializeComponent();

        RichTextCopy.Load(Editor.Document, initialContent);

        FontFamilyBox.ItemsSource = Fonts.SystemFontFamilies;
        FontSizeBox.ItemsSource = FontSizes;
        ColorBox.ItemsSource = _colors;

        _initializing = false;
        SyncToolbar();
    }

    /// <summary>ダイアログの内容を取り出す（OK後にメイン側が使う）。</summary>
    public byte[] GetContent() => RichTextCopy.Save(Editor.Document);

    // ---- 書式適用 ----------------------------------------------------------

    private void ApplyProperty(DependencyProperty property, object value)
    {
        Editor.Selection.ApplyPropertyValue(property, value);
    }

    private void FontFamilyBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_initializing || FontFamilyBox.SelectedItem is not FontFamily family) return;
        ApplyProperty(TextElement.FontFamilyProperty, family);
        Editor.Focus();
    }

    private void FontSizeBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_initializing || FontSizeBox.SelectedItem is not double size) return;
        ApplyProperty(TextElement.FontSizeProperty, size);
    }

    private void FontSizeBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            ApplyFontSizeFromText();
            Editor.Focus();
            e.Handled = true;
        }
    }

    private void FontSizeBox_LostFocus(object sender, RoutedEventArgs e)
    {
        ApplyFontSizeFromText();
    }

    // 数字と小数点だけ入力を許す
    private void FontSizeBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        e.Handled = !e.Text.All(c => char.IsDigit(c) || c == '.');
    }

    private void ApplyFontSizeFromText()
    {
        if (_initializing) return;

        if (double.TryParse(FontSizeBox.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var size)
            && size >= 1 && size <= 400)
        {
            ApplyProperty(TextElement.FontSizeProperty, size);
        }
        else
        {
            // 不正な値は表示を元に戻す
            SyncToolbar();
        }
    }

    private void IncreaseSize_Click(object sender, RoutedEventArgs e)
    {
        EditingCommands.IncreaseFontSize.Execute(null, Editor);
        SyncToolbar();
    }

    private void DecreaseSize_Click(object sender, RoutedEventArgs e)
    {
        EditingCommands.DecreaseFontSize.Execute(null, Editor);
        SyncToolbar();
    }

    private void Bold_Click(object sender, RoutedEventArgs e)
    {
        EditingCommands.ToggleBold.Execute(null, Editor);
        SyncToolbar();
    }

    private void Italic_Click(object sender, RoutedEventArgs e)
    {
        EditingCommands.ToggleItalic.Execute(null, Editor);
        SyncToolbar();
    }

    private void Underline_Click(object sender, RoutedEventArgs e)
    {
        EditingCommands.ToggleUnderline.Execute(null, Editor);
        SyncToolbar();
    }

    private void ColorBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_initializing || ColorBox.SelectedItem is not ColorItem color) return;
        ApplyProperty(TextElement.ForegroundProperty, color.Brush);
        Editor.Focus();
    }

    // ---- 元に戻す／やり直し ------------------------------------------------

    private void Undo_Click(object sender, RoutedEventArgs e)
    {
        ApplicationCommands.Undo.Execute(null, Editor);
    }

    private void Redo_Click(object sender, RoutedEventArgs e)
    {
        ApplicationCommands.Redo.Execute(null, Editor);
    }

    // ---- OK／キャンセル ----------------------------------------------------

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }

    // ---- 表示の同期（カーソル位置の書式をツールバーに反映） -----------------

    private void Editor_SelectionChanged(object sender, RoutedEventArgs e)
    {
        SyncToolbar();
    }

    private void SyncToolbar()
    {
        var wasInitializing = _initializing;
        _initializing = true;   // 表示更新中は書式を適用しない
        try
        {
            var sel = Editor.Selection;

            BoldBtn.IsChecked =
                sel.GetPropertyValue(TextElement.FontWeightProperty) is FontWeight w && w == FontWeights.Bold;

            ItalicBtn.IsChecked =
                sel.GetPropertyValue(TextElement.FontStyleProperty) is FontStyle s && s == FontStyles.Italic;

            UnderlineBtn.IsChecked =
                sel.GetPropertyValue(Inline.TextDecorationsProperty) is TextDecorationCollection td && td.Count > 0;

            if (sel.GetPropertyValue(TextElement.FontFamilyProperty) is FontFamily ff)
            {
                FontFamilyBox.SelectedItem =
                    Fonts.SystemFontFamilies.FirstOrDefault(f => f.Source == ff.Source);
            }

            if (sel.GetPropertyValue(TextElement.FontSizeProperty) is double size)
            {
                FontSizeBox.Text = size.ToString(CultureInfo.InvariantCulture);
            }

            if (sel.GetPropertyValue(TextElement.ForegroundProperty) is SolidColorBrush brush)
            {
                ColorBox.SelectedItem =
                    _colors.FirstOrDefault(c => c.Brush is SolidColorBrush cb && cb.Color == brush.Color);
            }
        }
        finally
        {
            _initializing = wasInitializing;
        }
    }
}

/// <summary>文字色の選択肢（表示名と色）。</summary>
public record ColorItem(string Name, Brush Brush);
