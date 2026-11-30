using Avalonia.Platform;
using GeometryTrainer.Core.Services;
using SkiaSharp;

namespace GeometryTrainer.Desktop.Reports;

internal sealed record ReportQuestion(string Prompt, string[] Answers);

internal static class RoundPdfReport
{
    public static async Task<string> SaveAsync(string folder, byte[] pdf)
    {
        folder = Path.GetFullPath(folder);
        string temporaryPath = Path.Combine(folder, $".geometrytrainer-{Guid.NewGuid():N}.tmp");
        try
        {
            await File.WriteAllBytesAsync(temporaryPath, pdf);
            for (int copy = 1; ; copy++)
            {
                string name = copy == 1 ? "GeometryTrainer-ответы.pdf" : $"GeometryTrainer-ответы ({copy}).pdf";
                string destination = Path.Combine(folder, name);
                try
                {
                    File.Move(temporaryPath, destination);
                    return destination;
                }
                catch (IOException) when (Path.Exists(destination))
                {
                    // Keep the existing report and retry with the next available name.
                }
            }
        }
        finally
        {
            if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
        }
    }

    public static byte[] Create(int round, bool passed, int score, long mistakes, ReportQuestion[] questions)
    {
        const float width = 595;
        const float height = 842;
        const float margin = 44;
        using var output = new MemoryStream();
        using var document = SKDocument.CreatePdf(output, new SKDocumentPdfMetadata { Title = "Геометрия. Вопросы и ответы" })
            ?? throw new InvalidOperationException("The PDF document could not be created.");
        using var regular = LoadTypeface("Regular");
        using var bold = LoadTypeface("Bold");
        using var heading = new SKFont(bold, 24);
        using var questionFont = new SKFont(bold, 12);
        using var body = new SKFont(regular, 11);
        var ink = SKColor.Parse("#1C2B46");
        var blue = SKColor.Parse("#245DC3");
        var muted = SKColor.Parse("#55677E");
        using var paint = new SKPaint { IsAntialias = true };

        int questionNumber = 0;
        int pageNumber = 0;
        var pages = questions.Chunk(5).DefaultIfEmpty(Array.Empty<ReportQuestion>()).ToArray();
        foreach (var page in pages)
        {
            var canvas = document.BeginPage(width, height);
            void Text(string value, SKFont font, SKColor color, float y, float x = margin)
            {
                paint.Color = color;
                canvas.DrawText(value, x, y, SKTextAlign.Left, font, paint);
            }

            Text("Вопросы и ответы", heading, ink, 65);
            string result = passed ? "Тест пройден" : "Попытки закончились";
            Text($"Раунд {round}  ·  {result}  ·  Решено {questions.Length} из {ScoreManager.SeriesLength}", questionFont, blue, 90);
            Text($"Баллы: {score}   Ошибки: {mistakes} из {ScoreManager.MistakeLimit}", body, muted, 111);

            float y = 147;
            if (questions.Length == 0)
                Text("В этом раунде пока нет решённых задач.", body, ink, y);

            foreach (var question in page)
            {
                paint.Color = SKColor.Parse("#DFE6F0");
                canvas.DrawLine(margin, y - 17, width - margin, y - 17, paint);
                Text($"{++questionNumber}. {question.Prompt}", questionFont, ink, y);
                foreach (var answer in question.Answers)
                {
                    y += 17;
                    Text(answer, body, ink, y, margin + 15);
                }
                y += 33;
            }

            Text("Геометрия · просто", body, muted, 797);
            Text($"{++pageNumber} / {pages.Length}", body, muted, 797, width - margin - 24);
            document.EndPage();
        }
        document.Close();
        return output.ToArray();
    }

    private static SKTypeface LoadTypeface(string weight)
    {
        using var stream = AssetLoader.Open(new Uri($"avares://Avalonia.Fonts.Inter/Assets/Inter-{weight}.ttf"));
        return SKTypeface.FromStream(stream) ?? throw new InvalidOperationException("The report font could not be loaded.");
    }
}
