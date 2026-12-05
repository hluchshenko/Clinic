using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using ClinicBooking.Core.Models;
using ClinicBooking.Core.Repositories;

namespace ClinicBooking.Core.Services;

/// <summary>Процес 1 DFD «Зареєструвати пацієнта» (робота А1): реєстрація, пошук, редагування, видалення.</summary>
public sealed class RegistrationService
{
    private readonly IPatientRepository patients;
    private readonly IAppointmentRepository appointments;

    /// <summary>Сервіс отримує сховища через конструктор.</summary>
    public RegistrationService(IPatientRepository patients, IAppointmentRepository appointments)
    {
        ArgumentNullException.ThrowIfNull(patients);
        ArgumentNullException.ThrowIfNull(appointments);
        this.patients = patients;
        this.appointments = appointments;
    }

    /// <summary>
    /// Реєструє пацієнта. Мініспецифікація: перевірити дані; відхилити дубль за телефоном і датою народження;
    /// записати картку пацієнта у D1.
    /// </summary>
    public bool TryRegister(string? fullName, string? phone, DateOnly birthDate, string? paperCardNumber,
        [NotNullWhen(true)] out Patient? patient, out string error)
    {
        patient = null;
        if (!Patient.TryCreate(fullName, phone, birthDate, paperCardNumber, out Patient? created, out error))
            return false;

        Patient valid = created;
        if (patients.GetAll().Any(p => p.Phone == valid.Phone && p.BirthDate == valid.BirthDate))
        {
            error = "Пацієнт із таким телефоном і датою народження вже зареєстрований.";
            return false;
        }

        if (!patients.Add(valid))
        {
            error = "Пацієнт із таким кодом уже є.";
            return false;
        }

        patient = valid;
        return true;
    }

    /// <summary>Пошук за кодом.</summary>
    public Patient? Find(int id) => patients.Find(id);

    /// <summary>Усі пацієнти.</summary>
    public IReadOnlyList<Patient> GetAll() => patients.GetAll();

    /// <summary>Пошук за частиною ПІБ (без урахування регістру) або за цифрами телефону.</summary>
    public IReadOnlyList<Patient> Search(string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return new List<Patient>();

        string text = query.Trim();
        string digits = new string(text.Where(char.IsDigit).ToArray());
        return patients.GetAll()
            .Where(p => p.FullName.Contains(text, StringComparison.InvariantCultureIgnoreCase)
                        || (digits.Length >= 3 && p.Phone.Contains(digits)))
            .ToList();
    }

    /// <summary>Редагує ПІБ, телефон і номер картки пацієнта.</summary>
    public bool TryUpdate(int id, string? fullName, string? phone, string? paperCardNumber, out string error)
    {
        Patient? patient = patients.Find(id);
        if (patient is null)
        {
            error = "Пацієнта з таким кодом немає.";
            return false;
        }

        if (!patient.TryUpdate(fullName, phone, paperCardNumber, out error))
            return false;

        if (!patients.Update(patient))
        {
            error = "Не вдалося зберегти зміни.";
            return false;
        }

        return true;
    }

    /// <summary>Видаляє пацієнта. Правило: пацієнта, який має записи на прийом, видаляти не можна (історія).</summary>
    public bool TryRemove(int id, out string error)
    {
        if (patients.Find(id) is null)
        {
            error = "Пацієнта з таким кодом немає.";
            return false;
        }

        if (appointments.GetAll().Any(a => a.PatientId == id))
        {
            error = "Пацієнт має записи на прийом, тому його не можна видалити.";
            return false;
        }

        if (!patients.Remove(id))
        {
            error = "Не вдалося видалити пацієнта.";
            return false;
        }

        error = string.Empty;
        return true;
    }
}
