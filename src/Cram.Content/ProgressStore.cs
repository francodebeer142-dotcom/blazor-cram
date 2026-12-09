using System.Globalization;
using Microsoft.Data.Sqlite;

namespace Cram.Content;

public sealed record ExerciseProgress(string ExerciseId, int Attempts, bool Passed);

public sealed record QuizResult(DateTime TakenUtc, int Correct, int Total, bool Timed);

/// <summary>
/// The learner's progress, kept in one SQLite file on this PC
/// (%LOCALAPPDATA%\BlazorCram\progress.db by default).
/// </summary>
public sealed class ProgressStore
{
    const string Schema = """
        CREATE TABLE IF NOT EXISTS lesson_read (
            lesson_id TEXT PRIMARY KEY,
            read_utc  TEXT NOT NULL);
        CREATE TABLE IF NOT EXISTS card_state (
            card_id      TEXT PRIMARY KEY,
            box          INTEGER NOT NULL,
            due_utc      TEXT NOT NULL,
            reviewed_utc TEXT NOT NULL);
        CREATE TABLE IF NOT EXISTS quiz_result (
            id        INTEGER PRIMARY KEY AUTOINCREMENT,
            taken_utc TEXT NOT NULL,
            correct   INTEGER NOT NULL,
            total     INTEGER NOT NULL,
            timed     INTEGER NOT NULL);
        CREATE TABLE IF NOT EXISTS exercise_state (
            exercise_id      TEXT PRIMARY KEY,
            attempts         INTEGER NOT NULL,
            passed           INTEGER NOT NULL,
            first_passed_utc TEXT,
            last_utc         TEXT NOT NULL);
        CREATE TABLE IF NOT EXISTS draft (
            exercise_id TEXT NOT NULL,
            file_name   TEXT NOT NULL,
            text        TEXT NOT NULL,
            saved_utc   TEXT NOT NULL,
            PRIMARY KEY (exercise_id, file_name));
        CREATE TABLE IF NOT EXISTS setting (
            key   TEXT PRIMARY KEY,
            value TEXT NOT NULL);
        """;

    readonly string connectionString;

    public string FilePath { get; }

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BlazorCram", "progress.db");

    public ProgressStore(string? filePath = null)
    {
        FilePath = filePath ?? DefaultPath;
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        connectionString = new SqliteConnectionStringBuilder { DataSource = FilePath, Pooling = false }.ToString();
        using var db = Open();
        Exec(db, Schema);
    }

    // Lessons

    public IReadOnlySet<string> ReadLessons()
    {
        using var db = Open();
        return Query(db, "SELECT lesson_id FROM lesson_read", r => r.GetString(0)).ToHashSet();
    }

    public void MarkLessonRead(string lessonId, DateTime nowUtc)
    {
        using var db = Open();
        Exec(db, "INSERT OR IGNORE INTO lesson_read (lesson_id, read_utc) VALUES ($id, $t)",
            ("$id", lessonId), ("$t", Stamp(nowUtc)));
    }

    // Cards

    public IReadOnlyDictionary<string, CardState> CardStates()
    {
        using var db = Open();
        return Query(db, "SELECT card_id, box, due_utc FROM card_state",
                r => new CardState(r.GetString(0), r.GetInt32(1), Parse(r.GetString(2))))
            .ToDictionary(s => s.CardId);
    }

    public void SaveCard(CardState state, DateTime nowUtc)
    {
        using var db = Open();
        Exec(db, """
            INSERT INTO card_state (card_id, box, due_utc, reviewed_utc) VALUES ($id, $box, $due, $now)
            ON CONFLICT(card_id) DO UPDATE SET box = $box, due_utc = $due, reviewed_utc = $now
            """, ("$id", state.CardId), ("$box", state.Box), ("$due", Stamp(state.DueUtc)), ("$now", Stamp(nowUtc)));
    }

    // Quiz

    public void SaveQuiz(QuizResult result)
    {
        using var db = Open();
        Exec(db, "INSERT INTO quiz_result (taken_utc, correct, total, timed) VALUES ($t, $c, $n, $timed)",
            ("$t", Stamp(result.TakenUtc)), ("$c", result.Correct), ("$n", result.Total), ("$timed", result.Timed ? 1 : 0));
    }

