using System;
using System.Collections.Generic;
using System.Linq;
using ClinicBooking.Core.Models;
using ClinicBooking.Core.Repositories;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace ClinicBooking.Core.Services;

/// <summary>Рядок звіту про завантаження одного лікаря.</summary>
public sealed record DoctorReportRow(Specialty Specialty, int Total, int Cancelled, int Completed, int NoShow,
    decimal Revenue);

/// <summary>Підсумки звіту.</summary>
public sealed record ReportTotals(int Total, int Cancelled, int Completed, int NoShow, decimal Revenue);

/// <summary>Процес 5 DFD «Сформувати звіт про завантаження лікарів» (робота А5).</summary>
public sealed class ReportService
{
    private readonly IAppointmentRepository appointments;
    private readonly IVisitRepository visits;
    private readonly ILogger<ReportService> logger;

    /// <summary>Сервіс отримує сховища через конструктор.</summary>
    public ReportService(IAppointmentRepository appointments, IVisitRepository visits,
        ILogger<ReportService>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(appointments);
        ArgumentNullException.ThrowIfNull(visits);
        this.appointments = appointments;
        this.visits = visits;
        this.logger = logger ?? NullLogger<ReportService>.Instance;
    }

    /// <summary>
    /// Мініспецифікація: для кожного лікаря за період порахувати записи, скасування, проведені прийоми, неявки й дохід.
    /// Фільтри: лише одна спеціальність; лише лікарі з неявками.
    /// </summary>
    public IReadOnlyList<DoctorReportRow> GetDoctorReport(DateOnly periodStart, DateOnly periodEnd,
        Specialty? onlySpecialty = null, bool onlyWithNoShows = false)
    {
        Dictionary<int, Visit> visitByAppointment = visits.GetAll()
            .GroupBy(v => v.AppointmentNumber)
            .ToDictionary(g => g.Key, g => g.First());

        List<DoctorReportRow> rows = new();
        foreach (Specialty specialty in Enum.GetValues<Specialty>())
        {
            if (onlySpecialty is not null && onlySpecialty != specialty)
                continue;

            List<Appointment> list = appointments.GetAll()
                .Where(a => a.Specialty == specialty && a.Date >= periodStart && a.Date <= periodEnd)
                .ToList();

            int cancelled = list.Count(a => !a.IsActive);
            int completed = 0;
            int noShow = 0;
            decimal revenue = 0m;

            foreach (Appointment a in list)
            {
                if (!visitByAppointment.TryGetValue(a.Number, out Visit? visit))
                    continue;

                if (visit.Status == VisitStatus.Completed)
                {
                    completed++;
                    revenue += visit.Amount ?? 0m;
                }
                else if (visit.Status == VisitStatus.NoShow)
                {
                    noShow++;
                }
            }

            if (onlyWithNoShows && noShow == 0)
                continue;

            rows.Add(new DoctorReportRow(specialty, list.Count, cancelled, completed, noShow, revenue));
        }

        logger.LogInformation("Сформовано звіт за {Start} - {End}: рядків {Rows}", periodStart, periodEnd, rows.Count);
        return rows;
    }

    /// <summary>Підсумковий рядок за рядками звіту.</summary>
    public ReportTotals GetTotals(IReadOnlyList<DoctorReportRow> rows) =>
        new(rows.Sum(r => r.Total), rows.Sum(r => r.Cancelled), rows.Sum(r => r.Completed),
            rows.Sum(r => r.NoShow), rows.Sum(r => r.Revenue));

    /// <summary>Кількість нескасованих записів по днях місяця (масив довжиною в кількість днів місяця).</summary>
    public int[] GetVisitsPerDay(int year, int month)
    {
        int[] counts = new int[DateTime.DaysInMonth(year, month)];
        foreach (Appointment a in appointments.GetAll())
            if (a.IsActive && a.Date.Year == year && a.Date.Month == month)
                counts[a.Date.Day - 1]++;
        return counts;
    }
}
