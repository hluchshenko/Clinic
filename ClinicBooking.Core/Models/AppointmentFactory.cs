using System;

namespace ClinicBooking.Core.Models;

/// <summary>Фабрика записів: вибирає клас за таблицею рішень (повторний, пільговий).</summary>
public static class AppointmentFactory
{
    /// <summary>Створює запис потрібного виду; кидає ArgumentException, якщо дані некоректні.</summary>
    public static Appointment Create(bool isRepeat, bool isPrivileged, int patientId, Specialty specialty,
        DateOnly date, TimeSlot slot) =>
        Build(isRepeat, isPrivileged, patientId, specialty, date, slot, false);

    /// <summary>Відновлює запис із файлу, зберігаючи номер і стан; минулі дати дозволено.</summary>
    internal static Appointment Restore(int number, AppointmentStatus status, bool isRepeat, bool isPrivileged,
        int patientId, Specialty specialty, DateOnly date, TimeSlot slot)
    {
        Appointment appointment = Build(isRepeat, isPrivileged, patientId, specialty, date, slot, true);
        appointment.RestoreState(number, status);
        return appointment;
    }

    private static Appointment Build(bool isRepeat, bool isPrivileged, int patientId, Specialty specialty,
        DateOnly date, TimeSlot slot, bool allowPastDate)
    {
        return (isRepeat, isPrivileged) switch
        {
            (false, false) => new PrimaryAppointment(patientId, specialty, date, slot, allowPastDate),
            (false, true) => new PreferentialAppointment(patientId, specialty, date, slot, allowPastDate),
            (true, _) => new RepeatAppointment(patientId, specialty, date, slot, isPrivileged, allowPastDate)
        };
    }

    /// <summary>Розпізнає вид запису за реальним типом (зразки типів у switch).</summary>
    public static string Describe(Appointment a) => a switch
    {
        PrimaryAppointment => "первинний, без знижки",
        RepeatAppointment { IsPrivileged: true } => "повторний пільговий, знижка 60 %",
        RepeatAppointment => "повторний, знижка 20 %",
        PreferentialAppointment => "пільговий, знижка 50 %",
        _ => "невідомий вид"
    };
}
