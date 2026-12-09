// Import Avalonia’s platform helpers for loading bundled assets.
using Avalonia.Platform;
// Import geometry calculations and the services that manage exercises or save state.
using GeometryTrainer.Core.Services;
// Import the drawing tools used to render the PDF.
using SkiaSharp;

// Put this file’s types in the GeometryTrainer.Desktop.Reports namespace.
namespace GeometryTrainer.Desktop.Reports;

// Group the question and its written answers for printing in the PDF.
internal sealed record ReportQuestion(string Prompt, string[] Answers);

// Render the finished quiz report as PDF bytes and save it under a unique filename.
internal static class RoundPdfReport
{
    // Save the PDF in the chosen folder and choose a new copy number if the filename is already taken.
    public static async Task<string> SaveAsync(string folder, byte[] pdf)
    {
        // Set `folder` to the result of calling `GetFullPath` with `folder`.
        folder = Path.GetFullPath(folder);
        // Choose a unique path for the temporary write before replacing or publishing the finished file.
        string temporaryPath = Path.Combine(folder, $".geometrytrainer-{Guid.NewGuid():N}.tmp");
        // Try to write the file and let the handlers report any failure.
        try
        {
            // Wait for calling `WriteAllBytesAsync` with `temporaryPath`, `pdf` to finish.
            await File.WriteAllBytesAsync(temporaryPath, pdf);
            // Repeat until an explicit return or break ends the loop.
            for (int copy = 1; ; copy++)
            {
                // Keep `"GeometryTrainer-ответы.pdf"` or formatted text using `copy` based on the condition in `name`.
                string name = copy == 1 ? "GeometryTrainer-ответы.pdf" : $"GeometryTrainer-ответы ({copy}).pdf";
                // Keep the result of calling `Combine` with `folder`, `name` in `destination`.
                string destination = Path.Combine(folder, name);
                // Try to write the file and let the handlers report any failure.
                try
                {
                    // Move the completed file into its destination.
                    File.Move(temporaryPath, destination);
                    // Return `destination`.
                    return destination;
                }
                // Handle IOException when `Exists` returns true.
                catch (IOException) when (Path.Exists(destination))
                {
                    // Keep the existing report and retry with the next available name.
                }
            }
        }
        // Run this cleanup whether the operation succeeds or throws an exception.
        finally
        {
            // Run this branch if `Exists` returns true.
            if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
        }
    }

