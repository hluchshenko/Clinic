using System;
using System.Collections.Generic;
using ClinicBooking.Core.Models;
using ClinicBooking.Core.Repositories;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace ClinicBooking.Core.Services;

/// <summary>Нагадування пацієнту про майбутній прийом.</summary>
public sealed record Reminder(int AppointmentNumber, string PatientName, string Phone, string Text);

/// <summary>Процес 3 DFD «Нагадати про візит» (робота А3). Реальну відправку SMS у прототипі імітує інтерфейс.</summary>
public sealed class ReminderService
{
    private readonly IPatientRepository patients;
    private readonly IAppointmentRepository appointments;
    private readonly ILogger<ReminderService> logger;

    /// <summary>Сервіс отримує сховища через конструктор.</summary>
    public ReminderService(IPatientRepository patients, IAppointmentRepository appointments,
        ILogger<ReminderService>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(patients);
        ArgumentNullException.ThrowIfNull(appointments);
        this.patients = patients;
        this.appointments = appointments;
        this.logger = logger ?? NullLogger<ReminderService>.Instance;
    }

    /// <summary>
    /// Мініспецифікація: для кожного нескасованого запису на завтра взяти контакти пацієнта з D1
    /// і сформувати текст нагадування.
    /// </summary>
    public IReadOnlyList<Reminder> GetReminders(DateOnly today)
    {
        DateOnly target = today.AddDays(1);
        List<Reminder> result = new();
        foreach (Appointment a in appointments.GetAll())
        {
            if (a.Date != target || !a.IsActive)
                continue;

            Patient? patient = patients.Find(a.PatientId);
            if (patient is null)
                continue;

            string text = $"Нагадуємо: {patient.FullName}, завтра {a.Date:dd.MM.yyyy} о {a.Slot.Start:hh\\:mm} " +
                          $"прийом ({DisplayNames.SpecialtyName(a.Specialty)}).";
            result.Add(new Reminder(a.Number, patient.FullName, patient.Phone, text));
        }

        logger.LogInformation("Сформовано нагадувань на {Date}: {Count}", target, result.Count);
        return result;
    }
}
