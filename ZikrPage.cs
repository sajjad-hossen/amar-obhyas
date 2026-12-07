namespace NamajHabits;

/// <summary>জিকির গণনা: প্রতিটি ট্যাপে +১। সব লক্ষ্য পূর্ণ হলে "দৈনিক জিকির" নিজে সম্পন্ন হয় ও রিমাইন্ডার থামে।</summary>
public class ZikrPage : ContentPage
{
    readonly VerticalStackLayout _list = new() { Spacing = 12, Padding = 16 };

    public ZikrPage()
    {
        Title = "জিকির গণনা";
        BackgroundColor = Color.FromArgb("#F6F7F5");
        Content = new ScrollView { Content = _list };
        Build();
    }

    void Build()
    {
        _list.Children.Clear();
        var now = DateTime.Now;
        foreach (var z in ZikrList.All)
        {
            var count = Db.ZikrCountFor(z.Id, now);
            var reached = count >= z.Target;
            var countLabel = new Label
            {
                Text = $"{MainPage.Bn(count.ToString())} / {MainPage.Bn(z.Target.ToString())}",
                FontSize = 20, FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb(reached ? "#2D6A4F" : "#222"), VerticalOptions = LayoutOptions.Center
            };
            var btn = new Button
            {
                Text = reached ? "পূর্ণ ✔" : "+ ১", BackgroundColor = Color.FromArgb(reached ? "#9CA3AF" : "#2D6A4F"),
                TextColor = Colors.White, CornerRadius = 28, HeightRequest = 56, WidthRequest = 90
            };
            var id = z.Id;
            btn.Clicked += (_, _) => { Db.AddZikr(id, DateTime.Now); AfterTap(); };

            _list.Children.Add(new Border
            {
                Padding = 14, BackgroundColor = Colors.White, StrokeThickness = 0,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 14 },
                Content = new Grid
                {
                    ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
                    ColumnSpacing = 10,
                    Children =
                    {
                        new VerticalStackLayout { Spacing = 3, Children =
                        {
                            new Label { Text = z.Arabic, FontSize = 26, TextColor = Color.FromArgb("#1B4332") },
                            new Label { Text = z.Name, FontSize = 16, FontAttributes = FontAttributes.Bold },
                            new Label { Text = "অর্থ: " + z.Meaning, FontSize = 13, TextColor = Color.FromArgb("#666") },
                            countLabel
                        }},
                        new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Children = { btn } }
                            .Also(v => Grid.SetColumn(v, 1))
                    }
                }
            });
        }
    }

    void AfterTap()
    {
        var now = DateTime.Now;
        if (ZikrList.All.All(z => Db.ZikrCountFor(z.Id, now) >= z.Target) && !Db.IsDone("zikr", now))
        {
            Db.SetDone("zikr", now, true);
#if ANDROID
            var h = Db.Get("zikr");
            if (h != null) Notifier.OnStateChanged(Android.App.Application.Context, h);
#endif
        }
        Build();
    }
}