    // Draw the score, exercise questions, and answers onto printable PDF pages.
    public static byte[] Create(int round, bool passed, int score, long mistakes, ReportQuestion[] questions)
    {
        // Keep `595` in `width`.
        const float width = 595;
        // Keep `842` in `height`.
        const float height = 842;
        // Keep `44` in `margin`.
        const float margin = 44;
        // Use `output` for a new `MemoryStream` and dispose of it when the scope ends.
        using var output = new MemoryStream();
        // Use `document` for the result of calling `CreatePdf` with `output`,
        // `new SKDocumentPdfMetadata { Title = "Геометрия. Вопросы и ответы" }`, falling back to
        // `throw new InvalidOperationException("The PDF document could not be created.")` if it is null and dispose of it
        // when the scope ends.
        using var document = SKDocument.CreatePdf(output, new SKDocumentPdfMetadata { Title = "Геометрия. Вопросы и ответы" })
            ?? throw new InvalidOperationException("The PDF document could not be created.");
        // Use `regular` for the result of calling `LoadTypeface` with `"Regular"` and dispose of it when the scope ends.
        using var regular = LoadTypeface("Regular");
        // Use `bold` for the result of calling `LoadTypeface` with `"Bold"` and dispose of it when the scope ends.
        using var bold = LoadTypeface("Bold");
        // Use `heading` for a new `SKFont` using `bold`, `24` and dispose of it when the scope ends.
        using var heading = new SKFont(bold, 24);
        // Use `questionFont` for a new `SKFont` using `bold`, `12` and dispose of it when the scope ends.
        using var questionFont = new SKFont(bold, 12);
        // Use `body` for a new `SKFont` using `regular`, `11` and dispose of it when the scope ends.
        using var body = new SKFont(regular, 11);
        // Keep the result of calling `Parse` with `"#1C2B46"` in `ink`.
        var ink = SKColor.Parse("#1C2B46");
        // Keep the result of calling `Parse` with `"#245DC3"` in `blue`.
        var blue = SKColor.Parse("#245DC3");
        // Keep the result of calling `Parse` with `"#55677E"` in `muted`.
        var muted = SKColor.Parse("#55677E");
        // Use `paint` for a new `SKPaint` and dispose of it when the scope ends.
        using var paint = new SKPaint { IsAntialias = true };

        // Keep `0` in `questionNumber`.
        int questionNumber = 0;
        // Keep `0` in `pageNumber`.
        int pageNumber = 0;
        // Split the questions into page-sized chunks, keeping an empty summary page if needed.
        var pages = questions.Chunk(5).DefaultIfEmpty(Array.Empty<ReportQuestion>()).ToArray();
        // Use `page` for each item in `pages`.
        foreach (var page in pages)
        {
            // Keep the result of calling `BeginPage` with `width`, `height` in `canvas`.
            var canvas = document.BeginPage(width, height);
            // Define `Text` for use inside this method.
            void Text(string value, SKFont font, SKColor color, float y, float x = margin)
            {
                // Set `paint.Color` to `color`.
                paint.Color = color;
                // Draw the text using the supplied position and font.
                canvas.DrawText(value, x, y, SKTextAlign.Left, font, paint);
            }

            // Call `Text` with `"Вопросы и ответы"`, `heading`, `ink` and the remaining inputs.
            Text("Вопросы и ответы", heading, ink, 65);
            // Keep `"Тест пройден"` or `"Попытки закончились"` based on the condition in `result`.
            string result = passed ? "Тест пройден" : "Попытки закончились";
            // Call `Text` with `$"Раунд {round} · {result} · Решено {questions.Length} из {ScoreManager.Ser…`,
            // `questionFont`, `blue` and the remaining inputs.
            Text($"Раунд {round}  ·  {result}  ·  Решено {questions.Length} из {ScoreManager.SeriesLength}", questionFont, blue, 90);
            // Call `Text` with `$"Баллы: {score} Ошибки: {mistakes} из {ScoreManager.MistakeLimit}"`, `body`, `muted` and
            // the remaining inputs.
            Text($"Баллы: {score}   Ошибки: {mistakes} из {ScoreManager.MistakeLimit}", body, muted, 111);

            // Keep `147` in `y`.
            float y = 147;
            // Run this branch if `questions.Length` equals `0`.
            if (questions.Length == 0)
                // Call `Text` with `"В этом раунде пока нет решённых задач."`, `body`, `ink` and the remaining inputs.
                Text("В этом раунде пока нет решённых задач.", body, ink, y);

            // Use `question` for each item in `page`.
            foreach (var question in page)
            {
                // Set `paint.Color` to the result of calling `Parse` with `"#DFE6F0"`.
                paint.Color = SKColor.Parse("#DFE6F0");
                // Draw the line with the supplied pen and endpoints.
                canvas.DrawLine(margin, y - 17, width - margin, y - 17, paint);
                // Call `Text` with `$"{++questionNumber}. {question.Prompt}"`, `questionFont`, `ink` and the remaining
                // inputs.
                Text($"{++questionNumber}. {question.Prompt}", questionFont, ink, y);
                // Use `answer` for each item in `question.Answers`.
                foreach (var answer in question.Answers)
                {
                    // Add `17` to `y`.
                    y += 17;
                    // Call `Text` with `answer`, `body`, `ink` and the remaining inputs.
                    Text(answer, body, ink, y, margin + 15);
                }
                // Add `33` to `y`.
                y += 33;
            }

            // Call `Text` with `"Геометрия · просто"`, `body`, `muted` and the remaining inputs.
            Text("Геометрия · просто", body, muted, 797);
            // Call `Text` with `$"{++pageNumber} / {pages.Length}"`, `body`, `muted` and the remaining inputs.
            Text($"{++pageNumber} / {pages.Length}", body, muted, 797, width - margin - 24);
            // Finish the current PDF page.
            document.EndPage();
        }
        // Call `Close`.
        document.Close();
        // Return the result of calling `ToArray`.
        return output.ToArray();
    }

    // Load typeface when this method is called.
    private static SKTypeface LoadTypeface(string weight)
    {
        // Use `stream` for the result of calling `Open` with
        // `new Uri($"avares://Avalonia.Fonts.Inter/Assets/Inter-{weight}.ttf")` and dispose of it when the scope ends.
        using var stream = AssetLoader.Open(new Uri($"avares://Avalonia.Fonts.Inter/Assets/Inter-{weight}.ttf"));
        // Return the result of calling `FromStream` with `stream`, falling back to
        // `throw new InvalidOperationException("The report font could not be loaded.")` if it is null.
        return SKTypeface.FromStream(stream) ?? throw new InvalidOperationException("The report font could not be loaded.");
    }
}
