using System.Globalization;
using System.Text.Json;
using SQLite;

namespace NamajHabits;

public class PrayerDay
{
    [PrimaryKey] public string Date { get; set; } = "";   // yyyy-MM-dd
    public int Fajr { get; set; }
    public int Sunrise { get; set; }
    public int Dhuhr { get; set; }
    public int Asr { get; set; }
    public int Maghrib { get; set; }
    public int Isha { get; set; }
}

/// <summary>aladhan.com থেকে মাসিক ওয়াক্ত এনে SQLite-এ ক্যাশ করে। ইন্টারনেট না থাকলে ক্যাশ থেকে চলে।</summary>
public static class PrayerApi
{
    // ঢাকা। method=1 (University of Islamic Sciences, Karachi), school=1 (হানাফি আসর)
    const double Lat = 23.8103, Lon = 90.4125;
    const int Method = 1, School = 1;

    static int ToMin(string s) { var p = s.Split(' ')[0].Split(':'); return int.Parse(p[0]) * 60 + int.Parse(p[1]); }

    public static async Task<bool> RefreshAsync()
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
            var today = DateTime.Today;
            foreach (var m in new[] { today, today.AddMonths(1) })
            {
                var url = FormattableString.Invariant(
                    $"https://api.aladhan.com/v1/calendar/{m.Year}/{m.Month}?latitude={Lat}&longitude={Lon}&method={Method}&school={School}");
                using var doc = JsonDocument.Parse(await http.GetStringAsync(url));
                var days = new List<PrayerDay>();
                foreach (var d in doc.RootElement.GetProperty("data").EnumerateArray())
                {
                    var t = d.GetProperty("timings");
                    var date = DateTime.ParseExact(d.GetProperty("date").GetProperty("gregorian").GetProperty("date").GetString()!,
                        "dd-MM-yyyy", CultureInfo.InvariantCulture);
                    days.Add(new PrayerDay
                    {
                        Date = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                        Fajr = ToMin(t.GetProperty("Fajr").GetString()!), Sunrise = ToMin(t.GetProperty("Sunrise").GetString()!),
                        Dhuhr = ToMin(t.GetProperty("Dhuhr").GetString()!), Asr = ToMin(t.GetProperty("Asr").GetString()!),
                        Maghrib = ToMin(t.GetProperty("Maghrib").GetString()!), Isha = ToMin(t.GetProperty("Isha").GetString()!)
                    });
                }
                Db.SavePrayerDays(days);
            }
            return true;
        }
        catch { return false; }
    }

    /// <summary>আজকের ক্যাশ করা ওয়াক্ত সালাতের Habit-এ বসায়। ক্যাশ না থাকলে Seed-এর ডিফল্ট থাকে।</summary>
    public static void ApplyToday()
    {
        var p = Db.PrayerFor(DateTime.Today);
        if (p == null) return;
        Db.SetWindow("fajr", p.Fajr, p.Sunrise);
        Db.SetWindow("zuhr", p.Dhuhr, p.Asr);
        Db.SetWindow("asr", p.Asr, p.Maghrib);
        Db.SetWindow("maghrib", p.Maghrib, p.Isha);
        Db.SetWindow("isha", p.Isha, 23 * 60 + 59);
    }
}
