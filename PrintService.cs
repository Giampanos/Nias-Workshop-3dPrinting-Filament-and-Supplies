using System;
using System.Drawing;
using System.Drawing.Printing;
using System.Windows.Forms;

namespace NiasWorkshop;

internal static class PrintService
{
    public static void PrintText(Form owner, string documentName, string title, string body)
    {
        var lines = body.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        var nextLine = 0;
        using var document = new PrintDocument { DocumentName = documentName };
        using var titleFont = new Font("Segoe UI", 13, FontStyle.Bold);
        using var bodyFont = new Font("Segoe UI", 10);
        document.BeginPrint += (_, _) => nextLine = 0;
        document.PrintPage += (_, e) =>
        {
            using var brush = new SolidBrush(Color.Black);
            var left = e.MarginBounds.Left;
            var y = (float)e.MarginBounds.Top;
            e.Graphics!.DrawString(title, titleFont, brush, left, y);
            y += titleFont.GetHeight(e.Graphics) + 10;
            var lineHeight = bodyFont.GetHeight(e.Graphics) + 2;
            while (nextLine < lines.Length)
            {
                if (y + lineHeight > e.MarginBounds.Bottom)
                {
                    e.HasMorePages = true;
                    return;
                }
                e.Graphics.DrawString(lines[nextLine], bodyFont, brush, left, y);
                y += lineHeight;
                nextLine++;
            }
            e.HasMorePages = false;
        };

        using var dialog = new PrintDialog { Document = document, UseEXDialog = true };
        if (dialog.ShowDialog(owner) != DialogResult.OK) return;
        try
        {
            document.Print();
        }
        catch (Exception ex)
        {
            MessageBox.Show(owner, "Could not print the shopping list.\n\n" + ex.Message,
                "Print shopping list", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
