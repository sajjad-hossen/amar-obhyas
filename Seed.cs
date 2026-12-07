namespace NamajHabits;

public static class Seed
{
    static int M(int h, int m) => h * 60 + m;

    public static List<Habit> All()
    {
        var list = new List<Habit>();
        int n = 0;

        // সালাত — ওয়াক্তের সময়গুলো আনুমানিক (ঢাকা)। মৌসুম অনুযায়ী বদলান, বা পরে হিসাব-লাইব্রেরি যোগ করুন।
        void Salah(string id, string g, int s, int e) => list.Add(new Habit
        {
            Id = id, Code = ++n, SortOrder = n, Kind = HabitKind.Salah,
            Name = $"{g} নামাজ",
            Title = $"{g} নামাজের সময়",
            Body = $"এখনও {g} নামাজ পড়া হয়নি। পড়ে থাকলে নিচে 'হ্যাঁ, পড়েছি' চাপুন।",
            YesText = "হ্যাঁ, পড়েছি", LaterText = "পরে মনে করান",
            StartMin = s, EndMin = e, IntervalMin = 20, SnoozeMin = 10
        });
        Salah("fajr", "ফজরের", M(5, 0), M(6, 20));
        Salah("zuhr", "যোহরের", M(12, 5), M(15, 30));
        Salah("asr", "আসরের", M(15, 30), M(17, 5));
        Salah("maghrib", "মাগরিবের", M(17, 5), M(18, 30));
        Salah("isha", "এশার", M(18, 30), M(23, 59));

        void Daily(string id, string name, string title, string body, string yes, string later,
                   int s, int e, int interval, int snooze) => list.Add(new Habit
        {
            Id = id, Code = ++n, SortOrder = n, Kind = HabitKind.Daily,
            Name = name, Title = title, Body = body, YesText = yes, LaterText = later,
            StartMin = s, EndMin = e, IntervalMin = interval, SnoozeMin = snooze
        });
        Daily("zikr", "দৈনিক জিকির", "আজকের জিকির", "আজকের নির্ধারিত জিকির কি সম্পন্ন করেছেন?",
              "হ্যাঁ, করেছি", "১ ঘণ্টা পর", M(7, 0), M(22, 0), 60, 60);
        Daily("sadaqah", "দৈনিক দান (৳৫/৳১০)", "আজকের দান (৳৫/৳১০)", "আজ কি ৫ বা ১০ টাকা দান করেছেন?",
              "হ্যাঁ, দান করেছি", "পরে", M(10, 0), M(21, 0), 120, 60);
        Daily("parents_dua", "মা-বাবার জন্য দোয়া", "মা-বাবার জন্য দোয়া", "আজ কি মা-বাবার জন্য দোয়া করেছেন?",
              "হ্যাঁ, করেছি", "পরে", M(8, 0), M(22, 0), 180, 60);
        Daily("parents_talk", "মা-বাবার সাথে কথা", "মা-বাবার সাথে কথা বলা", "আজ কি মা-বাবার সাথে কথা বলেছেন বা খোঁজ নিয়েছেন?",
              "হ্যাঁ, কথা বলেছি", "পরে", M(17, 0), M(21, 30), 60, 60);
        Daily("quran", "কুরআন তিলাওয়াত", "আজকের কুরআন পড়া", "আজ কি কুরআন বা কোনো সূরা তিলাওয়াত করেছেন?",
              "হ্যাঁ, পড়েছি", "পরে", M(7, 0), M(22, 0), 120, 60);
        Daily("screen", "ঘুমের আগে স্ক্রিন বন্ধ", "স্ক্রিন বন্ধের সময়", "রাত হয়েছে। এখন কি মোবাইলের স্ক্রিন বন্ধ করে বিশ্রামের প্রস্তুতি নিয়েছেন?",
              "হ্যাঁ, বন্ধ করেছি", "১০ মিনিট পর", M(22, 0), M(23, 59), 15, 10);
        Daily("daily_ayat", "আজকের আয়াত", "আজকের আয়াত", "আজকের আয়াতটি পড়ুন।",
              "হ্যাঁ, পড়েছি", "পরে", M(9, 0), M(21, 0), 180, 60);
        Daily("daily_hadith", "আজকের হাদিস", "আজকের হাদিস", "আজকের হাদিসটি পড়ুন।",
              "হ্যাঁ, পড়েছি", "পরে", M(13, 0), M(21, 0), 180, 60);
        return list;
    }
}
