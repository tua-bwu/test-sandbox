using System.Windows;

namespace RichTextEditorTest;

public partial class App : Application
{
    // .NET 4.8 版は入力ウインドウだけを起動する（比較用）
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        new EditorWindow(new byte[0]).Show();
    }
}
