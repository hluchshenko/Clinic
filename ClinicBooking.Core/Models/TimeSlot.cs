using System;

namespace ClinicBooking.Core.Models;

/// <summary>Часовий інтервал прийому (структура з ПР №8).</summary>
public readonly struct TimeSlot
{
    /// <summary>Початок інтервалу.</summary>
    public TimeSpan Start { get; }

    /// <summary>Кінець інтервалу.</summary>
    public TimeSpan End { get; }

    /// <summary>Створює інтервал; кидає ArgumentException, якщо він виходить за 08:00-20:00 або кінець не пізніше початку.</summary>
    public TimeSlot(TimeSpan start, TimeSpan end)
    {
        if (start < TimeSpan.FromHours(8) || end > TimeSpan.FromHours(20) || end <= start)
            throw new ArgumentException("Прийом має вміститися в робочі години клініки (08:00-20:00).");
        Start = start;
        End = end;
    }

    /// <summary>Тривалість у хвилинах.</summary>
    public int Minutes => (int)(End - Start).TotalMinutes;

    /// <summary>Чи потрапляє момент у інтервал (кінець не включається).</summary>
    public bool Contains(TimeSpan t) => t >= Start && t < End;

    /// <summary>Чи перетинається інтервал з іншим (дотик кінець-початок перетином не вважається).</summary>
    public bool Overlaps(TimeSlot other) => Start < other.End && other.Start < End;

    /// <summary>Створює інтервал за годиною й хвилиною початку та тривалістю.</summary>
    public static TimeSlot At(int hour, int minute, int lengthMinutes)
    {
        TimeSpan start = new TimeSpan(hour, minute, 0);
        return new TimeSlot(start, start + TimeSpan.FromMinutes(lengthMinutes));
    }

    /// <summary>Рядок виду 09:30-10:00.</summary>
    public override string ToString() => $"{Start:hh\\:mm}-{End:hh\\:mm}";
}
