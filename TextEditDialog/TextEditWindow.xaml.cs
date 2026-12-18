using System.Windows;
using System.Windows.Documents;

namespace TextEditDialog;

public partial class TextEditWindow : Window
{
    public TextEditWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => Editor.Focus();
    }

    /// <summary>
    /// 段階1: 文字だけ受け渡す。書式付きの受け渡しは次の段階以降。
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

    private void OkButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }
}
