using SQLite;

namespace NamajHabits;

public record ZikrDef(string Id, string Arabic, string Name, string Meaning, int Target);

public class ZikrCount
{
    [PrimaryKey] public string Key { get; set; } = "";   // id|yyyy-MM-dd
    public int Count { get; set; }
}

public static class ZikrList
{
    public static readonly ZikrDef[] All =
    {
        new("subhanallah", "سُبْحَانَ اللّٰهِ", "সুবহানাল্লাহ", "আল্লাহ পবিত্র", 33),
        new("alhamdulillah", "الْحَمْدُ لِلّٰهِ", "আলহামদুলিল্লাহ", "সকল প্রশংসা আল্লাহর", 33),
        new("allahuakbar", "اللّٰهُ أَكْبَرُ", "আল্লাহু আকবার", "আল্লাহ সবচেয়ে বড়", 33),
        new("istighfar", "أَسْتَغْفِرُ اللّٰهَ", "আস্তাগফিরুল্লাহ", "আমি আল্লাহর কাছে ক্ষমা চাই", 100),
        new("tawhid", "لَا إِلٰهَ إِلَّا اللّٰهُ", "লা ইলাহা ইল্লাল্লাহ", "আল্লাহ ছাড়া কোনো ইলাহ নেই", 100),
    };
}
