using System.Globalization;

namespace NamajHabits;

public class Row
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string TimeText { get; init; } = "";
    public bool Done { get; init; }
    public string StatusText => Done ? "✔ আজ সম্পন্ন" : "⏳ এখনও বাকি";
    public Color StatusColor => Done ? Color.FromArgb("#2D6A4F") : Color.FromArgb("#B45309");
    public string ButtonText => Done ? "সম্পন্ন ✔" : "হ্যাঁ, করেছি";
    public Color ButtonColor => Done ? Color.FromArgb("#9CA3AF") : Color.FromArgb("#2D6A4F");
}

public partial class MainPage : ContentPage
{
    public MainPage()
    {
        InitializeComponent();
        ToolbarItems.Add(new ToolbarItem("কুরআন ও হাদিস", null, async () => await Navigation.PushAsync(new LibraryPage())));
        ToolbarItems.Add(new ToolbarItem("জিকির গণনা", null, async () => await Navigation.PushAsync(new ZikrPage())));
    }

    /// <summary>ইংরেজি সংখ্যাকে বাংলা সংখ্যায় (০–৯) রূপান্তর।</summary>
    public static string Bn(string s) =>
        string.Concat(s.Select(c => c is >= '0' and <= '9' ? (char)('০' + (c - '0')) : c));

    static string Hm(int min) => Bn($"{min / 60:00}:{min % 60:00}");

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        PrayerApi.ApplyToday();
        _ = Task.Run(async () => { if (await PrayerApi.RefreshAsync()) { PrayerApi.ApplyToday(); MainThread.BeginInvokeOnMainThread(() => { Reload();  }); } });
#if ANDROID
        await Permissions.RequestAsync<Permissions.PostNotifications>();
        var ctx = Android.App.Application.Context;
        Notifier.EnsureChannel(ctx);
        Notifier.RescheduleAll(ctx);
        Reload();
        await AskExactAlarmAsync(ctx);
#endif
        _ = Task.Run(LibraryApi.PrefetchToday);
        Reload();
    }

#if ANDROID
    // Android ১৪+ এ সঠিক সময়ের অ্যালার্ম ডিফল্টভাবে বন্ধ — ব্যবহারকারীকে সেটিংসে অনুমতি দিতে বলি
    async Task AskExactAlarmAsync(Android.Content.Context ctx)
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(31)) return;
        var am = (Android.App.AlarmManager)ctx.GetSystemService(Android.Content.Context.AlarmService)!;
        if (am.CanScheduleExactAlarms()) return;
        var ok = await DisplayAlertAsync("সঠিক সময়ে রিমাইন্ডার", "নামাজ ও অন্যান্য রিমাইন্ডার ঠিক সময়ে পেতে 'অ্যালার্ম ও রিমাইন্ডার' অনুমতি চালু করুন।", "সেটিংসে যান", "পরে");
        if (ok)
        {
            var i = new Android.Content.Intent(Android.Provider.Settings.ActionRequestScheduleExactAlarm,
                Android.Net.Uri.Parse("package:" + ctx.PackageName));
            i.AddFlags(Android.Content.ActivityFlags.NewTask);
            ctx.StartActivity(i);
        }
    }
#endif

    void Reload()
    {
        var now = DateTime.Now;
        var rows = Db.Habits().Select(h => new Row
        {
            Id = h.Id,
            Name = h.Name,
            Done = Db.IsDone(h.Id, now),
            TimeText = (h.Kind == HabitKind.Salah ? "ওয়াক্ত: " : "সময়: ") + $"{Hm(h.StartMin)} – {Hm(h.EndMin)}"
        }).ToList();

        List.ItemsSource = rows;
        SummaryLabel.Text = $"আজ সম্পন্ন: {Bn(rows.Count(r => r.Done).ToString())}/{Bn(rows.Count.ToString())}";
        try { DateLabel.Text = Bn(now.ToString("dddd, d MMMM yyyy", new CultureInfo("bn-BD"))); }
        catch { DateLabel.Text = Bn(now.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)); }
    }

    void OnToggle(object? sender, EventArgs e)
    {
        if (sender is not Button { BindingContext: Row row }) return;
        var now = DateTime.Now;
        Db.SetDone(row.Id, now, !row.Done);
#if ANDROID
        var h = Db.Get(row.Id);
        if (h != null) Notifier.OnStateChanged(Android.App.Application.Context, h);
#endif
        Reload();
    }
}
