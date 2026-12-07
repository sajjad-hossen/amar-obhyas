using System.Globalization;
using SQLite;

namespace NamajHabits;

public static class Db
{
    static readonly object L = new();
    static SQLiteConnection? _c;

    static SQLiteConnection C
    {
        get
        {
            if (_c != null) return _c;
            var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "habits.db3");
            var c = new SQLiteConnection(path);
            c.CreateTable<Habit>();
            c.CreateTable<DayLog>();
            c.CreateTable<PrayerDay>();
            c.CreateTable<ZikrCount>();
            c.CreateTable<SurahInfo>();
            c.CreateTable<QuranAyah>();
            c.CreateTable<HadithItem>();
            foreach (var h in Seed.All()) if (c.Find<Habit>(h.Id) == null) c.Insert(h);   // নতুন আইটেম যোগ হলে পুরনো ইউজারের ডেটাতেও আসবে
            return _c = c;
        }
    }

    // তারিখ সবসময় ইংরেজি সংখ্যায় সংরক্ষণ (বাংলা সংখ্যা শুধু দেখানোর সময়)
    static string D(DateTime d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static T With<T>(Func<SQLiteConnection, T> f) { lock (L) return f(C); }

    public static List<Habit> Habits() { lock (L) return C.Table<Habit>().OrderBy(h => h.SortOrder).ToList(); }
    public static Habit? Get(string id) { lock (L) return C.Find<Habit>(id); }

    public static bool IsDone(string id, DateTime day) { lock (L) return C.Find<DayLog>($"{id}|{D(day)}") != null; }

    public static void SetDone(string id, DateTime now, bool done)
    {
        lock (L)
        {
            var key = $"{id}|{D(now)}";
            if (done) C.InsertOrReplace(new DayLog { Key = key, HabitId = id, Date = D(now), DoneAt = now });
            else C.Delete<DayLog>(key);
        }
    }

    // ---- ওয়াক্ত ----
    public static void SavePrayerDays(List<PrayerDay> days) { lock (L) C.RunInTransaction(() => { foreach (var d in days) C.InsertOrReplace(d); }); }
    public static PrayerDay? PrayerFor(DateTime day) { lock (L) return C.Find<PrayerDay>(D(day)); }
    public static void SetWindow(string id, int start, int end)
    {
        lock (L) { var h = C.Find<Habit>(id); if (h == null) return; h.StartMin = start; h.EndMin = end; C.Update(h); }
    }

    // ---- জিকির গণনা ----
    public static int ZikrCountFor(string id, DateTime day) { lock (L) return C.Find<ZikrCount>($"{id}|{D(day)}")?.Count ?? 0; }
    public static void AddZikr(string id, DateTime day)
    {
        lock (L) { var k = $"{id}|{D(day)}"; var z = C.Find<ZikrCount>(k) ?? new ZikrCount { Key = k }; z.Count++; C.InsertOrReplace(z); }
    }
}
