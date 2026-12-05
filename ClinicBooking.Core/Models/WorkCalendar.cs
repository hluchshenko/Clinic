using System;

namespace ClinicBooking.Core.Models;

/// <summary>Робочий календар клініки: прийом лише з понеділка по п'ятницю.</summary>
public static class WorkCalendar
{
    /// <summary>Чи є дата робочим днем (пн-пт).</summary>
    public static bool IsWorkday(DateOnly date) =>
        date.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday);

    /// <summary>Найближчий робочий день після заданої дати.</summary>
    public static DateOnly NextWorkday(DateOnly after)
    {
        DateOnly d = after.AddDays(1);
        while (!IsWorkday(d))
            d = d.AddDays(1);
        return d;
    }
}
