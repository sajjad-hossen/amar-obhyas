using System.Text.Json;

namespace NamajHabits;

/// <summary>
/// আরবি ও বাংলা টেক্সট কোডে লেখা নেই — যাচাইকৃত API থেকে এনে SQLite-এ ক্যাশ হয়, তাই একবার নামলে অফলাইনে চলে।
///  কুরআন: alquran.cloud  (আরবি: quran-uthmani, বাংলা: bn.bengali = মুহিউদ্দীন খান)
///  হাদিস : fawazahmed0/hadith-api (ara-nawawi + ben-nawawi = ইমাম নববীর চল্লিশ হাদিস, ৪২টি)
/// </summary>
public static class LibraryApi
{
    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };

    // বাছাই করা ১০০টি আয়াত (সূরা:শুরু-শেষ) — এটি আমার নির্বাচন; চাইলে বদলান
    public static readonly string[] Top100 = (
        "1:1-7 2:45 2:152 2:153 2:155-156 2:177 2:183 2:186 2:195 2:201 2:208 2:255 2:256 2:261 2:274 2:285 2:286 " +
        "3:8 3:26-27 3:31 3:92 3:103 3:133-134 3:139 3:159 3:173 3:185 3:190-191 3:200 " +
        "4:36 4:58 4:103 4:135 5:2 5:8 5:32 5:105 6:162-163 7:23 7:55-56 7:156 7:199 8:2-4 9:119 " +
        "10:62-64 11:88 11:114 12:87 13:11 13:28 14:7 14:40-41 15:9 16:90 16:97 16:125 16:128 " +
        "17:23-24 17:36 17:82 17:110 18:10 18:46 20:25-28 20:114 21:87 21:107 23:1-11 25:63-64 25:74 " +
        "28:77 29:45 29:69 30:21 31:14 31:17-18 33:21 33:56 39:10 39:53 40:60 41:34 " +
        "49:10 49:11 49:12 49:13 51:56 55:13 59:18 59:22-24 64:16 65:2-3 67:1-2 94:5-6 103:1-3 108:1-3 110:1-3 112:1-4 113:1-5 114:1-6"
    ).Split(' ', StringSplitOptions.RemoveEmptyEntries);

    public static async Task<List<SurahInfo>> Surahs()
    {
        var cached = Db.With(c => c.Table<SurahInfo>().OrderBy(s => s.Number).ToList());
        if (cached.Count == 114) return cached;
        using var doc = JsonDocument.Parse(await Http.GetStringAsync("https://api.alquran.cloud/v1/surah"));
        var list = doc.RootElement.GetProperty("data").EnumerateArray().Select(e => new SurahInfo
        {
            Number = e.GetProperty("number").GetInt32(),
            ArabicName = e.GetProperty("name").GetString() ?? "",
            EnglishName = e.GetProperty("englishName").GetString() ?? "",
            Ayahs = e.GetProperty("numberOfAyahs").GetInt32()
        }).ToList();
        Db.With(c => { c.InsertAll(list, "OR REPLACE"); return 0; });
        return list;
    }

    // প্রতিটি সূরার ১ম আয়াতের শুরুতে API বিসমিল্লাহ জুড়ে দেয় (সূরা ১ ও ৯ বাদে) — সরিয়ে নিই
    static string StripBismillah(int surah, int ayah, string t)
    {
        if (ayah != 1 || surah == 1 || surah == 9) return t;
        var w = t.Split(' ');
        return w.Length > 4 && w[0].StartsWith("بِسْمِ") ? string.Join(' ', w.Skip(4)) : t;
    }

    public static async Task<List<QuranAyah>> Surah(int n)
    {
        var info = (await Surahs()).First(s => s.Number == n);
        var cached = Db.With(c => c.Table<QuranAyah>().Where(a => a.Surah == n).OrderBy(a => a.Ayah).ToList());
        if (cached.Count == info.Ayahs) return cached;

        using var doc = JsonDocument.Parse(await Http.GetStringAsync(
            $"https://api.alquran.cloud/v1/surah/{n}/editions/quran-uthmani,bn.bengali"));
        var data = doc.RootElement.GetProperty("data");
        var ar = data[0].GetProperty("ayahs").EnumerateArray().ToList();
        var bn = data[1].GetProperty("ayahs").EnumerateArray().ToList();
        var list = new List<QuranAyah>();
        for (int i = 0; i < ar.Count; i++)
        {
            var a = ar[i].GetProperty("numberInSurah").GetInt32();
            list.Add(new QuranAyah
            {
                Key = $"{n}:{a}", Surah = n, Ayah = a,
                Arabic = StripBismillah(n, a, ar[i].GetProperty("text").GetString() ?? ""),
                Bengali = bn[i].GetProperty("text").GetString() ?? ""
            });
        }
        Db.With(c => { c.InsertAll(list, "OR REPLACE"); return 0; });
        return list;
    }

    public static async Task<List<ReadItem>> SurahItems(int n)
    {
        var info = (await Surahs()).First(s => s.Number == n);
        return (await Surah(n)).Select(a =>
            new ReadItem($"সূরা {info.EnglishName} · আয়াত {MainPage.Bn(a.Ayah.ToString())}", a.Arabic, a.Bengali)).ToList();
    }

    public static async Task<List<ReadItem>> Top100Items(IProgress<string>? progress = null)
    {
        var surahs = await Surahs();
        var items = new List<ReadItem>();
        int k = 0;
        foreach (var r in Top100)
        {
            progress?.Report($"লোড হচ্ছে… {MainPage.Bn((++k).ToString())}/{MainPage.Bn(Top100.Length.ToString())}");
            var p = r.Split(':'); var s = int.Parse(p[0]);
            var range = p[1].Split('-'); var from = int.Parse(range[0]); var to = range.Length > 1 ? int.Parse(range[1]) : from;
            var ayat = (await Surah(s)).Where(a => a.Ayah >= from && a.Ayah <= to).OrderBy(a => a.Ayah).ToList();
            var name = surahs.First(x => x.Number == s).EnglishName;
            var refText = $"{MainPage.Bn(k.ToString())}. সূরা {name} {MainPage.Bn(s.ToString())}:{MainPage.Bn(from.ToString())}" +
                          (to != from ? $"–{MainPage.Bn(to.ToString())}" : "");
            items.Add(new ReadItem(refText, string.Join(' ', ayat.Select(a => a.Arabic)), string.Join(' ', ayat.Select(a => a.Bengali))));
        }
        return items;
    }

    public static async Task<List<ReadItem>> HadithItems()
    {
        var cached = Db.With(c => c.Table<HadithItem>().OrderBy(h => h.Number).ToList());
        if (cached.Count < 42)
        {
            var ar = await Fetch("ara-nawawi");
            var bn = await Fetch("ben-nawawi");
            cached = ar.Select(kv => new HadithItem { Number = kv.Key, Arabic = kv.Value, Bengali = bn.GetValueOrDefault(kv.Key, "") }).ToList();
            Db.With(c => { c.InsertAll(cached, "OR REPLACE"); return 0; });
        }
        return cached.OrderBy(h => h.Number)
            .Select(h => new ReadItem($"ইমাম নববীর চল্লিশ হাদিস · হাদিস {MainPage.Bn(h.Number.ToString())}", h.Arabic, h.Bengali)).ToList();
    }

    static async Task<Dictionary<int, string>> Fetch(string edition)
    {
        using var doc = JsonDocument.Parse(await Http.GetStringAsync(
            $"https://cdn.jsdelivr.net/gh/fawazahmed0/hadith-api@1/editions/{edition}.json"));
        return doc.RootElement.GetProperty("hadiths").EnumerateArray()
            .ToDictionary(h => (int)h.GetProperty("hadithnumber").GetDouble(), h => h.GetProperty("text").GetString() ?? "");
    }

    // ---------- আজকের আয়াত/হাদিস (নোটিফিকেশনের জন্য, শুধু ক্যাশ থেকে — নেটওয়ার্ক লাগে না) ----------
    static (int s, int from, int to) ParseRef(string r)
    {
        var p = r.Split(':'); var range = p[1].Split('-');
        var from = int.Parse(range[0]);
        return (int.Parse(p[0]), from, range.Length > 1 ? int.Parse(range[1]) : from);
    }

    public static ReadItem? TodayAyatCached(DateTime d)
    {
        var (s, from, to) = ParseRef(Top100[(d.DayOfYear - 1) % Top100.Length]);
        var rows = Db.With(c => c.Table<QuranAyah>().Where(a => a.Surah == s && a.Ayah >= from && a.Ayah <= to).OrderBy(a => a.Ayah).ToList());
        if (rows.Count != to - from + 1) return null;
        var name = Db.With(c => c.Find<SurahInfo>(s))?.EnglishName ?? "";
        var r = $"সূরা {name} {MainPage.Bn(s.ToString())}:{MainPage.Bn(from.ToString())}" + (to != from ? $"–{MainPage.Bn(to.ToString())}" : "");
        return new ReadItem(r, string.Join(' ', rows.Select(a => a.Arabic)), string.Join(' ', rows.Select(a => a.Bengali)));
    }

    public static ReadItem? TodayHadithCached(DateTime d)
    {
        var n = (d.DayOfYear - 1) % 42 + 1;
        var h = Db.With(c => c.Find<HadithItem>(n));
        return h == null ? null : new ReadItem($"ইমাম নববীর চল্লিশ হাদিস · হাদিস {MainPage.Bn(n.ToString())}", h.Arabic, h.Bengali);
    }

    /// <summary>অ্যাপ খুললে আজ ও কালকের আয়াত + হাদিস আগেই নামিয়ে রাখে, যাতে নোটিফিকেশন অফলাইনেও পূর্ণ টেক্সট দেখায়।</summary>
    public static async Task PrefetchToday()
    {
        try
        {
            foreach (var d in new[] { DateTime.Today, DateTime.Today.AddDays(1) })
                await Surah(ParseRef(Top100[(d.DayOfYear - 1) % Top100.Length]).s);
            await HadithItems();
        }
        catch { /* অফলাইন — পরের বার আবার চেষ্টা */ }
    }
}
