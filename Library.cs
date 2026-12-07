using SQLite;

namespace NamajHabits;

public class SurahInfo
{
    [PrimaryKey] public int Number { get; set; }
    public string ArabicName { get; set; } = "";
    public string EnglishName { get; set; } = "";
    public int Ayahs { get; set; }
}

public class QuranAyah
{
    [PrimaryKey] public string Key { get; set; } = "";   // "সূরা:আয়াত" (ইংরেজি সংখ্যা)
    public int Surah { get; set; }
    public int Ayah { get; set; }
    public string Arabic { get; set; } = "";
    public string Bengali { get; set; } = "";
}

public class HadithItem
{
    [PrimaryKey] public int Number { get; set; }
    public string Arabic { get; set; } = "";
    public string Bengali { get; set; } = "";
}

public record ReadItem(string Ref, string Arabic, string Bengali);
