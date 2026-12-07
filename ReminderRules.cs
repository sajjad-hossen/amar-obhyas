namespace NamajHabits;

/// <summary>শুধু নিয়ম — কোনো Android কোড নেই, তাই সহজেই টেস্ট করা যায়।</summary>
public static class ReminderRules
{
    // অ্যালার্ম কয়েক সেকেন্ড আগে বাজলেও যেন একই সময়ে আবার না বাজে
    static readonly TimeSpan Tolerance = TimeSpan.FromSeconds(30);

    /// <summary>এখন কি রিমাইন্ডার-উইন্ডোর ভেতরে? (সালাতে: ওয়াক্ত চলছে কি না)</summary>
    public static bool InWindow(Habit h, DateTime now)
    {
        var n = now + Tolerance;
        return n >= n.Date.AddMinutes(h.StartMin) && n < n.Date.AddMinutes(h.EndMin);
    }

    /// <summary>পরের রিমাইন্ডারের সময়। সম্পন্ন হলে বা উইন্ডো শেষ হলে → আগামীকাল শুরুর সময়।</summary>
    public static DateTime? NextReminder(Habit h, DateTime now, bool doneToday)
    {
        if (!h.Enabled) return null;
        var n = now + Tolerance;
        var start = n.Date.AddMinutes(h.StartMin);
        var end = n.Date.AddMinutes(h.EndMin);

        if (!doneToday)
        {
            if (n < start) return start;
            if (n < end)
            {
                var step = Math.Max(h.IntervalMin, 1);
                var k = (int)Math.Floor((n - start).TotalMinutes / step) + 1;
                var t = start.AddMinutes(k * step);
                if (t < end) return t;
            }
        }
        return start.AddDays(1);
    }

    /// <summary>"পরে মনে করান" চাপলে: এখন + স্নুজ, তবে উইন্ডো শেষ হলে null (ওয়াক্ত শেষে আর নয়)।</summary>
    public static DateTime? SnoozeTime(Habit h, DateTime now)
    {
        var t = now.AddMinutes(Math.Max(h.SnoozeMin, 1));
        return t < now.Date.AddMinutes(h.EndMin) ? t : null;
    }
}
