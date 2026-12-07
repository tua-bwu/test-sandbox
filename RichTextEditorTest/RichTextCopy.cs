using System.IO;
using System.Windows;
using System.Windows.Documents;

namespace RichTextEditorTest;

/// <summary>
/// FlowDocument の内容をバイト列にして保存・復元する。
/// ダイアログ→メイン表示枠の受け渡しに使う。
/// </summary>
public static class RichTextCopy
{
    public static byte[] Save(FlowDocument doc)
    {
        var range = new TextRange(doc.ContentStart, doc.ContentEnd);
        using var ms = new MemoryStream();
        range.Save(ms, DataFormats.XamlPackage);
        return ms.ToArray();
    }

    public static void Load(FlowDocument doc, byte[] data)
    {
        if (data == null || data.Length == 0)
        {
            doc.Blocks.Clear();
            doc.Blocks.Add(new Paragraph());
            return;
        }

        using var ms = new MemoryStream(data);
        new TextRange(doc.ContentStart, doc.ContentEnd).Load(ms, DataFormats.XamlPackage);
    }
}
