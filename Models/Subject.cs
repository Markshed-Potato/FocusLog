namespace FocusLog.Models;

public class Subject
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ColorHex { get; set; } = "#4F8EF7";
    public double WeeklyGoalHours { get; set; }
    public bool IsArchived { get; set; }
}
