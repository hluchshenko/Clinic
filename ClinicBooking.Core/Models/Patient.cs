using System;
using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace ClinicBooking.Core.Models;

/// <summary>Пацієнт клініки. Структура взята зі словника даних накопичувача D1 (ПР №6).</summary>
public sealed class Patient : IEquatable<Patient>
{
    /// <summary>Максимальна довжина ПІБ.</summary>
    public const int MaxNameLength = 100;

    /// <summary>Максимальна довжина номера паперової картки.</summary>
    public const int MaxCardLength = 20;

    private static readonly Regex PhonePattern = new(@"^\+380[0-9]{9}\z");
    private static int nextId = 1;

    /// <summary>Код пацієнта (ключ).</summary>
    public int Id { get; }

    /// <summary>ПІБ.</summary>
    public string FullName { get; private set; }

    /// <summary>Телефон у форматі +380XXXXXXXXX.</summary>
    public string Phone { get; private set; }

    /// <summary>Дата народження.</summary>
    public DateOnly BirthDate { get; }

    /// <summary>Номер паперової картки; null, якщо картки немає.</summary>
    public string? PaperCardNumber { get; private set; }

    /// <summary>Повний конструктор: перевіряє дані й кидає ArgumentException, якщо вони некоректні.</summary>
    public Patient(int id, string fullName, string phone, DateOnly birthDate, string? paperCardNumber)
    {
        string? error = Validate(id, fullName, phone, birthDate, paperCardNumber);
        if (error is not null)
            throw new ArgumentException(error);

        Id = id;
        FullName = fullName.Trim();
        Phone = phone;
        BirthDate = birthDate;
        PaperCardNumber = Normalize(paperCardNumber);

        if (id >= nextId)
            nextId = id + 1;
    }

    /// <summary>Конструктор без номера картки.</summary>
    public Patient(int id, string fullName, string phone, DateOnly birthDate)
        : this(id, fullName, phone, birthDate, null)
    {
    }

    /// <summary>Конструктор з автоматичним кодом.</summary>
    public Patient(string fullName, string phone, DateOnly birthDate)
        : this(nextId, fullName, phone, birthDate, null)
    {
    }

    /// <summary>Безпечне створення із заданим кодом: без винятку, з текстом помилки.</summary>
    public static bool TryCreate(int id, string? fullName, string? phone, DateOnly birthDate,
        string? paperCardNumber, [NotNullWhen(true)] out Patient? patient, out string error)
    {
        string? problem = Validate(id, fullName, phone, birthDate, paperCardNumber);
        if (problem is not null)
        {
            patient = null;
            error = problem;
            return false;
        }

        patient = new Patient(id, fullName!, phone!, birthDate, paperCardNumber);
        error = string.Empty;
        return true;
    }

    /// <summary>Безпечне створення з автоматичним кодом.</summary>
    public static bool TryCreate(string? fullName, string? phone, DateOnly birthDate,
        string? paperCardNumber, [NotNullWhen(true)] out Patient? patient, out string error)
    {
        return TryCreate(nextId, fullName, phone, birthDate, paperCardNumber, out patient, out error);
    }

    /// <summary>Змінює ПІБ, телефон і номер картки після повної перевірки; код і дата народження не змінюються.</summary>
    public bool TryUpdate(string? fullName, string? phone, string? paperCardNumber, out string error)
    {
        string? problem = Validate(Id, fullName, phone, BirthDate, paperCardNumber);
        if (problem is not null)
        {
            error = problem;
            return false;
        }

        FullName = fullName!.Trim();
        Phone = phone!;
        PaperCardNumber = Normalize(paperCardNumber);
        error = string.Empty;
        return true;
    }

    /// <summary>Змінює лише телефон.</summary>
    public bool TryChangePhone(string? newPhone, out string error)
    {
        if (newPhone is null || !PhonePattern.IsMatch(newPhone))
        {
            error = "Телефон має формат +380XXXXXXXXX.";
            return false;
        }

        Phone = newPhone;
        error = string.Empty;
        return true;
    }

    private static string? Validate(int id, string? fullName, string? phone, DateOnly birthDate,
        string? paperCardNumber)
    {
        if (id <= 0)
            return "Код пацієнта має бути цілим числом більше 0.";
        if (string.IsNullOrWhiteSpace(fullName))
            return "ПІБ не може бути порожнім.";
        if (fullName.Trim().Length > MaxNameLength)
            return $"ПІБ не може бути довшим за {MaxNameLength} символів.";
        if (phone is null || !PhonePattern.IsMatch(phone))
            return "Телефон має формат +380XXXXXXXXX.";
        if (birthDate > DateOnly.FromDateTime(DateTime.Today))
            return "Дата народження не може бути в майбутньому.";
        if (!string.IsNullOrWhiteSpace(paperCardNumber) && paperCardNumber.Trim().Length > MaxCardLength)
            return $"Номер паперової картки не може бути довшим за {MaxCardLength} символів.";
        return null;
    }

    private static string? Normalize(string? card) =>
        string.IsNullOrWhiteSpace(card) ? null : card.Trim();

    /// <summary>Пацієнти рівні, якщо рівні коди.</summary>
    public bool Equals(Patient? other) => other is not null && Id == other.Id;

    /// <inheritdoc />
    public override bool Equals(object? obj) => Equals(obj as Patient);

    /// <inheritdoc />
    public override int GetHashCode() => Id.GetHashCode();

    /// <summary>Рядок виду [1] ПІБ, телефон, нар. дд.мм.рррр, картка: ...</summary>
    public override string ToString() =>
        $"[{Id}] {FullName}, {Phone}, нар. {BirthDate:dd.MM.yyyy}, картка: {PaperCardNumber ?? "—"}";
}
