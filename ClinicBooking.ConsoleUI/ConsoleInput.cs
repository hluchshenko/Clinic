using System;
using System.Globalization;
using ClinicBooking.Core.Models;

namespace ClinicBooking.ConsoleUI;

/// <summary>Статичний клас безпечного введення: некоректні дані ніколи не призводять до аварійного завершення.</summary>
public static class ConsoleInput
{
    private const string InvalidInput = "Некоректне значення, спробуйте ще раз.\n";

    /// <summary>Читає рядок; якщо введення закрито, кидає EndOfStreamException.</summary>
    public static string ReadLine()
    {
        string? line = Console.ReadLine();
        if (line is null)
            throw new System.IO.EndOfStreamException("Введення завершено.");
        return line;
    }

    /// <summary>Читає рядок і прибирає зайві пробіли.</summary>
    public static string ReadText(string prompt)
    {
        Console.Write(prompt);
        return ReadLine().Trim();
    }

    /// <summary>Розбирає дату у форматі дд.мм.рррр (також д.м.рррр).</summary>
    public static bool TryParseDate(string? text, out DateOnly value) =>
        DateOnly.TryParseExact(text?.Trim(), new[] { "dd.MM.yyyy", "d.M.yyyy" },
            CultureInfo.InvariantCulture, DateTimeStyles.None, out value);

    /// <summary>Розбирає час у форматі год:хв.</summary>
    public static bool TryParseTime(string? text, out TimeSpan value) =>
        TimeSpan.TryParseExact(text?.Trim(), new[] { @"h\:mm", @"hh\:mm" }, CultureInfo.InvariantCulture, out value);

    /// <summary>Номер пункту меню; нечислове введення дає -1.</summary>
    public static int ReadMenuChoice() => int.TryParse(ReadLine().Trim(), out int choice) ? choice : -1;

    /// <summary>Читає ціле число в межах, поки введення не стане коректним.</summary>
    public static int ReadInt(string prompt, int min, int max)
    {
        while (true)
        {
            Console.Write(prompt);
            if (int.TryParse(ReadLine().Trim(), out int value) && value >= min && value <= max)
                return value;
            Console.WriteLine(InvalidInput);
        }
    }

    /// <summary>Читає дату, поки введення не стане коректним.</summary>
    public static DateOnly ReadDate(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            if (TryParseDate(ReadLine(), out DateOnly value))
                return value;
            Console.WriteLine(InvalidInput);
        }
    }

    /// <summary>Читає відповідь так або ні.</summary>
    public static bool ReadYesNo(string question)
    {
        while (true)
        {
            Console.Write(question);
            string answer = ReadLine().Trim().ToLower();
            if (answer == "т" || answer == "так" || answer == "y" || answer == "yes")
                return true;
            if (answer == "н" || answer == "ні" || answer == "n" || answer == "no")
                return false;
            Console.WriteLine("Введіть 'т' або 'н'.");
        }
    }

    /// <summary>Читає тривалість прийому: 15-60 хв із кроком 5.</summary>
    public static int ReadMinutes()
    {
        while (true)
        {
            Console.Write($"Тривалість візиту, хв ({Pricing.MinMinutes}-{Pricing.MaxMinutes}, крок {Pricing.MinuteStep}): ");
            if (int.TryParse(ReadLine().Trim(), out int minutes) && Pricing.IsValidDuration(minutes))
                return minutes;
            Console.WriteLine(InvalidInput);
        }
    }

    /// <summary>Читає спеціальність лікаря зі списку.</summary>
    public static Specialty ReadSpecialty()
    {
        Specialty[] all = Enum.GetValues<Specialty>();
        Console.WriteLine("Спеціальність лікаря:");
        foreach (Specialty s in all)
            Console.WriteLine($"  [{(int)s}] {DisplayNames.SpecialtyName(s)}");
        int number = ReadInt($"Оберіть (1-{all.Length}): ", 1, all.Length);
        return (Specialty)number;
    }

    /// <summary>Читає початок прийому й будує інтервал заданої тривалості.</summary>
    public static TimeSlot ReadSlot(int minutes)
    {
        while (true)
        {
            Console.Write("Початок прийому (год:хв, наприклад 09:30): ");
            if (!TryParseTime(ReadLine(), out TimeSpan start))
            {
                Console.WriteLine(InvalidInput);
                continue;
            }

            try
            {
                return new TimeSlot(start, start + TimeSpan.FromMinutes(minutes));
            }
            catch (ArgumentException ex)
            {
                Console.WriteLine(ex.Message + "\n");
            }
        }
    }
}
