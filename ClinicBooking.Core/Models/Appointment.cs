using System;

namespace ClinicBooking.Core.Models;

/// <summary>
/// Запис на прийом (накопичувач D3). Абстрактний базовий клас ієрархії з ПР №9.
/// Спільні перевірки виконує базовий конструктор; станами керують методи переходів (OSTN).
/// </summary>
public abstract class Appointment
{
    /// <summary>Початок прийому клініки за словником даних.</summary>
    public static readonly TimeSpan WorkStart = TimeSpan.FromHours(9);

    /// <summary>Кінець прийому клініки за словником даних.</summary>
    public static readonly TimeSpan WorkEnd = TimeSpan.FromHours(19);

    private static int nextNumber = 1;

    /// <summary>Номер запису (ключ).</summary>
    public int Number { get; private set; }

    /// <summary>Код пацієнта (зовнішній ключ на D1).</summary>
    public int PatientId { get; }

    /// <summary>Спеціальність лікаря.</summary>
    public Specialty Specialty { get; }

    /// <summary>Дата прийому.</summary>
    public DateOnly Date { get; private set; }

    /// <summary>Інтервал прийому.</summary>
    public TimeSlot Slot { get; private set; }

    /// <summary>Поточний стан запису.</summary>
    public AppointmentStatus Status { get; private set; }

    /// <summary>Тривалість у хвилинах.</summary>
    public int Minutes => Slot.Minutes;

    /// <summary>Чи запис не скасовано.</summary>
    public bool IsActive => Status != AppointmentStatus.Cancelled;

    /// <summary>
    /// Базовий конструктор: перевіряє спільні дані й кидає ArgumentException.
    /// Параметр allowPastDate потрібен лише для відновлення старих записів із файлу.
    /// </summary>
    protected Appointment(int patientId, Specialty specialty, DateOnly date, TimeSlot slot, bool allowPastDate = false)
    {
        string? error = ValidateOwner(patientId, specialty) ?? ValidateSchedule(date, slot, allowPastDate);
        if (error is not null)
            throw new ArgumentException(error);

        Number = nextNumber++;
        PatientId = patientId;
        Specialty = specialty;
        Date = date;
        Slot = slot;
        Status = AppointmentStatus.Confirmed;
    }

    /// <summary>Назва виду запису.</summary>
    public abstract string Kind { get; }

    /// <summary>Частка знижки цього виду запису.</summary>
    public abstract decimal Discount { get; }

    /// <summary>Вартість прийому, округлена до копійок (поліморфний метод).</summary>
    public abstract decimal CalculateCost();

    /// <summary>Короткий опис запису; нащадки можуть перевизначити його та викликати base.</summary>
    public virtual string GetDescription() =>
        $"{Kind}, {DisplayNames.SpecialtyName(Specialty)}, {Date:dd.MM.yyyy} {Slot}";

    /// <summary>Вартість із заданою знижкою за методом Pricing.CalcTotal.</summary>
    protected decimal CostWith(decimal discount) =>
        Math.Round(Pricing.CalcTotal(Minutes, Specialty, discount), 2, MidpointRounding.AwayFromZero);

    /// <summary>Перевіряє, чи можна перенести запис на нові дату й час (запис не змінюється).</summary>
    public bool CanReschedule(DateOnly newDate, TimeSlot newSlot, out string error)
    {
        if (!IsTransitionAllowed(Status, AppointmentStatus.Rescheduled))
        {
            error = $"Запис у стані «{DisplayNames.StatusName(Status)}» перенести не можна.";
            return false;
        }

        string? problem = ValidateSchedule(newDate, newSlot, false);
        if (problem is not null)
        {
            error = problem;
            return false;
        }

        error = string.Empty;
        return true;
    }

    /// <summary>Переносить запис: перехід Підтверджений або Перенесений - Перенесений.</summary>
    public bool TryReschedule(DateOnly newDate, TimeSlot newSlot, out string error)
    {
        if (!CanReschedule(newDate, newSlot, out error))
            return false;

        Date = newDate;
        Slot = newSlot;
        Status = AppointmentStatus.Rescheduled;
        return true;
    }

    /// <summary>Скасовує запис: перехід Підтверджений або Перенесений - Скасований.</summary>
    public bool TryCancel(out string error)
    {
        if (!IsTransitionAllowed(Status, AppointmentStatus.Cancelled))
        {
            error = $"Запис у стані «{DisplayNames.StatusName(Status)}» скасувати не можна.";
            return false;
        }

        Status = AppointmentStatus.Cancelled;
        error = string.Empty;
        return true;
    }

    /// <summary>Відновлює номер і стан із файлу (лише для сховища).</summary>
    internal void RestoreState(int number, AppointmentStatus status)
    {
        if (number <= 0 || !Enum.IsDefined(status))
            throw new ArgumentException("Некоректний номер або стан запису у файлі.");

        Number = number;
        Status = status;
        if (number >= nextNumber)
            nextNumber = number + 1;
    }

