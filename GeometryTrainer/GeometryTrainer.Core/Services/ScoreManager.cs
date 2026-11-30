using GeometryTrainer.Core.Models;

namespace GeometryTrainer.Core.Services;

public sealed class ScoreManager
{
    public const int SeriesLength = 10;
    public const int MistakeLimit = 4;
    private readonly List<int> mistakesBeforeSuccess = [];

    public int Completed => mistakesBeforeSuccess.Count;
    public int Correct => Completed;
    public int CurrentMistakes { get; private set; }
    public long Incorrect => mistakesBeforeSuccess.Sum(count => (long)count) + CurrentMistakes;
    public int Score => mistakesBeforeSuccess.Sum(count => count == 0 ? 10 : 5);

    internal void Record(bool correct)
    {
        if (correct)
        {
            mistakesBeforeSuccess.Add(CurrentMistakes);
            CurrentMistakes = 0;
        }
        else if (CurrentMistakes < int.MaxValue)
        {
            CurrentMistakes++;
        }
    }

    internal void Restore(ScoreSnapshot score)
    {
        mistakesBeforeSuccess.Clear();
        mistakesBeforeSuccess.AddRange(score.MistakesBeforeEachSuccess);
        CurrentMistakes = score.CurrentMistakes;
    }

    internal ScoreSnapshot Snapshot() => new(mistakesBeforeSuccess.ToArray(), CurrentMistakes);
}
