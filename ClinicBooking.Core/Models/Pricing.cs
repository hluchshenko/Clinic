using System;

namespace ClinicBooking.Core.Models;

/// <summary>Правила розрахунку вартості прийому: формула й таблиця прийняття рішень з ПР №7 і ПР №8.</summary>
public static class Pricing
{
    private static TariffSettings settings = new();

    /// <summary>Поточні налаштування тарифів.</summary>
    public static TariffSettings Settings => settings;

    /// <summary>Застосовує налаштування тарифів; кидає ArgumentException, якщо вони некоректні.</summary>
    public static void Configure(TariffSettings newSettings)
    {
        ArgumentNullException.ThrowIfNull(newSettings);
        string? error = newSettings.Validate();
        if (error is not null)
            throw new ArgumentException(error);
        settings = newSettings;
    }

    /// <summary>Плата за відкриття візиту, грн.</summary>
    public static decimal BaseFee => settings.BaseFee;

    /// <summary>Ціна однієї хвилини, грн.</summary>
    public static decimal PricePerMinute => settings.PricePerMinute;

    /// <summary>Мінімальна тривалість прийому, хв.</summary>
    public const int MinMinutes = 15;

    /// <summary>Максимальна тривалість прийому, хв.</summary>
    public const int MaxMinutes = 60;

    /// <summary>Крок тривалості, хв.</summary>
    public const int MinuteStep = 5;

    /// <summary>Межа категорії Економ (вартість нижче).</summary>
    public static decimal EconomyLimit => settings.EconomyLimit;

    /// <summary>Межа категорії Стандарт (вартість нижче; від неї починається Преміум).</summary>
    public static decimal StandardLimit => settings.StandardLimit;

    /// <summary>Таблиця прийняття рішень (ПР №7): частка знижки за ознаками повторного візиту й пільги.</summary>
    public static decimal GetDiscount(bool isRepeat, bool isPrivileged)
    {
        return (isRepeat, isPrivileged) switch
        {
            (true, true) => 0.60m,
            (true, false) => 0.20m,
            (false, true) => 0.50m,
            (false, false) => 0m
        };
    }

    /// <summary>Коефіцієнт вартості за спеціальністю лікаря.</summary>
    public static decimal SpecialtyCoefficient(Specialty s) => settings.GetCoefficient(s);

    /// <summary>Вартість без знижки.</summary>
    public static decimal CalcGross(int minutes, Specialty s) =>
        (settings.BaseFee + settings.PricePerMinute * minutes) * settings.GetCoefficient(s);

    /// <summary>Підсумкова вартість зі знижкою.</summary>
    public static decimal CalcTotal(int minutes, Specialty s, decimal discount) =>
        CalcGross(minutes, s) * (1 - discount);

    /// <summary>Цінова категорія за підсумковою вартістю.</summary>
    public static PriceCategory GetCategory(decimal total)
    {
        if (total < EconomyLimit) return PriceCategory.Economy;
        if (total < StandardLimit) return PriceCategory.Standard;
        return PriceCategory.Premium;
    }

    /// <summary>Чи допустима тривалість: від 15 до 60 хвилин із кроком 5.</summary>
    public static bool IsValidDuration(int minutes) =>
        minutes >= MinMinutes && minutes <= MaxMinutes && minutes % MinuteStep == 0;
}
