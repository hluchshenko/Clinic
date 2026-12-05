using System.Collections.Generic;
using ClinicBooking.Core.Models;

namespace ClinicBooking.Core.Repositories;

/// <summary>Контракт сховища пацієнтів (накопичувач D1). Сервіси знають лише цей інтерфейс.</summary>
public interface IPatientRepository
{
    /// <summary>Кількість пацієнтів.</summary>
    int Count { get; }

    /// <summary>Додає пацієнта; false, якщо пацієнт із таким кодом уже є.</summary>
    bool Add(Patient patient);

    /// <summary>Знаходить пацієнта за кодом; null, якщо немає.</summary>
    Patient? Find(int id);

    /// <summary>Усі пацієнти, впорядковані за кодом.</summary>
    IReadOnlyList<Patient> GetAll();

    /// <summary>Зберігає зміни пацієнта; false, якщо такого коду немає.</summary>
    bool Update(Patient patient);

    /// <summary>Видаляє пацієнта за кодом; false, якщо такого коду немає.</summary>
    bool Remove(int id);
}

/// <summary>Контракт сховища записів на прийом (накопичувач D3).</summary>
public interface IAppointmentRepository
{
    /// <summary>Кількість записів.</summary>
    int Count { get; }

    /// <summary>Додає запис; false, якщо номер зайнято.</summary>
    bool Add(Appointment appointment);

    /// <summary>Знаходить запис за номером; null, якщо немає.</summary>
    Appointment? Find(int number);

    /// <summary>Усі записи, впорядковані за номером.</summary>
    IReadOnlyList<Appointment> GetAll();

    /// <summary>Зберігає зміни запису; false, якщо такого номера немає.</summary>
    bool Update(Appointment appointment);
}

/// <summary>Контракт сховища візитів (накопичувач D4).</summary>
public interface IVisitRepository
{
    /// <summary>Кількість візитів.</summary>
    int Count { get; }

    /// <summary>Додає візит; false, якщо номер зайнято.</summary>
    bool Add(Visit visit);

    /// <summary>Знаходить візит за номером; null, якщо немає.</summary>
    Visit? Find(int number);

    /// <summary>Знаходить візит за номером запису; null, якщо візиту ще немає.</summary>
    Visit? FindByAppointment(int appointmentNumber);

    /// <summary>Усі візити, впорядковані за номером.</summary>
    IReadOnlyList<Visit> GetAll();

    /// <summary>Зберігає зміни візиту; false, якщо такого номера немає.</summary>
    bool Update(Visit visit);
}
