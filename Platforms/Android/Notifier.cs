using Android.App;
using Android.Content;
using Android.OS;
using AndroidX.Core.App;

namespace NamajHabits;

public static class Notifier
{
    public const string Channel = "habits_bn";
    public const string ActFire = "com.sajjadhossen.amarobhyas.FIRE";
    public const string ActYes = "com.sajjadhossen.amarobhyas.YES";
    public const string ActLater = "com.sajjadhossen.amarobhyas.LATER";
    const string ExtraId = "id";

    static PendingIntentFlags Flags => PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable;

    static PendingIntent Pi(Context c, Habit h, int slot, string action)
    {
        var i = new Intent(c, typeof(ReminderReceiver)).SetAction(action).PutExtra(ExtraId, h.Id);
        return PendingIntent.GetBroadcast(c, h.Code * 10 + slot, i, Flags)!;
    }

    public static void EnsureChannel(Context c)
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(26)) return;
        var ch = new NotificationChannel(Channel, "অভ্যাসের রিমাইন্ডার", NotificationImportance.High)
        { Description = "নামাজ, জিকির, দান ও অন্যান্য দৈনিক অভ্যাসের রিমাইন্ডার" };
        ((NotificationManager)c.GetSystemService(Context.NotificationService)!).CreateNotificationChannel(ch);
    }

    // ---------- অ্যালার্ম ----------
    public static void SetAlarm(Context c, Habit h, DateTime when)
    {
        var am = (AlarmManager)c.GetSystemService(Context.AlarmService)!;
        var ms = new DateTimeOffset(when).ToUnixTimeMilliseconds();
        var pi = Pi(c, h, 0, ActFire);
        if (!OperatingSystem.IsAndroidVersionAtLeast(31) || am.CanScheduleExactAlarms())
            am.SetExactAndAllowWhileIdle(AlarmType.RtcWakeup, ms, pi);
        else
            am.SetAndAllowWhileIdle(AlarmType.RtcWakeup, ms, pi);
    }

    public static void CancelAlarm(Context c, Habit h) =>
        ((AlarmManager)c.GetSystemService(Context.AlarmService)!).Cancel(Pi(c, h, 0, ActFire));

    public static void ScheduleNext(Context c, Habit h)
    {
        var now = DateTime.Now;
        var next = ReminderRules.NextReminder(h, now, Db.IsDone(h.Id, now));
        if (next is { } t) SetAlarm(c, h, t); else CancelAlarm(c, h);
    }

    public static void RescheduleAll(Context c)
    {
        foreach (var h in Db.Habits()) ScheduleNext(c, h);
    }

    /// <summary>অ্যাপের চেকলিস্ট থেকে টিক/আনটিক করলে: নোটিফিকেশন সরান ও অ্যালার্ম নতুন করে বসান।</summary>
    public static void OnStateChanged(Context c, Habit h)
    {
        Dismiss(c, h);
        ScheduleNext(c, h);
    }

    public static void Dismiss(Context c, Habit h) =>
        ((NotificationManager)c.GetSystemService(Context.NotificationService)!).Cancel(h.Code);

    // ---------- নোটিফিকেশন ----------
    static string Cut(string t, int n) => t.Length <= n ? t : t[..n].TrimEnd() + "…";

    /// <summary>আজকের আয়াত/হাদিসে ক্যাশ করা আরবি + বাংলা টেক্সট; না থাকলে সাধারণ বার্তা।</summary>
    static (string body, string big) Content(Habit h, DateTime now)
    {
        ReadItem? item = h.Id switch
        {
            "daily_ayat" => LibraryApi.TodayAyatCached(now),
            "daily_hadith" => LibraryApi.TodayHadithCached(now),
            _ => null
        };
        if (item == null) return (h.Body, h.Body);
        var bn = Cut(item.Bengali, 400);
        var nl = System.Environment.NewLine + System.Environment.NewLine;
        var ar = h.Id == "daily_hadith" ? "" : item.Arabic + nl;   // হাদিসের আরবি অনেক লম্বা — নোটিফিকেশনে শুধু বাংলা
        return (Cut(item.Bengali, 90), ar + bn + nl + "— " + item.Ref);
    }

    public static void Show(Context c, Habit h)
    {
        EnsureChannel(c);
        var open = c.PackageManager!.GetLaunchIntentForPackage(c.PackageName!);
        var openPi = PendingIntent.GetActivity(c, h.Code * 10 + 9, open, Flags);

        var now = DateTime.Now;
        var untilEndMs = (long)(now.Date.AddMinutes(h.EndMin) - now).TotalMilliseconds;

        var (body, big) = Content(h, now);
        var b = new NotificationCompat.Builder(c, Channel)
            .SetSmallIcon(NamajHabits.Resource.Drawable.ic_stat)
            .SetContentTitle(h.Title)
            .SetContentText(body)
            .SetStyle(new NotificationCompat.BigTextStyle().BigText(big))
            .SetPriority(NotificationCompat.PriorityHigh)
            .SetCategory(NotificationCompat.CategoryReminder)
            .SetContentIntent(openPi)
            .SetOnlyAlertOnce(false)
            .AddAction(0, h.YesText, Pi(c, h, 1, ActYes))
            .AddAction(0, h.LaterText, Pi(c, h, 2, ActLater));

        // ওয়াক্ত/উইন্ডো শেষ হলে নোটিফিকেশন নিজে থেকেই মুছে যাবে
        if (untilEndMs > 0) b.SetTimeoutAfter(untilEndMs);

        ((NotificationManager)c.GetSystemService(Context.NotificationService)!).Notify(h.Code, b.Build());
    }
}

[BroadcastReceiver(Enabled = true, Exported = false)]
public class ReminderReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? c, Intent? i)
    {
        if (c == null || i == null) return;
        try { Handle(c, i); }
        catch (Exception ex) { Android.Util.Log.Error("NamajHabits", ex.ToString()); }
    }

    void Handle(Context c, Intent i)
    {
        PrayerApi.ApplyToday();
        var h = Db.Get(i.GetStringExtra("id") ?? "");
        if (h == null) return;

        var now = DateTime.Now;
        var done = Db.IsDone(h.Id, now);
        Android.Util.Log.Info("NamajHabits", $"recv {i.Action} {h.Id} now={now:HH:mm} done={done} inWin={ReminderRules.InWindow(h, now)}");

        switch (i.Action)
        {
            case Notifier.ActFire:
                // সম্পন্ন হলে বা ওয়াক্ত/উইন্ডোর বাইরে হলে কিছু দেখাবে না
                if (!done && ReminderRules.InWindow(h, now)) Notifier.Show(c, h);
                Notifier.ScheduleNext(c, h);
                break;

            case Notifier.ActYes:
                Db.SetDone(h.Id, now, true);
                Notifier.Dismiss(c, h);
                Notifier.ScheduleNext(c, h);   // → আগামীকালের শুরু
                break;

            case Notifier.ActLater:
                Notifier.Dismiss(c, h);
                if (ReminderRules.SnoozeTime(h, now) is { } t) Notifier.SetAlarm(c, h, t);
                else Notifier.ScheduleNext(c, h);   // ওয়াক্ত শেষ → আর নয়
                break;
        }
    }
}

[BroadcastReceiver(Enabled = true, Exported = true)]
[IntentFilter(new[] { Intent.ActionBootCompleted, Intent.ActionMyPackageReplaced })]
public class BootReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? c, Intent? i)
    {
        if (c == null) return;
        Notifier.EnsureChannel(c);
        Notifier.RescheduleAll(c);
    }
}
