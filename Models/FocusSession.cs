namespace FocusLog.Models;

public static class SessionMode
{
    public const string Focus = "Focus";
    public const string ShortBreak = "ShortBreak";
    public const string LongBreak = "LongBreak";

    public static string ToDisplay(string mode) => mode switch
    {
        Focus => "Focus",
        ShortBreak => "Short Break",
        LongBreak => "Long Break",
        _ => mode
    };
}

public class FocusSession
{
    public int Id { get; set; }
    public int SubjectId { get; set; }
    public int DurationMinutes { get; set; }
    public string Mode { get; set; } = SessionMode.Focus;
    public string? Note { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime CompletedAt { get; set; }

    // Display helpers (populated by queries)
    public string SubjectName { get; set; } = string.Empty;
    public string SubjectColorHex { get; set; } = "#4F8EF7";
}
