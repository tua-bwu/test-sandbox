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

    // ツールバーで扱う書式プロパティ（入力文字に引き継ぐもの）
    private static readonly DependencyProperty[] FormatProperties =
    {
        TextElement.FontFamilyProperty,
        TextElement.FontSizeProperty,
        TextElement.FontWeightProperty,
        TextElement.FontStyleProperty,
        Inline.TextDecorationsProperty,
        TextElement.ForegroundProperty,
    };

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

    // カーソルだけの状態で指定された書式。次に入力する文字から反映される（Word と同じ）
    private readonly Dictionary<DependencyProperty, object> _pending = new();
    private TextPointer _pendingAt;

    // true の間は表示更新だけ行い、書式は適用しない
    private bool _initializing = true;
    // 入力用の Run を挿入している間は選択変化による後始末をしない
    private bool _inserting;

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

    // ---- 書式の取得・適用 ----------------------------------------------------

    /// <summary>
    /// 今の書式の値。カーソルだけの状態では次の入力に使う値（保留中の書式）を優先し、
    /// 値が無い場合は既定値を返す。
    /// </summary>
    private object Effective(DependencyProperty property)
    {
        if (_pending.TryGetValue(property, out var pending)) return pending;

        var raw = Editor.Selection.GetPropertyValue(property);
        if (raw == null || raw == DependencyProperty.UnsetValue) return Fallback(property);
        return raw;
    }

    private object Fallback(DependencyProperty property)
    {
        if (property == TextElement.FontWeightProperty) return FontWeights.Normal;
        if (property == TextElement.FontStyleProperty) return FontStyles.Normal;
        if (property == Inline.TextDecorationsProperty) return new TextDecorationCollection();
        if (property == TextElement.ForegroundProperty) return Brushes.Black;
        if (property == TextElement.FontFamilyProperty) return Editor.FontFamily;
        if (property == TextElement.FontSizeProperty) return Editor.FontSize;
        return null;
    }

    private void ApplyProperty(DependencyProperty property, object value)
    {
        if (Editor.Selection.IsEmpty)
        {
            // 文字を選んでいないときは、次の入力から反映させる
            _pending[property] = value;
            _pendingAt = Editor.CaretPosition;
        }
        else
        {
            Editor.Selection.ApplyPropertyValue(property, value);
        }
        SyncToolbar();
    }

    // ---- 入力（保留中の書式を次の文字に付ける） --------------------------------

    private void Editor_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        if (_pending.Count == 0 || !Editor.Selection.IsEmpty || string.IsNullOrEmpty(e.Text)) return;

        e.Handled = true;

        // 今のカーソル位置の書式を引き継ぎ、保留中の変更を上から重ねる
        var values = FormatProperties.ToDictionary(p => p, p => Effective(p));

        var run = new Run(e.Text, Editor.CaretPosition);
        foreach (var property in FormatProperties)
        {
            run.SetValue(property, values[property]);
        }

        _inserting = true;
        try
        {
            Editor.CaretPosition = run.ContentEnd;
            _pendingAt = Editor.CaretPosition;
        }
        finally
        {
            _inserting = false;
        }
    }

    // ---- フォント・サイズ・色 ----------------------------------------------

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
        Editor.Focus();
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
            // 変わっていなければ触らない（選択範囲の混在した書式を壊さないため）
            if (Effective(TextElement.FontSizeProperty) is double current && Math.Abs(current - size) < 0.001)
                return;

            ApplyProperty(TextElement.FontSizeProperty, size);
        }
        else
        {
            SyncToolbar();   // 不正な値は元の表示に戻す
        }
    }

    private void IncreaseSize_Click(object sender, RoutedEventArgs e) => StepFontSize(+1);

    private void DecreaseSize_Click(object sender, RoutedEventArgs e) => StepFontSize(-1);

    private void StepFontSize(int direction)
    {
        var current = Effective(TextElement.FontSizeProperty) is double d ? d : Editor.FontSize;
        var next = direction > 0
            ? FontSizes.FirstOrDefault(s => s > current)
            : FontSizes.LastOrDefault(s => s < current);

        if (next > 0) ApplyProperty(TextElement.FontSizeProperty, next);
    }

    // B / I / U：ボタンの押下後の状態（ToggleButton が自動で切り替える）を書式にする
    private void Bold_Click(object sender, RoutedEventArgs e)
    {
        if (Editor.Selection.IsEmpty)
            ApplyProperty(TextElement.FontWeightProperty, BoldBtn.IsChecked == true ? FontWeights.Bold : FontWeights.Normal);
        else
            EditingCommands.ToggleBold.Execute(null, Editor);
        SyncToolbar();
    }

    private void Italic_Click(object sender, RoutedEventArgs e)
    {
        if (Editor.Selection.IsEmpty)
            ApplyProperty(TextElement.FontStyleProperty, ItalicBtn.IsChecked == true ? FontStyles.Italic : FontStyles.Normal);
        else
            EditingCommands.ToggleItalic.Execute(null, Editor);
        SyncToolbar();
    }

    private void Underline_Click(object sender, RoutedEventArgs e)
    {
        if (Editor.Selection.IsEmpty)
            ApplyProperty(Inline.TextDecorationsProperty,
                UnderlineBtn.IsChecked == true ? TextDecorations.Underline : new TextDecorationCollection());
        else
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

    // ---- OK ----------------------------------------------------------------

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }

    // ---- カーソル位置の書式をツールバーへ反映 ------------------------------

    private void Editor_SelectionChanged(object sender, RoutedEventArgs e)
    {
        if (_inserting) return;

        // カーソルを別の場所へ動かしたら、保留中の書式は捨てる（Word と同じ）
        if (!Editor.Selection.IsEmpty || _pendingAt == null || _pendingAt.CompareTo(Editor.CaretPosition) != 0)
        {
            _pending.Clear();
        }

        SyncToolbar();
    }

    private void SyncToolbar()
    {
        var wasInitializing = _initializing;
        _initializing = true;   // 表示更新中は書式を適用しない
        try
        {
            BoldBtn.IsChecked = Effective(TextElement.FontWeightProperty) is FontWeight fw && fw == FontWeights.Bold;
            ItalicBtn.IsChecked = Effective(TextElement.FontStyleProperty) is FontStyle fs && fs == FontStyles.Italic;
            UnderlineBtn.IsChecked = Effective(Inline.TextDecorationsProperty) is TextDecorationCollection td && td.Count > 0;

            if (Effective(TextElement.FontFamilyProperty) is FontFamily ff)
            {
                FontFamilyBox.SelectedItem =
                    Fonts.SystemFontFamilies.FirstOrDefault(f => f.Source == ff.Source);
            }

            if (Effective(TextElement.FontSizeProperty) is double size)
            {
                FontSizeBox.Text = size.ToString(CultureInfo.InvariantCulture);
            }

            if (Effective(TextElement.ForegroundProperty) is SolidColorBrush brush)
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