    /// <summary>The best quiz score as a whole percentage, or 0 before any quiz.</summary>
    public int BestQuizPercent()
    {
        using var db = Open();
        return Query(db, "SELECT COALESCE(MAX(correct * 100 / total), 0) FROM quiz_result WHERE total > 0",
            r => r.GetInt32(0)).Single();
    }

    // Exercises

    /// <summary>Records one press of Check. Passing once marks the exercise passed for good.</summary>
    public void RecordAttempt(string exerciseId, bool passed, DateTime nowUtc)
    {
        using var db = Open();
        Exec(db, """
            INSERT INTO exercise_state (exercise_id, attempts, passed, first_passed_utc, last_utc)
            VALUES ($id, 1, $p, CASE WHEN $p = 1 THEN $now END, $now)
            ON CONFLICT(exercise_id) DO UPDATE SET
                attempts = attempts + 1,
                passed = MAX(passed, $p),
                first_passed_utc = COALESCE(first_passed_utc, CASE WHEN $p = 1 THEN $now END),
                last_utc = $now
            """, ("$id", exerciseId), ("$p", passed ? 1 : 0), ("$now", Stamp(nowUtc)));
    }

    public IReadOnlyDictionary<string, ExerciseProgress> ExerciseStates()
    {
        using var db = Open();
        return Query(db, "SELECT exercise_id, attempts, passed FROM exercise_state",
                r => new ExerciseProgress(r.GetString(0), r.GetInt32(1), r.GetInt32(2) == 1))
            .ToDictionary(e => e.ExerciseId);
    }

    public IReadOnlyDictionary<string, string> Drafts(string exerciseId)
    {
        using var db = Open();
        return Query(db, "SELECT file_name, text FROM draft WHERE exercise_id = $id",
                r => (r.GetString(0), r.GetString(1)), ("$id", exerciseId))
            .ToDictionary(x => x.Item1, x => x.Item2);
    }

    public void SaveDraft(string exerciseId, string fileName, string text, DateTime nowUtc)
    {
        using var db = Open();
        Exec(db, """
            INSERT INTO draft (exercise_id, file_name, text, saved_utc) VALUES ($id, $f, $t, $now)
            ON CONFLICT(exercise_id, file_name) DO UPDATE SET text = $t, saved_utc = $now
            """, ("$id", exerciseId), ("$f", fileName), ("$t", text), ("$now", Stamp(nowUtc)));
    }

    public void ClearDrafts(string exerciseId)
    {
        using var db = Open();
        Exec(db, "DELETE FROM draft WHERE exercise_id = $id", ("$id", exerciseId));
    }

    // Settings

    public string? Setting(string key)
    {
        using var db = Open();
        return Query(db, "SELECT value FROM setting WHERE key = $k", r => r.GetString(0), ("$k", key)).FirstOrDefault();
    }

    public void SetSetting(string key, string value)
    {
        using var db = Open();
        Exec(db, "INSERT INTO setting (key, value) VALUES ($k, $v) ON CONFLICT(key) DO UPDATE SET value = $v",
            ("$k", key), ("$v", value));
    }

    // Plumbing

    SqliteConnection Open()
    {
        var db = new SqliteConnection(connectionString);
        db.Open();
        return db;
    }

    static void Exec(SqliteConnection db, string sql, params (string Name, object Value)[] args)
    {
        using var cmd = db.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (name, value) in args) cmd.Parameters.AddWithValue(name, value);
        cmd.ExecuteNonQuery();
    }

    static List<T> Query<T>(SqliteConnection db, string sql, Func<SqliteDataReader, T> map, params (string Name, object Value)[] args)
    {
        using var cmd = db.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (name, value) in args) cmd.Parameters.AddWithValue(name, value);
        using var r = cmd.ExecuteReader();
        var list = new List<T>();
        while (r.Read()) list.Add(map(r));
        return list;
    }

    static string Stamp(DateTime utc) =>
        DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToString("O", CultureInfo.InvariantCulture);

    static DateTime Parse(string s) =>
        DateTime.Parse(s, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
}
