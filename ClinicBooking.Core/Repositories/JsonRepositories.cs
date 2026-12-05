using System;
using System.Collections.Generic;
using System.Linq;
using ClinicBooking.Core.Models;

namespace ClinicBooking.Core.Repositories;

/// <summary>Запис пацієнта у файлі JSON.</summary>
public sealed record PatientRecord(int Id, string FullName, string Phone, DateOnly BirthDate, string? PaperCardNumber);

/// <summary>Запис «запису на прийом» у файлі JSON.</summary>
public sealed record AppointmentRecord(int Number, int PatientId, Specialty Specialty, DateOnly Date,
    TimeSpan Start, TimeSpan End, bool IsRepeat, bool IsPrivileged, AppointmentStatus Status);

/// <summary>Запис візиту у файлі JSON.</summary>
public sealed record VisitRecord(int Number, int AppointmentNumber, VisitStatus Status, decimal? Amount,
    string? ReceiptNumber);

/// <summary>Сховище пацієнтів у файлі JSON (D1).</summary>
public sealed class JsonPatientRepository : JsonRepositoryBase<Patient, PatientRecord>, IPatientRepository
{
    /// <summary>Відкриває сховище й завантажує файл, якщо він є.</summary>
    public JsonPatientRepository(string path) : base(path)
    {
        Load();
    }

    /// <inheritdoc />
    public bool Add(Patient patient) => AddCore(patient);

    /// <inheritdoc />
    public Patient? Find(int id) => FindCore(id);

    /// <inheritdoc />
    public IReadOnlyList<Patient> GetAll() => GetAllCore();

    /// <inheritdoc />
    public bool Update(Patient patient) => UpdateCore(patient);

    /// <inheritdoc />
    public bool Remove(int id) => RemoveCore(id);

    /// <inheritdoc />
    protected override int KeyOf(Patient item) => item.Id;

    /// <inheritdoc />
    protected override PatientRecord ToRecord(Patient item) =>
        new(item.Id, item.FullName, item.Phone, item.BirthDate, item.PaperCardNumber);

    /// <inheritdoc />
    protected override Patient FromRecord(PatientRecord record) =>
        new(record.Id, record.FullName, record.Phone, record.BirthDate, record.PaperCardNumber);
}

/// <summary>Сховище записів на прийом у файлі JSON (D3).</summary>
public sealed class JsonAppointmentRepository : JsonRepositoryBase<Appointment, AppointmentRecord>, IAppointmentRepository
{
    /// <summary>Відкриває сховище й завантажує файл, якщо він є.</summary>
    public JsonAppointmentRepository(string path) : base(path)
    {
        Load();
    }

    /// <inheritdoc />
    public bool Add(Appointment appointment) => AddCore(appointment);

    /// <inheritdoc />
    public Appointment? Find(int number) => FindCore(number);

    /// <inheritdoc />
    public IReadOnlyList<Appointment> GetAll() => GetAllCore();

    /// <inheritdoc />
    public bool Update(Appointment appointment) => UpdateCore(appointment);

    /// <inheritdoc />
    protected override int KeyOf(Appointment item) => item.Number;

    /// <inheritdoc />
    protected override AppointmentRecord ToRecord(Appointment item)
    {
        bool isPrivileged = item switch
        {
            RepeatAppointment repeat => repeat.IsPrivileged,
            PreferentialAppointment => true,
            _ => false
        };

        return new AppointmentRecord(item.Number, item.PatientId, item.Specialty, item.Date,
            item.Slot.Start, item.Slot.End, item is RepeatAppointment, isPrivileged, item.Status);
    }

    /// <inheritdoc />
    protected override Appointment FromRecord(AppointmentRecord record) =>
        AppointmentFactory.Restore(record.Number, record.Status, record.IsRepeat, record.IsPrivileged,
            record.PatientId, record.Specialty, record.Date, new TimeSlot(record.Start, record.End));
}

/// <summary>Сховище візитів у файлі JSON (D4).</summary>
public sealed class JsonVisitRepository : JsonRepositoryBase<Visit, VisitRecord>, IVisitRepository
{
    /// <summary>Відкриває сховище й завантажує файл, якщо він є.</summary>
    public JsonVisitRepository(string path) : base(path)
    {
        Load();
    }

    /// <inheritdoc />
    public bool Add(Visit visit) => AddCore(visit);

    /// <inheritdoc />
    public Visit? Find(int number) => FindCore(number);

    /// <inheritdoc />
    public Visit? FindByAppointment(int appointmentNumber) =>
        GetAllCore().FirstOrDefault(v => v.AppointmentNumber == appointmentNumber);

    /// <inheritdoc />
    public IReadOnlyList<Visit> GetAll() => GetAllCore();

    /// <inheritdoc />
    public bool Update(Visit visit) => UpdateCore(visit);

    /// <inheritdoc />
    protected override int KeyOf(Visit item) => item.Number;

    /// <inheritdoc />
    protected override VisitRecord ToRecord(Visit item) =>
        new(item.Number, item.AppointmentNumber, item.Status, item.Amount, item.ReceiptNumber);

    /// <inheritdoc />
    protected override Visit FromRecord(VisitRecord record) =>
        Visit.Restore(record.Number, record.AppointmentNumber, record.Status, record.Amount, record.ReceiptNumber);
}