    // Діаграма станів OSTN: усе, чого немає в цій таблиці, заборонено.
    private static bool IsTransitionAllowed(AppointmentStatus current, AppointmentStatus target) => (current, target) switch
    {
        (AppointmentStatus.Confirmed, AppointmentStatus.Rescheduled) => true,
        (AppointmentStatus.Confirmed, AppointmentStatus.Cancelled) => true,
        (AppointmentStatus.Rescheduled, AppointmentStatus.Rescheduled) => true,
        (AppointmentStatus.Rescheduled, AppointmentStatus.Cancelled) => true,
        _ => false
    };

    private static string? ValidateOwner(int patientId, Specialty specialty)
    {
        if (patientId <= 0)
            return "Код пацієнта має бути більше 0.";
        if (!Enum.IsDefined(specialty))
            return "Невідома спеціальність лікаря.";
        return null;
    }

    private static string? ValidateSchedule(DateOnly date, TimeSlot slot, bool allowPastDate)
    {
        if (!Pricing.IsValidDuration(slot.Minutes))
            return $"Тривалість прийому: {Pricing.MinMinutes}-{Pricing.MaxMinutes} хв із кроком {Pricing.MinuteStep}.";
        if (!allowPastDate && date < DateOnly.FromDateTime(DateTime.Today))
            return "Дата запису не може бути в минулому.";
        if (!WorkCalendar.IsWorkday(date))
            return "Запис можливий лише на робочі дні (пн-пт).";
        if (slot.Start < WorkStart || slot.End > WorkEnd)
            return "Прийом має вміститися в робочі години (09:00-19:00).";
        return null;
    }

    /// <summary>Рядок з номером, видом, станом, пацієнтом, лікарем, часом і вартістю.</summary>
    public override string ToString() =>
        $"№{Number} {Kind} [{DisplayNames.StatusName(Status)}]: пацієнт {PatientId}, " +
        $"{DisplayNames.SpecialtyName(Specialty)}, {Date:dd.MM.yyyy} {Slot} ({Minutes} хв), {CalculateCost():F2} грн";
}

/// <summary>Первинний запис: без знижки.</summary>
public sealed class PrimaryAppointment : Appointment
{
    /// <summary>Створює первинний запис.</summary>
    public PrimaryAppointment(int patientId, Specialty specialty, DateOnly date, TimeSlot slot)
        : base(patientId, specialty, date, slot)
    {
    }

    internal PrimaryAppointment(int patientId, Specialty specialty, DateOnly date, TimeSlot slot, bool allowPastDate)
        : base(patientId, specialty, date, slot, allowPastDate)
    {
    }

    /// <inheritdoc />
    public override string Kind => "Первинний";

    /// <inheritdoc />
    public override decimal Discount => 0m;

    /// <inheritdoc />
    public override decimal CalculateCost() => CostWith(Discount);
}

/// <summary>Повторний запис: знижка 20 %, для пільговика 60 %.</summary>
public sealed class RepeatAppointment : Appointment
{
    /// <summary>Чи пацієнт пільговий.</summary>
    public bool IsPrivileged { get; }

    /// <summary>Повний конструктор.</summary>
    public RepeatAppointment(int patientId, Specialty specialty, DateOnly date, TimeSlot slot, bool isPrivileged)
        : this(patientId, specialty, date, slot, isPrivileged, false)
    {
    }

    /// <summary>Коротший конструктор: звичайний (непільговий) повторний запис.</summary>
    public RepeatAppointment(int patientId, Specialty specialty, DateOnly date, TimeSlot slot)
        : this(patientId, specialty, date, slot, false, false)
    {
    }

    internal RepeatAppointment(int patientId, Specialty specialty, DateOnly date, TimeSlot slot,
        bool isPrivileged, bool allowPastDate)
        : base(patientId, specialty, date, slot, allowPastDate)
    {
        IsPrivileged = isPrivileged;
    }

    /// <inheritdoc />
    public override string Kind => IsPrivileged ? "Повторний (пільговий)" : "Повторний";

    /// <inheritdoc />
    public override decimal Discount => IsPrivileged ? 0.60m : 0.20m;

    /// <inheritdoc />
    public override decimal CalculateCost() => CostWith(Discount);

    /// <summary>Доповнює базовий опис відсотком знижки (виклик base).</summary>
    public override string GetDescription() =>
        base.GetDescription() + (IsPrivileged ? ", знижка 60 % (пільговий)" : ", знижка 20 %");
}

/// <summary>Пільговий запис: знижка 50 %.</summary>
public sealed class PreferentialAppointment : Appointment
{
    /// <summary>Створює пільговий запис.</summary>
    public PreferentialAppointment(int patientId, Specialty specialty, DateOnly date, TimeSlot slot)
        : base(patientId, specialty, date, slot)
    {
    }

    internal PreferentialAppointment(int patientId, Specialty specialty, DateOnly date, TimeSlot slot, bool allowPastDate)
        : base(patientId, specialty, date, slot, allowPastDate)
    {
    }

    /// <inheritdoc />
    public override string Kind => "Пільговий";

    /// <inheritdoc />
    public override decimal Discount => 0.50m;

    /// <inheritdoc />
    public override decimal CalculateCost() => CostWith(Discount);
}
