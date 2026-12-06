using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using ClinicBooking.Core.Models;
using ClinicBooking.Core.Repositories;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace ClinicBooking.Core.Services;

/// <summary>Процес 4 DFD «Обслужити візит пацієнта» (робота А4, IDEF3 з ПР №5).</summary>
public sealed class VisitService
{
    private readonly IAppointmentRepository appointments;
    private readonly IVisitRepository visits;
    private readonly ILogger<VisitService> logger;

    /// <summary>Сервіс отримує сховища через конструктор.</summary>
    public VisitService(IAppointmentRepository appointments, IVisitRepository visits,
        ILogger<VisitService>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(appointments);
        ArgumentNullException.ThrowIfNull(visits);
        this.appointments = appointments;
        this.visits = visits;
        this.logger = logger ?? NullLogger<VisitService>.Instance;
    }

    /// <summary>
    /// UOW 1, 2, 6, 7. Перехрестя J1 (XOR): пацієнт або прийшов, або не з'явився - третього немає.
    /// Для одного запису візит фіксується лише один раз; для скасованого запису - не фіксується.
    /// </summary>
    public bool TryRegisterAttendance(int appointmentNumber, bool arrived,
        [NotNullWhen(true)] out Visit? visit, out string error)
    {
        visit = null;
        Appointment? appointment = appointments.Find(appointmentNumber);
        if (appointment is null)
        {
            error = "Запису з таким номером немає.";
            return false;
        }

        if (!appointment.IsActive)
        {
            error = "Запис скасовано, тому візит фіксувати не можна.";
            return false;
        }

        if (visits.FindByAppointment(appointmentNumber) is not null)
        {
            error = "Для цього запису візит уже зафіксовано.";
            logger.LogWarning("Візит за записом {Number} уже зафіксовано", appointmentNumber);
            return false;
        }

        Visit created = arrived
            ? Visit.CreateArrived(appointmentNumber)
            : Visit.CreateNoShow(appointmentNumber);

        if (!visits.Add(created))
        {
            error = "Не вдалося зберегти візит.";
            return false;
        }

        visit = created;
        error = string.Empty;
        logger.LogInformation("Зафіксовано візит {VisitNumber} за записом {Number}: {Status}",
            created.Number, appointmentNumber, created.Status);
        return true;
    }

    /// <summary>
    /// UOW 3, 4, 5, 7. Паралельні гілки J2 і J3 (оплата й відмітка про проведення) виконуються в одному методі:
    /// порядок не має значення, обидва результати записуються разом. Сума береться з вартості запису.
    /// </summary>
    public bool TryCompleteVisit(int visitNumber, [NotNullWhen(true)] out Visit? visit, out string error)
    {
        visit = null;
        Visit? found = visits.Find(visitNumber);
        if (found is null)
        {
            error = "Візиту з таким номером немає.";
            return false;
        }

        Appointment? appointment = appointments.Find(found.AppointmentNumber);
        if (appointment is null)
        {
            error = "Запис для цього візиту не знайдено.";
            return false;
        }

        if (!found.TryComplete(appointment.CalculateCost(), out error))
        {
            logger.LogWarning("Проведення візиту {VisitNumber} відхилено: {Error}", visitNumber, error);
            return false;
        }

        if (!visits.Update(found))
        {
            error = "Не вдалося зберегти візит.";
            return false;
        }

        visit = found;
        logger.LogInformation("Прийом за візитом {VisitNumber} проведено, сума {Amount}", found.Number, found.Amount);
        return true;
    }

    /// <summary>Усі візити.</summary>
    public IReadOnlyList<Visit> GetAll() => visits.GetAll();
}
