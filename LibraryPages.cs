using Microsoft.Maui.Controls.Shapes;

namespace NamajHabits;

static class UiExt { public static T Also<T>(this T t, Action<T> a) { a(t); return t; } }

/// <summary>কুরআন ও হাদিস — মূল মেনু</summary>
public class LibraryPage : ContentPage
{
    public LibraryPage()
    {
        Title = "কুরআন ও হাদিস";
        BackgroundColor = Color.FromArgb("#F6F7F5");
        Button B(string text, Func<Page> page) => new Button
        {
            Text = text, BackgroundColor = Color.FromArgb("#2D6A4F"), TextColor = Colors.White,
            CornerRadius = 14, HeightRequest = 56, FontSize = 17
        }.Also(b => b.Clicked += async (_, _) => await Navigation.PushAsync(page()));

        Content = new VerticalStackLayout
        {
            Padding = 20, Spacing = 14,
            Children =
            {
                B("সম্পূর্ণ কুরআন (সূরা তালিকা)", () => new SurahListPage()),
                B("বাছাই করা ১০০ আয়াত", () => new ReaderPage("বাছাই করা ১০০ আয়াত", p => LibraryApi.Top100Items(p))),
                B("হাদিস (ইমাম নববীর চল্লিশ হাদিস)", () => new ReaderPage("হাদিস", _ => LibraryApi.HadithItems())),
                new Label
                {
                    Text = "আরবি ও বাংলা অনুবাদ (মুহিউদ্দীন খান) ইন্টারনেট থেকে প্রথমবার নামে, এরপর অফলাইনেও পড়া যায়।",
                    FontSize = 12, TextColor = Color.FromArgb("#777")
                }
            }
        };
    }
}

public class SurahListPage : ContentPage
{
    readonly Label _status = new() { HorizontalOptions = LayoutOptions.Center, Margin = 20 };
    readonly CollectionView _list = new() { SelectionMode = SelectionMode.Single };

    public SurahListPage()
    {
        Title = "সূরা তালিকা";
        BackgroundColor = Color.FromArgb("#F6F7F5");
        _list.ItemsLayout = new LinearItemsLayout(ItemsLayoutOrientation.Vertical) { ItemSpacing = 8 };
        _list.ItemTemplate = new DataTemplate(() =>
        {
            var n = new Label { FontSize = 16, FontAttributes = FontAttributes.Bold };
            n.SetBinding(Label.TextProperty, new Binding(".", converter: new FuncConverter<SurahInfo>(s =>
                $"{MainPage.Bn(s.Number.ToString())}. {s.EnglishName}")));
            var a = new Label { FontSize = 20, HorizontalOptions = LayoutOptions.End, TextColor = Color.FromArgb("#1B4332") };
            a.SetBinding(Label.TextProperty, nameof(SurahInfo.ArabicName));
            var c = new Label { FontSize = 12, TextColor = Color.FromArgb("#777") };
            c.SetBinding(Label.TextProperty, new Binding(".", converter: new FuncConverter<SurahInfo>(s =>
                $"আয়াত: {MainPage.Bn(s.Ayahs.ToString())}")));
            return new Border
            {
                Padding = 12, BackgroundColor = Colors.White, StrokeThickness = 0,
                StrokeShape = new RoundRectangle { CornerRadius = 12 },
                Content = new Grid
                {
                    ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
                    Children =
                    {
                        new VerticalStackLayout { Children = { n, c } },
                        a.Also(x => Grid.SetColumn(x, 1))
                    }
                }
            };
        });
        _list.SelectionChanged += async (_, e) =>
        {
            if (e.CurrentSelection.FirstOrDefault() is SurahInfo s)
            {
                _list.SelectedItem = null;
                await Navigation.PushAsync(new ReaderPage($"সূরা {s.EnglishName}", _ => LibraryApi.SurahItems(s.Number)));
            }
        };
        Content = new Grid { Padding = 12, Children = { _list, _status } };
        _status.Text = "লোড হচ্ছে…";
        Load();
    }

    async void Load()
    {
        try { _list.ItemsSource = await LibraryApi.Surahs(); _status.IsVisible = false; }
        catch { _status.Text = "লোড করা যায়নি। ইন্টারনেট সংযোগ দিয়ে আবার চেষ্টা করুন।"; }
    }
}

/// <summary>আরবি + বাংলা অর্থসহ পড়ার সাধারণ পেজ (সূরা, ১০০ আয়াত ও হাদিস — সবার জন্য)</summary>
public class ReaderPage : ContentPage
{
    public ReaderPage(string title, Func<IProgress<string>, Task<List<ReadItem>>> load)
    {
        Title = title;
        BackgroundColor = Color.FromArgb("#F6F7F5");
        var status = new Label { Text = "লোড হচ্ছে…", HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
        var list = new CollectionView
        {
            ItemsLayout = new LinearItemsLayout(ItemsLayoutOrientation.Vertical) { ItemSpacing = 10 },
            ItemTemplate = new DataTemplate(() =>
            {
                var r = new Label { FontSize = 12, TextColor = Color.FromArgb("#2D6A4F"), FontAttributes = FontAttributes.Bold };
                r.SetBinding(Label.TextProperty, nameof(ReadItem.Ref));
                var a = new Label { FontSize = 24, HorizontalTextAlignment = TextAlignment.End, TextColor = Color.FromArgb("#1B4332"), LineHeight = 1.2 };
                a.SetBinding(Label.TextProperty, nameof(ReadItem.Arabic));
                var b = new Label { FontSize = 16, TextColor = Color.FromArgb("#222"), LineHeight = 1.3 };
                b.SetBinding(Label.TextProperty, nameof(ReadItem.Bengali));
                return new Border
                {
                    Padding = 14, BackgroundColor = Colors.White, StrokeThickness = 0,
                    StrokeShape = new RoundRectangle { CornerRadius = 14 },
                    Content = new VerticalStackLayout { Spacing = 8, Children = { r, a, b } }
                };
            })
        };
        Content = new Grid { Padding = 12, Children = { list, status } };

        var progress = new Progress<string>(t => status.Text = t);   // UI থ্রেডে তৈরি → বার্তা UI থ্রেডেই আসবে
        _ = Task.Run(async () =>
        {
            try
            {
                var items = await load(progress);
                MainThread.BeginInvokeOnMainThread(() => { list.ItemsSource = items; status.IsVisible = false; });
            }
            catch
            {
                MainThread.BeginInvokeOnMainThread(() => status.Text = "লোড করা যায়নি। ইন্টারনেট সংযোগ দিয়ে আবার চেষ্টা করুন।");
            }
        });
    }
}

sealed class FuncConverter<T>(Func<T, string> f) : IValueConverter
{
    public object? Convert(object? v, Type t, object? p, System.Globalization.CultureInfo c) => v is T x ? f(x) : "";
    public object? ConvertBack(object? v, Type t, object? p, System.Globalization.CultureInfo c) => throw new NotSupportedException();
}
