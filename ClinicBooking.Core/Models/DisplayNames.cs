using System;

namespace ClinicBooking.Core.Models;

/// <summary>Українські назви значень перерахувань для виведення користувачу.</summary>
public static class DisplayNames
{
    /// <summary>Назва спеціальності лікаря.</summary>
    public static string SpecialtyName(Specialty s) => s switch
    {
        Specialty.Therapist => "Терапевт",
        Specialty.Cardiologist => "Кардіолог",
        Specialty.Neurologist => "Невролог",
        Specialty.Pediatrician => "Педіатр",
        Specialty.Dermatologist => "Дерматолог",
        _ => throw new ArgumentOutOfRangeException(nameof(s))
    };

    /// <summary>Назва цінової категорії.</summary>
    public static string CategoryName(PriceCategory c) => c switch
    {
        PriceCategory.Economy => "Економ",
        PriceCategory.Standard => "Стандарт",
        _ => "Преміум"
    };

    /// <summary>Назва статусу запису.</summary>
    public static string StatusName(AppointmentStatus s) => s switch
    {
        AppointmentStatus.Confirmed => "Підтверджений",
        AppointmentStatus.Rescheduled => "Перенесений",
        AppointmentStatus.Cancelled => "Скасований",
        _ => throw new ArgumentOutOfRangeException(nameof(s))
    };

    /// <summary>Назва статусу візиту.</summary>
    public static string StatusName(VisitStatus s) => s switch
    {
        VisitStatus.Arrived => "Прийшов",
        VisitStatus.Completed => "Проведено",
        VisitStatus.NoShow => "Неявка",
        _ => throw new ArgumentOutOfRangeException(nameof(s))
    };
}
