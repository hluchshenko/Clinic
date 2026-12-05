using System;

namespace ClinicBooking.Core.Models;

/// <summary>
/// Візит пацієнта (накопичувач D4). Стани й переходи OSTN:
/// (немає) - Прийшов - Проведено; (немає) - Неявка. Інші переходи заборонені.
/// </summary>
public sealed class Visit
{
    /// <summary>Максимальна сума оплати за словником даних, грн.</summary>
    public const decimal MaxAmount = 100000m;

    private static int nextNumber = 1;

    /// <summary>Номер візиту (ключ).</summary>
    public int Number { get; private set; }

    /// <summary>Номер запису на прийом (зовнішній ключ на D3).</summary>
    public int AppointmentNumber { get; }

    /// <summary>Поточний стан візиту.</summary>
    public VisitStatus Status { get; private set; }

    /// <summary>Сума оплати; null, доки прийом не проведено.</summary>
    public decimal? Amount { get; private set; }

    /// <summary>Номер квитанції; null, доки прийом не проведено.</summary>
    public string? ReceiptNumber { get; private set; }

    private Visit(int appointmentNumber, VisitStatus status)
    {
        if (appointmentNumber <= 0)
            throw new ArgumentException("Номер запису має бути більше 0.");

        Number = nextNumber++;
        AppointmentNumber = appointmentNumber;
        Status = status;
    }

    /// <summary>Створює візит у стані Прийшов (гілка XOR «пацієнт прийшов»).</summary>
    public static Visit CreateArrived(int appointmentNumber) => new(appointmentNumber, VisitStatus.Arrived);

    /// <summary>Створює візит у стані Неявка (гілка XOR «пацієнт не з'явився»).</summary>
    public static Visit CreateNoShow(int appointmentNumber) => new(appointmentNumber, VisitStatus.NoShow);

    /// <summary>Проводить прийом і фіксує оплату: перехід Прийшов - Проведено.</summary>
    public bool TryComplete(decimal amount, out string error)
    {
        if (!IsTransitionAllowed(Status, VisitStatus.Completed))
        {
            error = $"Візит у стані «{DisplayNames.StatusName(Status)}» провести не можна.";
            return false;
        }

        if (amount < 0 || amount > MaxAmount)
        {
            error = $"Сума оплати має бути від 0 до {MaxAmount:F0} грн.";
            return false;
        }

        Amount = amount;
        ReceiptNumber = $"R-{Number:D6}";
        Status = VisitStatus.Completed;
        error = string.Empty;
        return true;
    }

    /// <summary>Відновлює візит із файлу (лише для сховища).</summary>
    internal static Visit Restore(int number, int appointmentNumber, VisitStatus status, decimal? amount,
        string? receiptNumber)
    {
        if (number <= 0 || !Enum.IsDefined(status))
            throw new ArgumentException("Некоректний номер або стан візиту у файлі.");

        Visit visit = new(appointmentNumber, status)
        {
            Number = number,
            Amount = amount,
            ReceiptNumber = receiptNumber
        };
        if (number >= nextNumber)
            nextNumber = number + 1;
        return visit;
    }

    private static bool IsTransitionAllowed(VisitStatus current, VisitStatus target) => (current, target) switch
    {
        (VisitStatus.Arrived, VisitStatus.Completed) => true,
        _ => false
    };

    /// <summary>Рядок з номером візиту, записом, станом і (якщо є) оплатою.</summary>
    public override string ToString() =>
        $"Візит №{Number}: запис №{AppointmentNumber}, {DisplayNames.StatusName(Status)}" +
        (Amount is null ? string.Empty : $", сума {Amount:F2} грн, квитанція {ReceiptNumber}");
}
