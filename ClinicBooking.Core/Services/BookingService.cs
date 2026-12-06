using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using ClinicBooking.Core.Models;
using ClinicBooking.Core.Repositories;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace ClinicBooking.Core.Services;

/// <summary>Процес 2 DFD «Записати пацієнта на прийом» (робота А2): запис, перенесення, скасування.</summary>
public sealed class BookingService
{
    private readonly IPatientRepository patients;
    private readonly IAppointmentRepository appointments;
    private readonly IVisitRepository visits;
    private readonly ILogger<BookingService> logger;

    /// <summary>Сервіс отримує сховища через конструктор.</summary>
    public BookingService(IPatientRepository patients, IAppointmentRepository appointments, IVisitRepository visits,
        ILogger<BookingService>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(patients);
        ArgumentNullException.ThrowIfNull(appointments);
        ArgumentNullException.ThrowIfNull(visits);
        this.patients = patients;
        this.appointments = appointments;
        this.visits = visits;
        this.logger = logger ?? NullLogger<BookingService>.Instance;
    }

    /// <summary>
    /// Записує пацієнта. Мініспецифікація: пацієнт має існувати в D1; дані перевіряє модель; час лікаря має бути
    /// вільним (D3); запис зберігається зі станом «Підтверджений».
    /// </summary>
    public bool TryBook(bool isRepeat, bool isPrivileged, int patientId, Specialty specialty, DateOnly date,
        TimeSlot slot, [NotNullWhen(true)] out Appointment? appointment, out string error)
    {
        appointment = null;
        if (patients.Find(patientId) is null)
        {
            error = "Пацієнта з таким кодом немає. Спочатку зареєструйте його.";
            logger.LogWarning("Запис відхилено: пацієнта {PatientId} немає", patientId);
            return false;
        }

        Appointment created;
        try
        {
            created = AppointmentFactory.Create(isRepeat, isPrivileged, patientId, specialty, date, slot);
        }
        catch (ArgumentException ex)
        {
            error = ex.Message;
            logger.LogWarning("Запис відхилено: {Error}", ex.Message);
            return false;
        }

        if (HasOverlap(specialty, date, slot, null))
        {
            error = "Цей час у лікаря вже зайнято.";
            logger.LogWarning("Запис відхилено: час {Date} {Slot} у лікаря {Specialty} зайнято", date, slot, specialty);
            return false;
        }

        if (!appointments.Add(created))
        {
            error = "Не вдалося зберегти запис.";
            return false;
        }

        appointment = created;
        error = string.Empty;
        logger.LogInformation("Створено запис {Number}: пацієнт {PatientId}, {Specialty}, {Date} {Slot}",
            created.Number, patientId, specialty, date, slot);
        return true;
    }

    /// <summary>Чи перетинається інтервал з активним записом того самого лікаря в той самий день.</summary>
    public bool HasOverlap(Specialty specialty, DateOnly date, TimeSlot slot, int? ignoreNumber) =>
        appointments.GetAll().Any(a => a.IsActive
                                       && a.Specialty == specialty
                                       && a.Date == date
                                       && a.Number != ignoreNumber
                                       && a.Slot.Overlaps(slot));

    /// <summary>Переносить запис на нову дату й час.</summary>
    public bool TryReschedule(int number, DateOnly newDate, TimeSlot newSlot, out string error)
    {
        Appointment? appointment = appointments.Find(number);
        if (appointment is null)
        {
            error = "Запису з таким номером немає.";
            return false;
        }

        if (visits.FindByAppointment(number) is not null)
        {
            error = "За цим записом візит уже зафіксовано.";
            return false;
        }

        if (!appointment.CanReschedule(newDate, newSlot, out error))
            return false;

        if (HasOverlap(appointment.Specialty, newDate, newSlot, appointment.Number))
        {
            error = "Цей час у лікаря вже зайнято.";
            return false;
        }

        if (!appointment.TryReschedule(newDate, newSlot, out error))
            return false;

        if (!appointments.Update(appointment))
        {
            error = "Не вдалося зберегти запис.";
            return false;
        }

        logger.LogInformation("Запис {Number} перенесено на {Date} {Slot}", number, newDate, newSlot);
        return true;
    }

    /// <summary>Скасовує запис; час лікаря одразу вважається вільним.</summary>
    public bool TryCancel(int number, out string error)
    {
        Appointment? appointment = appointments.Find(number);
        if (appointment is null)
        {
            error = "Запису з таким номером немає.";
            return false;
        }

        if (visits.FindByAppointment(number) is not null)
        {
            error = "За цим записом візит уже зафіксовано.";
            return false;
        }

        if (!appointment.TryCancel(out error))
        {
            logger.LogWarning("Скасування запису {Number} відхилено: {Error}", number, error);
            return false;
        }

        if (!appointments.Update(appointment))
        {
            error = "Не вдалося зберегти запис.";
            return false;
        }

        logger.LogInformation("Запис {Number} скасовано", number);
        return true;
    }

    /// <summary>Пошук запису за номером.</summary>
    public Appointment? Find(int number) => appointments.Find(number);

    /// <summary>Усі записи.</summary>
    public IReadOnlyList<Appointment> GetAll() => appointments.GetAll();
}
