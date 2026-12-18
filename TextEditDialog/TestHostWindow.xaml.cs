using System.Windows;

namespace TextEditDialog;

public partial class TestHostWindow : Window
{
    private string _text = "";

    public TestHostWindow()
    {
        InitializeComponent();
    }

    private void OpenButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new TextEditWindow { Owner = this, PlainText = _text };
        if (dialog.ShowDialog() == true)
        {
            _text = dialog.PlainText;
            ResultBox.Text = _text;
        }
    }
}
