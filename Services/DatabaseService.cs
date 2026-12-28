using System.Globalization;
using Microsoft.Data.Sqlite;
using FocusLog.Models;

namespace FocusLog.Services;

public class DatabaseService
{
    private readonly string _dbPath;
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private bool _initialized;

    public DatabaseService()
    {
        _dbPath = Path.Combine(FileSystem.AppDataDirectory, "focuslog.db");
    }

    public async Task InitializeAsync()
    {
        if (_initialized) return;

        await _initLock.WaitAsync();
        try
        {
            if (_initialized) return;

            Directory.CreateDirectory(FileSystem.AppDataDirectory);

            await using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var createSubjects = @"
                CREATE TABLE IF NOT EXISTS Subjects (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL,
                    ColorHex TEXT NOT NULL,
                    WeeklyGoalHours REAL NOT NULL DEFAULT 0,
                    IsArchived INTEGER NOT NULL DEFAULT 0
                );";

            var createSessions = @"
                CREATE TABLE IF NOT EXISTS FocusSessions (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    SubjectId INTEGER NOT NULL,
                    DurationMinutes INTEGER NOT NULL,
                    Mode TEXT NOT NULL,
                    Note TEXT,
                    StartedAt TEXT NOT NULL,
                    CompletedAt TEXT NOT NULL,
                    FOREIGN KEY (SubjectId) REFERENCES Subjects(Id)
                );";

            await using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText = createSubjects;
                await cmd.ExecuteNonQueryAsync();
            }

            await using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText = createSessions;
                await cmd.ExecuteNonQueryAsync();
            }

