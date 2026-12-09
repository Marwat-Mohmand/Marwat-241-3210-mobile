// Import the rectangle, exercise, and settings types used by the geometry trainer.
using GeometryTrainer.Core.Models;

// Put this file’s types in the GeometryTrainer.Core.Services namespace.
namespace GeometryTrainer.Core.Services;

// Count solved questions and mistakes, then turn the recorded attempts into points.
public sealed class ScoreManager
{
    // Require ten solved questions for a completed round.
    public const int SeriesLength = 10;
    // End the round once the student makes four mistakes.
    public const int MistakeLimit = 4;
    // Remember the number of mistakes before each solved question.
    private readonly List<int> mistakesBeforeSuccess = [];

    // Expose the number of questions solved so far.
    public int Completed => mistakesBeforeSuccess.Count;
    // Expose the number of questions solved so far.
    public int Correct => Completed;
    // Track wrong attempts on the question that is still active.
    public int CurrentMistakes { get; private set; }
    // Add mistakes from finished questions to the current question’s attempts.
    public long Incorrect => mistakesBeforeSuccess.Sum(count => (long)count) + CurrentMistakes;
    // Award ten points for a first-try answer and five points when it took another attempt.
    public int Score => mistakesBeforeSuccess.Sum(count => count == 0 ? 10 : 5);

    // Record a correct answer or another mistake in the score history.
    internal void Record(bool correct)
    {
        // Run this branch if `correct` is true.
        if (correct)
        {
            // Record how many mistakes were made before the correct answer for this question.
            mistakesBeforeSuccess.Add(CurrentMistakes);
            // Reset the mistake counter for the next question.
            CurrentMistakes = 0;
        }
        // Otherwise, test whether `CurrentMistakes` is below `int.MaxValue`.
        else if (CurrentMistakes < int.MaxValue)
        {
            // Count one more incorrect attempt on the current question.
            CurrentMistakes++;
        }
    }

    // Replace the mistake history and current count with the saved snapshot.
    internal void Restore(ScoreSnapshot score)
    {
        // Empty `mistakesBeforeSuccess`.
        mistakesBeforeSuccess.Clear();
        // Append the supplied items to `mistakesBeforeSuccess`.
        mistakesBeforeSuccess.AddRange(score.MistakesBeforeEachSuccess);
        // Set `CurrentMistakes` to `score.CurrentMistakes`.
        CurrentMistakes = score.CurrentMistakes;
    }

    // Copy the score history so it can be saved or restored.
    internal ScoreSnapshot Snapshot() => new(mistakesBeforeSuccess.ToArray(), CurrentMistakes);
}
