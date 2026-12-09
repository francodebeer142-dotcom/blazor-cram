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
        CREATE TABLE IF NOT EXISTS review_state (
            item_id       TEXT PRIMARY KEY,
            phase         INTEGER NOT NULL,
            step          INTEGER NOT NULL,
            ease          REAL NOT NULL,
            interval_days INTEGER NOT NULL,
            due_utc       TEXT NOT NULL,
            reps          INTEGER NOT NULL,
            lapses        INTEGER NOT NULL,
            fails         INTEGER NOT NULL);
        CREATE TABLE IF NOT EXISTS review_log (
            id          INTEGER PRIMARY KEY AUTOINCREMENT,
            item_id     TEXT NOT NULL,
            answered_utc TEXT NOT NULL,
            grade       INTEGER NOT NULL,
            phase       INTEGER NOT NULL);
        CREATE TABLE IF NOT EXISTS sprint_result (
            id          INTEGER PRIMARY KEY AUTOINCREMENT,
            ended_utc   TEXT NOT NULL,
            minutes     INTEGER NOT NULL,
            done        INTEGER NOT NULL,
            passed      INTEGER NOT NULL);
        CREATE TABLE IF NOT EXISTS typing_result (
            id          INTEGER PRIMARY KEY AUTOINCREMENT,
            item_id     TEXT NOT NULL,
            typed_utc   TEXT NOT NULL,
            chars       INTEGER NOT NULL,
            mistakes    INTEGER NOT NULL,
            ms          INTEGER NOT NULL);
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

    // Review schedule

    public IReadOnlyDictionary<string, ReviewState> ReviewStates()
    {
        using var db = Open();
        return Query(db, "SELECT item_id, phase, step, ease, interval_days, due_utc, reps, lapses, fails FROM review_state",
                r => new ReviewState(r.GetString(0), (Phase)r.GetInt32(1), r.GetInt32(2), r.GetDouble(3), r.GetInt32(4),
                    Parse(r.GetString(5)), r.GetInt32(6), r.GetInt32(7), r.GetInt32(8)))
            .ToDictionary(s => s.ItemId);
    }

    /// <summary>Saves an item's new state and logs the answer, in one transaction.</summary>
    public void SaveReview(ReviewState state, Grade grade, Phase phaseBefore, DateTime nowUtc)
    {
        using var db = Open();
        using var tx = db.BeginTransaction();
        Exec(db, """
            INSERT INTO review_state (item_id, phase, step, ease, interval_days, due_utc, reps, lapses, fails)
            VALUES ($id, $phase, $step, $ease, $ivl, $due, $reps, $lapses, $fails)
            ON CONFLICT(item_id) DO UPDATE SET phase = $phase, step = $step, ease = $ease, interval_days = $ivl,
                due_utc = $due, reps = $reps, lapses = $lapses, fails = $fails
            """, ("$id", state.ItemId), ("$phase", (int)state.Phase), ("$step", state.Step), ("$ease", state.Ease),
            ("$ivl", state.IntervalDays), ("$due", Stamp(state.DueUtc)), ("$reps", state.Reps),
            ("$lapses", state.Lapses), ("$fails", state.Fails));
        Exec(db, "INSERT INTO review_log (item_id, answered_utc, grade, phase) VALUES ($id, $t, $g, $p)",
            ("$id", state.ItemId), ("$t", Stamp(nowUtc)), ("$g", (int)grade), ("$p", (int)phaseBefore));
        tx.Commit();
    }

    /// <summary>Every answer since a moment: the item, and the phase it was in when answered.</summary>
    public IReadOnlyList<(string ItemId, Phase PhaseBefore)> AnswersSince(DateTime sinceUtc)
    {
        using var db = Open();
        return Query(db, "SELECT item_id, phase FROM review_log WHERE answered_utc >= $t",
            r => (r.GetString(0), (Phase)r.GetInt32(1)), ("$t", Stamp(sinceUtc)));
    }

    // Sprints and typing

    public void SaveSprint(DateTime endedUtc, int minutes, int done, int passed)
    {
        using var db = Open();
        Exec(db, "INSERT INTO sprint_result (ended_utc, minutes, done, passed) VALUES ($t, $m, $d, $p)",
            ("$t", Stamp(endedUtc)), ("$m", minutes), ("$d", done), ("$p", passed));
    }

    /// <summary>The most items passed in one sprint of this length, or 0.</summary>
    public int BestSprint(int minutes)
    {
        using var db = Open();
        return Query(db, "SELECT COALESCE(MAX(passed), 0) FROM sprint_result WHERE minutes = $m", r => r.GetInt32(0), ("$m", minutes)).Single();
    }

    public void SaveTyping(string itemId, int chars, int mistakes, long ms, DateTime nowUtc)
    {
        using var db = Open();
        Exec(db, "INSERT INTO typing_result (item_id, typed_utc, chars, mistakes, ms) VALUES ($id, $t, $c, $x, $ms)",
            ("$id", itemId), ("$t", Stamp(nowUtc)), ("$c", chars), ("$x", mistakes), ("$ms", ms));
    }

    /// <summary>The fastest typing of this item in characters per minute, or null if never typed.</summary>
    public double? BestTyping(string itemId)
    {
        using var db = Open();
        return Query(db, "SELECT MAX(chars * 60000.0 / ms) FROM typing_result WHERE item_id = $id AND ms > 0",
            r => r.IsDBNull(0) ? (double?)null : r.GetDouble(0), ("$id", itemId)).Single();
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

    // Exercises (drafts are kept per workspace: the exercise id, or "id:mode")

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