            _initialized = true;
        }
        finally
        {
            _initLock.Release();
        }
    }

    private async Task<SqliteConnection> OpenConnectionAsync()
    {
        await InitializeAsync();
        var connection = new SqliteConnection($"Data Source={_dbPath}");
        await connection.OpenAsync();
        return connection;
    }

    public async Task<List<Subject>> GetSubjectsAsync(bool includeArchived = false)
    {
        var results = new List<Subject>();
        await using var connection = await OpenConnectionAsync();
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = includeArchived
            ? "SELECT Id, Name, ColorHex, WeeklyGoalHours, IsArchived FROM Subjects ORDER BY IsArchived ASC, Name COLLATE NOCASE ASC;"
            : "SELECT Id, Name, ColorHex, WeeklyGoalHours, IsArchived FROM Subjects WHERE IsArchived = 0 ORDER BY Name COLLATE NOCASE ASC;";

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            results.Add(ReadSubject(reader));
        }

        return results;
    }

    public async Task<Subject?> GetSubjectByIdAsync(int id)
    {
        await using var connection = await OpenConnectionAsync();
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT Id, Name, ColorHex, WeeklyGoalHours, IsArchived FROM Subjects WHERE Id = $id LIMIT 1;";
        cmd.Parameters.AddWithValue("$id", id);

        await using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return ReadSubject(reader);
        }

        return null;
    }

    public async Task<int> AddSubjectAsync(Subject subject)
    {
        await using var connection = await OpenConnectionAsync();
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            INSERT INTO Subjects (Name, ColorHex, WeeklyGoalHours, IsArchived)
            VALUES ($name, $colorHex, $weeklyGoalHours, $isArchived);
            SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$name", subject.Name.Trim());
        cmd.Parameters.AddWithValue("$colorHex", subject.ColorHex);
        cmd.Parameters.AddWithValue("$weeklyGoalHours", subject.WeeklyGoalHours);
        cmd.Parameters.AddWithValue("$isArchived", subject.IsArchived ? 1 : 0);

        var result = await cmd.ExecuteScalarAsync();
        return Convert.ToInt32(result);
    }

    public async Task UpdateSubjectAsync(Subject subject)
    {
        await using var connection = await OpenConnectionAsync();
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            UPDATE Subjects
            SET Name = $name,
                ColorHex = $colorHex,
                WeeklyGoalHours = $weeklyGoalHours,
                IsArchived = $isArchived
            WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", subject.Id);
        cmd.Parameters.AddWithValue("$name", subject.Name.Trim());
        cmd.Parameters.AddWithValue("$colorHex", subject.ColorHex);
        cmd.Parameters.AddWithValue("$weeklyGoalHours", subject.WeeklyGoalHours);
        cmd.Parameters.AddWithValue("$isArchived", subject.IsArchived ? 1 : 0);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task SetSubjectArchivedAsync(int subjectId, bool isArchived)
    {
        await using var connection = await OpenConnectionAsync();
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "UPDATE Subjects SET IsArchived = $archived WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", subjectId);
        cmd.Parameters.AddWithValue("$archived", isArchived ? 1 : 0);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<int> AddSessionAsync(FocusSession session)
    {
        await using var connection = await OpenConnectionAsync();
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            INSERT INTO FocusSessions (SubjectId, DurationMinutes, Mode, Note, StartedAt, CompletedAt)
            VALUES ($subjectId, $durationMinutes, $mode, $note, $startedAt, $completedAt);
            SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$subjectId", session.SubjectId);
        cmd.Parameters.AddWithValue("$durationMinutes", session.DurationMinutes);
        cmd.Parameters.AddWithValue("$mode", session.Mode);
        cmd.Parameters.AddWithValue("$note", (object?)session.Note ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$startedAt", session.StartedAt.ToString("o"));
        cmd.Parameters.AddWithValue("$completedAt", session.CompletedAt.ToString("o"));

        var result = await cmd.ExecuteScalarAsync();
        return Convert.ToInt32(result);
    }

    public async Task DeleteSessionAsync(int sessionId)
    {
        await using var connection = await OpenConnectionAsync();
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "DELETE FROM FocusSessions WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", sessionId);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<List<FocusSession>> GetRecentSessionsAsync(int limit = 50)
    {
        var results = new List<FocusSession>();
        await using var connection = await OpenConnectionAsync();
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            SELECT s.Id, s.SubjectId, s.DurationMinutes, s.Mode, s.Note, s.StartedAt, s.CompletedAt,
                   COALESCE(sub.Name, 'Unknown Subject') AS SubjectName,
                   COALESCE(sub.ColorHex, '#808080') AS SubjectColorHex
            FROM FocusSessions s
            LEFT JOIN Subjects sub ON sub.Id = s.SubjectId
            ORDER BY s.CompletedAt DESC
            LIMIT $limit;";
        cmd.Parameters.AddWithValue("$limit", limit);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            results.Add(ReadSession(reader));
        }

        return results;
    }

    public async Task<List<FocusSession>> GetSessionsInRangeAsync(DateTime startInclusive, DateTime endExclusive)
    {
        var results = new List<FocusSession>();
        await using var connection = await OpenConnectionAsync();
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            SELECT s.Id, s.SubjectId, s.DurationMinutes, s.Mode, s.Note, s.StartedAt, s.CompletedAt,
                   COALESCE(sub.Name, 'Unknown Subject') AS SubjectName,
                   COALESCE(sub.ColorHex, '#808080') AS SubjectColorHex
            FROM FocusSessions s
            LEFT JOIN Subjects sub ON sub.Id = s.SubjectId
            WHERE s.CompletedAt >= $start AND s.CompletedAt < $end
            ORDER BY s.CompletedAt DESC;";
        cmd.Parameters.AddWithValue("$start", startInclusive.ToString("o"));
        cmd.Parameters.AddWithValue("$end", endExclusive.ToString("o"));

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            results.Add(ReadSession(reader));
        }

        return results;
    }

    public async Task<Dictionary<int, int>> GetFocusMinutesBySubjectInRangeAsync(DateTime startInclusive, DateTime endExclusive)
    {
        var results = new Dictionary<int, int>();
        await using var connection = await OpenConnectionAsync();
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            SELECT SubjectId, SUM(DurationMinutes) AS TotalMinutes
            FROM FocusSessions
            WHERE Mode = $mode AND CompletedAt >= $start AND CompletedAt < $end
            GROUP BY SubjectId;";
        cmd.Parameters.AddWithValue("$mode", SessionMode.Focus);
        cmd.Parameters.AddWithValue("$start", startInclusive.ToString("o"));
        cmd.Parameters.AddWithValue("$end", endExclusive.ToString("o"));

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var subjectId = reader.GetInt32(0);
            var totalMinutes = reader.IsDBNull(1) ? 0 : reader.GetInt32(1);
            results[subjectId] = totalMinutes;
        }

        return results;
    }

    public async Task<Dictionary<DateTime, int>> GetFocusMinutesByDateAsync(DateTime startInclusive, DateTime endExclusive)
    {
        var results = new Dictionary<DateTime, int>();
        await using var connection = await OpenConnectionAsync();
        await using var cmd = connection.CreateCommand();

        // CompletedAt is stored from local time using the round-trip ("o") format, so the
        // leading yyyy-MM-dd portion is the local completion date used for calendar grouping.
        cmd.CommandText = @"
            SELECT substr(CompletedAt, 1, 10) AS LocalDate, SUM(DurationMinutes) AS TotalMinutes
            FROM FocusSessions
            WHERE Mode = $mode AND CompletedAt >= $start AND CompletedAt < $end
            GROUP BY LocalDate;";
        cmd.Parameters.AddWithValue("$mode", SessionMode.Focus);
        cmd.Parameters.AddWithValue("$start", startInclusive.ToString("o"));
        cmd.Parameters.AddWithValue("$end", endExclusive.ToString("o"));

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            if (!DateTime.TryParseExact(reader.GetString(0), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            {
                continue;
            }

            var totalMinutes = reader.IsDBNull(1) ? 0 : Convert.ToInt32(reader.GetValue(1));
            results[date] = totalMinutes;
        }

        return results;
    }

    private static Subject ReadSubject(SqliteDataReader reader)
    {
        return new Subject
        {
            Id = reader.GetInt32(0),
            Name = reader.GetString(1),
            ColorHex = reader.GetString(2),
            WeeklyGoalHours = reader.GetDouble(3),
            IsArchived = reader.GetInt32(4) == 1
        };
    }

    private static FocusSession ReadSession(SqliteDataReader reader)
    {
        return new FocusSession
        {
            Id = reader.GetInt32(0),
            SubjectId = reader.GetInt32(1),
            DurationMinutes = reader.GetInt32(2),
            Mode = reader.GetString(3),
            Note = reader.IsDBNull(4) ? null : reader.GetString(4),
            StartedAt = DateTime.Parse(reader.GetString(5), null, System.Globalization.DateTimeStyles.RoundtripKind),
            CompletedAt = DateTime.Parse(reader.GetString(6), null, System.Globalization.DateTimeStyles.RoundtripKind),
            SubjectName = reader.GetString(7),
            SubjectColorHex = reader.GetString(8)
        };
    }
}
