using System.Windows;
using System.Windows.Controls;

namespace RichTextEditorTest;

public partial class MainWindow : Window
{
    // ダイアログで最後にOKされた内容（リッチテキストをXAMLパッケージ形式で保持）
    private byte[] _savedContent = Array.Empty<byte>();

    public MainWindow()
    {
        InitializeComponent();
    }

    private void Compare_Click(object sender, RoutedEventArgs e)
    {
        new CompareWindow { Owner = this }.Show();
    }

    private void OpenEditor_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new EditorWindow(_savedContent) { Owner = this };

        // OKで閉じたときだけ内容を受け取って表示枠へ渡す
        if (dialog.ShowDialog() == true)
        {
            _savedContent = dialog.GetContent();
            RichTextCopy.Load(Display.Document, _savedContent);
        }
    }
}
