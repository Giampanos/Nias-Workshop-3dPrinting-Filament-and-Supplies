using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;
using System.Linq;
using System.Windows.Forms;

namespace NiasWorkshop;

internal static class PageFooter
{
    public static string Format(int pageNumber, DateTime printedAt) =>
        $"Nias Workshop  ·  {printedAt:yyyy-MM-dd HH:mm}  ·  Page {pageNumber}";
}

internal static class PrintService
{
    public static void PrintText(Form owner, string documentName, string title, string body)
    {
        var printedAt = DateTime.Now;
        var sourceLines = body.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        var lines = new List<string>(sourceLines);
        var nextLine = 0;
        var pageNumber = 1;
        using var document = new PrintDocument { DocumentName = documentName };
        using var titleFont = new Font("Segoe UI", 13, FontStyle.Bold);
        using var bodyFont = new Font("Segoe UI", 10);
        using var footerFont = new Font("Segoe UI", 7.5f);
        document.BeginPrint += (_, _) =>
        {
            nextLine = 0;
            pageNumber = 1;
            lines = sourceLines.ToList();
        };
        document.PrintPage += (_, e) =>
        {
            using var brush = new SolidBrush(Color.Black);
            var graphics = e.Graphics!;
            var left = e.MarginBounds.Left;
            var width = e.MarginBounds.Width;
            var y = (float)e.MarginBounds.Top;
            graphics.DrawString(title, titleFont, brush, left, y);
            y += titleFont.GetHeight(graphics) + 10;
            var lineHeight = bodyFont.GetHeight(graphics) + 2;
            var pageHeight = e.MarginBounds.Height - lineHeight;
            using var format = new StringFormat();
            while (nextLine < lines.Count)
            {
                var text = lines[nextLine];
                var height = LineHeight(graphics, text, bodyFont, width, lineHeight);
                if (height > pageHeight)
                {
                    // A single very long line can wrap taller than a whole page; split it so printing can advance.
                    var chunk = SplitToFit(graphics, text, bodyFont, width, pageHeight, out var remainder);
                    lines[nextLine] = chunk;
                    if (!string.IsNullOrEmpty(remainder)) lines.Insert(nextLine + 1, remainder);
                    text = chunk;
                    height = LineHeight(graphics, chunk, bodyFont, width, lineHeight);
                }
                if (y + height > e.MarginBounds.Bottom)
                {
                    DrawFooter(graphics, brush, footerFont, e, pageNumber, printedAt);
                    e.HasMorePages = true;
                    pageNumber++;
                    return;
                }
                if (text.Length > 0)
                    graphics.DrawString(text, bodyFont, brush, new RectangleF(left, y, width, height), format);
                y += height;
                nextLine++;
            }
            DrawFooter(graphics, brush, footerFont, e, pageNumber, printedAt);
            e.HasMorePages = false;
        };

        // Preview first; printing from the preview uses the same document.
        using var preview = new PrintPreviewDialog
        {
            Document = document,
            UseAntiAlias = true,
            Text = title,
            Width = 900,
            Height = 720,
            StartPosition = FormStartPosition.CenterParent
        };
        WindowAppearance.Attach(preview);
        try
        {
            preview.ShowDialog(owner);
        }
        catch (Exception ex)
        {
            MessageBox.Show(owner, "Could not print the list.\n\n" + ex.Message,
                "Print", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static void DrawFooter(Graphics graphics, Brush brush, Font font, PrintPageEventArgs e, int pageNumber, DateTime printedAt)
    {
        using var footerFormat = new StringFormat { Alignment = StringAlignment.Center };
        var footerRect = new RectangleF(
            e.MarginBounds.Left,
            e.MarginBounds.Bottom + 4,
            e.MarginBounds.Width,
            font.GetHeight(graphics) + 4);
        graphics.DrawString(PageFooter.Format(pageNumber, printedAt), font, brush, footerRect, footerFormat);
    }

    private static float LineHeight(Graphics graphics, string text, Font font, float width, float lineHeight) =>
        text.Length == 0 ? lineHeight : Math.Max(lineHeight, graphics.MeasureString(text, font, (int)Math.Max(1, width)).Height + 2);

    private static string SplitToFit(Graphics graphics, string text, Font font, float width, float maxHeight, out string remainder)
    {
        remainder = "";
        if (text.Length == 0 || LineHeight(graphics, text, font, width, 0) <= maxHeight) return text;
        var words = text.Split(' ');
        var best = 0;
        if (words.Length > 1)
        {
            var low = 1;
            var high = words.Length - 1;
            while (low <= high)
            {
                var mid = (low + high) / 2;
                var candidate = string.Join(" ", words.Take(mid));
                if (LineHeight(graphics, candidate, font, width, 0) <= maxHeight)
                {
                    best = mid;
                    low = mid + 1;
                }
                else
                {
                    high = mid - 1;
                }
            }
        }
        if (best > 0)
        {
            remainder = string.Join(" ", words.Skip(best));
            return string.Join(" ", words.Take(best));
        }

        // Single huge word: split by characters until the prefix fits.
        var take = Math.Max(1, text.Length / 2);
        while (take > 1 && LineHeight(graphics, text.Substring(0, take), font, width, 0) > maxHeight)
            take /= 2;
        remainder = text.Substring(take);
        return text.Substring(0, take);
    }
}
