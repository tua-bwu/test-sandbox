using System.Globalization;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;

namespace TextEditDialog;

public partial class TextEditWindow : Window
{
    private sealed record FontItem(string Display, FontFamily Family);

    // フォント名(英語名・日本語名・Source末尾)から一覧項目を引く
    private readonly Dictionary<string, FontItem> _fontLookup = new(StringComparer.OrdinalIgnoreCase);

    // 本文→ツールバーの表示更新中に、ツールバー→本文の書式指定が走らないようにする
    private bool _updatingToolbar;

    public TextEditWindow()
    {
        InitializeComponent();
        LoadFontList();
        Loaded += (_, _) =>
        {
            Editor.Focus();
            UpdateToolbarFromSelection();
        };
    }

    /// <summary>
    /// 段階2: まだ文字だけ受け渡す。書式付きの受け渡しは後の段階。
    /// </summary>
    public string PlainText
    {
        get
        {
            var range = new TextRange(Editor.Document.ContentStart, Editor.Document.ContentEnd);
            return range.Text.TrimEnd('\r', '\n');
        }
        set
        {
            var range = new TextRange(Editor.Document.ContentStart, Editor.Document.ContentEnd);
            range.Text = value ?? "";
        }
    }

    // ---- フォント一覧 ----

    private void LoadFontList()
    {
        var lang = XmlLanguage.GetLanguage(CultureInfo.CurrentUICulture.IetfLanguageTag);
        var items = new List<FontItem>();

        foreach (var family in Fonts.SystemFontFamilies)
        {
            var display = family.FamilyNames.TryGetValue(lang, out var local)
                ? local
                : family.FamilyNames.Values.FirstOrDefault() ?? FontKey(family);
            items.Add(new FontItem(display, family));
        }

        items.Sort((a, b) => string.Compare(a.Display, b.Display, StringComparison.CurrentCultureIgnoreCase));

        foreach (var item in items)
        {
            _fontLookup.TryAdd(FontKey(item.Family), item);
            foreach (var name in item.Family.FamilyNames.Values)
                _fontLookup.TryAdd(name, item);
        }

        FontCombo.ItemsSource = items;
    }

    // Sourceは "file:///C:\Windows\Fonts\#Arial" のような形のことがあるので、末尾の名前だけ取り出す
    private static string FontKey(FontFamily family)
    {
        var source = family.Source ?? "";
        var hash = source.LastIndexOf('#');
        if (hash >= 0) source = source[(hash + 1)..];
        var comma = source.IndexOf(',');
        if (comma >= 0) source = source[..comma];
        return source.Trim();
    }

    // ---- ツールバー → 本文: 書式を指定するだけ ----

    private void FontCombo_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (_updatingToolbar) return;
        if (FontCombo.SelectedItem is not FontItem item) return;

        Editor.Selection.ApplyPropertyValue(TextElement.FontFamilyProperty, item.Family);
    }

    private void FontCombo_DropDownClosed(object? sender, EventArgs e)
    {
        // 一覧を閉じたら入力をそのまま続けられるように本文へフォーカスを戻す
        Editor.Focus();
    }

    // ---- 本文 → ツールバー: 現在書式を表示するだけ ----

    private void Editor_SelectionChanged(object sender, RoutedEventArgs e)
    {
        UpdateToolbarFromSelection();
    }

    private void UpdateToolbarFromSelection()
    {
        _updatingToolbar = true;
        try
        {
            var value = Editor.Selection.GetPropertyValue(TextElement.FontFamilyProperty);
            if (value is FontFamily family &&
                (_fontLookup.TryGetValue(FontKey(family), out var item)))
            {
                FontCombo.SelectedItem = item;
            }
            else
            {
                // 選択範囲に複数のフォントが混在、または一覧にない場合は空表示
                FontCombo.SelectedItem = null;
            }
        }
        finally
        {
            _updatingToolbar = false;
        }
    }

    private void OkButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }
}
