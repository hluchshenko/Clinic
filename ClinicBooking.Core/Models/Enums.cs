namespace ClinicBooking.Core.Models;

/// <summary>Спеціальність лікаря (у прототипі один лікар на спеціальність).</summary>
public enum Specialty { Therapist = 1, Cardiologist, Neurologist, Pediatrician, Dermatologist }

/// <summary>Цінова категорія візиту за підсумковою вартістю.</summary>
public enum PriceCategory { Economy, Standard, Premium }

/// <summary>Статус запису на прийом (накопичувач D3, ПР №6).</summary>
public enum AppointmentStatus { Confirmed, Rescheduled, Cancelled }

/// <summary>Статус візиту (накопичувач D4, ПР №6).</summary>
public enum VisitStatus { Arrived, Completed, NoShow }
