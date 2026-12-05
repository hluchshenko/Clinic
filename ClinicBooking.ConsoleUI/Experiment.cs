using System;
using ClinicBooking.Core.Models;

namespace ClinicBooking.ConsoleUI;

// Експеримент override і new на ієрархії Appointment: два нащадки базового класу з методом GetDescription.

/// <summary>Нащадок, що перевизначає віртуальний метод (override).</summary>
internal sealed class OverrideDemoAppointment : Appointment
{
    public OverrideDemoAppointment(int patientId, Specialty specialty, DateOnly date, TimeSlot slot)
        : base(patientId, specialty, date, slot)
    {
    }

    public override string Kind => "Demo-override";

    public override decimal Discount => 0m;

    public override decimal CalculateCost() => CostWith(Discount);

    public override string GetDescription() => "[override] " + base.GetDescription();
}

/// <summary>Нащадок, що ховає метод базового класу (new).</summary>
internal sealed class NewDemoAppointment : Appointment
{
    public NewDemoAppointment(int patientId, Specialty specialty, DateOnly date, TimeSlot slot)
        : base(patientId, specialty, date, slot)
    {
    }

    public override string Kind => "Demo-new";

    public override decimal Discount => 0m;

    public override decimal CalculateCost() => CostWith(Discount);

    public new string GetDescription() => "[new] " + base.GetDescription();
}

internal static class Experiment
{
    /// <summary>Повертає три рядки: override через посилання базового типу, new через базовий тип і new через власний тип.</summary>
    public static string[] Run(DateOnly day)
    {
        Appointment a = new OverrideDemoAppointment(1, Specialty.Therapist, day, TimeSlot.At(9, 0, 30));
        Appointment b = new NewDemoAppointment(1, Specialty.Therapist, day, TimeSlot.At(10, 0, 30));
        NewDemoAppointment c = new NewDemoAppointment(1, Specialty.Therapist, day, TimeSlot.At(11, 0, 30));

        return new[]
        {
            $"override, посилання типу Appointment:       {a.GetDescription()}",
            $"new, посилання типу Appointment:            {b.GetDescription()}",
            $"new, посилання типу NewDemoAppointment:     {c.GetDescription()}"
        };
    }
}
