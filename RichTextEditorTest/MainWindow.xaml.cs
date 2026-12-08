using System.Diagnostics;
using System.IO;
using System.Windows;

namespace RichTextEditorTest;

public partial class MainWindow : Window
{
    // ダイアログで最後にOKされた内容（リッチテキストをXAMLパッケージ形式で保持）
    private byte[] _savedContent = Array.Empty<byte>();

    public MainWindow()
    {
        InitializeComponent();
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

    // 左：今の .NET 10 版の入力ウインドウ ／ 右：.NET 4.8 版（別プロセス）を開く
    private void Compare_Click(object sender, RoutedEventArgs e)
    {
        var exe = Path.Combine(AppContext.BaseDirectory, "net48", "RichTextEditorTest48.exe");
        if (!File.Exists(exe))
        {
            MessageBox.Show("net48版が見つかりません:\n" + exe, "比較", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        new EditorWindow(_savedContent).Show();
        Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true });
    }
}
