using SQLite;

namespace NamajHabits;

public enum HabitKind { Salah = 0, Daily = 1 }

/// <summary>একটি অভ্যাস/রিমাইন্ডার আইটেম। সময়গুলো দিনের শুরু থেকে মিনিটে (০–১৪৩৯)।</summary>
public class Habit
{
    [PrimaryKey] public string Id { get; set; } = "";
    public int Code { get; set; }            // নোটিফিকেশন/অ্যালার্মের স্থির সংখ্যা
    public int SortOrder { get; set; }
    public bool Enabled { get; set; } = true;
    public HabitKind Kind { get; set; }

    public string Name { get; set; } = "";      // চেকলিস্টে দেখানো নাম
    public string Title { get; set; } = "";     // নোটিফিকেশন শিরোনাম
    public string Body { get; set; } = "";      // নোটিফিকেশন বার্তা
    public string YesText { get; set; } = "";   // অ্যাকশন বাটন ১
    public string LaterText { get; set; } = ""; // অ্যাকশন বাটন ২

    public int StartMin { get; set; }    // রিমাইন্ডার শুরু (সালাতের জন্য ওয়াক্ত শুরু)
    public int EndMin { get; set; }      // রিমাইন্ডার শেষ (সালাতের জন্য ওয়াক্ত শেষ)
    public int IntervalMin { get; set; } // কত মিনিট পর পর মনে করাবে
    public int SnoozeMin { get; set; }   // "পরে" চাপলে কত মিনিট পর
}

/// <summary>রেকর্ড থাকা মানেই ওই দিন আইটেমটি সম্পন্ন। Key = "{habitId}|{yyyy-MM-dd}"</summary>
public class DayLog
{
    [PrimaryKey] public string Key { get; set; } = "";
    public string HabitId { get; set; } = "";
    public string Date { get; set; } = "";
    public DateTime DoneAt { get; set; }
}
