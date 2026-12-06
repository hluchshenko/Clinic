using System;
using System.Collections.Generic;

namespace ClinicBooking.Core.Models;

/// <summary>Налаштування тарифів. Значення за замовчуванням збігаються з ПР №7; у програмі їх можна змінити у файлі appsettings.json.</summary>
public sealed class TariffSettings
{
    /// <summary>Плата за відкриття візиту, грн.</summary>
    public decimal BaseFee { get; set; } = 300m;

    /// <summary>Ціна однієї хвилини, грн.</summary>
    public decimal PricePerMinute { get; set; } = 12m;

    /// <summary>Межа категорії Економ.</summary>
    public decimal EconomyLimit { get; set; } = 500m;

    /// <summary>Межа категорії Стандарт.</summary>
    public decimal StandardLimit { get; set; } = 900m;

    /// <summary>Коефіцієнти лікарів за назвою спеціальності (Therapist, Cardiologist, ...).</summary>
    public Dictionary<string, decimal> Coefficients { get; set; } = new()
    {
        ["Therapist"] = 1.00m,
        ["Cardiologist"] = 1.50m,
        ["Neurologist"] = 1.40m,
        ["Pediatrician"] = 1.10m,
        ["Dermatologist"] = 1.20m
    };

    /// <summary>Коефіцієнт вартості для спеціальності; кидає ArgumentOutOfRangeException, якщо його не задано.</summary>
    public decimal GetCoefficient(Specialty specialty)
    {
        if (Coefficients.TryGetValue(specialty.ToString(), out decimal coefficient))
            return coefficient;
        throw new ArgumentOutOfRangeException(nameof(specialty), "Для спеціальності не задано коефіцієнт.");
    }

    /// <summary>Перевіряє налаштування; повертає текст помилки або null, якщо все коректно.</summary>
    public string? Validate()
    {
        if (BaseFee < 0 || BaseFee > 100000m)
            return "BaseFee має бути від 0 до 100000.";
        if (PricePerMinute <= 0 || PricePerMinute > 10000m)
            return "PricePerMinute має бути більше 0 і не більше 10000.";
        if (EconomyLimit <= 0 || EconomyLimit >= StandardLimit)
            return "EconomyLimit має бути більше 0 і менше StandardLimit.";

        foreach (Specialty specialty in Enum.GetValues<Specialty>())
        {
            if (!Coefficients.TryGetValue(specialty.ToString(), out decimal coefficient))
                return $"Не задано коефіцієнт для {specialty}.";
            if (coefficient <= 0 || coefficient > 10m)
                return $"Коефіцієнт для {specialty} має бути більше 0 і не більше 10.";
        }

        return null;
    }
}
