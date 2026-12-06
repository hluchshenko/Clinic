using System;
using System.Collections.Generic;
using System.Linq;
using ClinicBooking.Core.Models;
using ClinicBooking.Core.Repositories;
using ClinicBooking.Core.Services;
using Microsoft.Extensions.Logging;

namespace ClinicBooking.ConsoleUI;

/// <summary>Інтерфейс користувача: меню відповідають процесам DFD першого рівня (ПР №6).</summary>
public sealed class ClinicApp
{
    private static readonly string[] MainItems =
    {
        "Зареєструвати пацієнта (картотека)", "Записати пацієнта на прийом", "Нагадати про візит",
        "Обслужити візит пацієнта", "Сформувати звіт про завантаження лікарів",
        "Ієрархія робіт моделі (рекурсія)", "Самоперевірка (тести)", "Класи та поліморфізм (ПР №9)"
    };

    private static readonly string[] PatientItems =
    {
        "Зареєструвати нового пацієнта", "Знайти за кодом", "Пошук за ПІБ або телефоном",
        "Список пацієнтів", "Редагувати пацієнта", "Видалити пацієнта"
    };

    private static readonly string[] BookingItems =
    {
        "Записати на прийом", "Перенести запис", "Скасувати запис", "Список записів"
    };

    private static readonly string[] VisitItems =
    {
        "Відмітити явку (прийшов / не з'явився)", "Провести прийом і оплату", "Список візитів",
        "Довідка про тарифи", "Таблиця вартості для всіх тривалостей"
    };

    private static readonly string[] ReportItems =
    {
        "Звіт по лікарях за період", "Звіт з фільтром", "Прийоми по днях місяця"
    };

    private static readonly string[] ClassItems =
    {
        "Поліморфізм: демо-список із 6 записів", "Експеримент: override і new"
    };

    private readonly RegistrationService registration;
    private readonly BookingService booking;
    private readonly ReminderService reminders;
    private readonly VisitService visitService;
    private readonly ReportService reports;
    private readonly string dataDirectory;

    /// <summary>Створює застосунок; сервіси будуються зі сховищ.</summary>
    public ClinicApp(IPatientRepository patients, IAppointmentRepository appointments, IVisitRepository visits,
        string dataDirectory, ILoggerFactory loggerFactory)
    {
        registration = new RegistrationService(patients, appointments, loggerFactory.CreateLogger<RegistrationService>());
        booking = new BookingService(patients, appointments, visits, loggerFactory.CreateLogger<BookingService>());
        reminders = new ReminderService(patients, appointments, loggerFactory.CreateLogger<ReminderService>());
        visitService = new VisitService(appointments, visits, loggerFactory.CreateLogger<VisitService>());
        reports = new ReportService(appointments, visits, loggerFactory.CreateLogger<ReportService>());
        this.dataDirectory = dataDirectory;
    }

    /// <summary>Запускає головне меню.</summary>
    public void Run()
    {
        Console.WriteLine($"Файли даних: {dataDirectory}\n");
        ConsoleMenu.Run("\tСИСТЕМА ЗАПИСУ ПАЦІЄНТІВ ДО ПРИВАТНОЇ КЛІНІКИ", MainItems, "Вихід", HandleMain);
    }

    private MenuResult HandleMain(int choice)
    {
        switch (choice)
        {
            case 1:
                Console.Clear();
                ConsoleMenu.Run("\tКАРТОТЕКА ПАЦІЄНТІВ (процес 1)", PatientItems, "Назад до головного меню", HandlePatients);
                return MenuResult.Nested;
            case 2:
                Console.Clear();
                ConsoleMenu.Run("\tЗАПИС НА ПРИЙОМ (процес 2)", BookingItems, "Назад до головного меню", HandleBooking);
                return MenuResult.Nested;
            case 3:
                ShowReminders();
                return MenuResult.Done;
            case 4:
                Console.Clear();
                ConsoleMenu.Run("\tОБСЛУГОВУВАННЯ ВІЗИТУ (процес 4)", VisitItems, "Назад до головного меню", HandleVisits);
                return MenuResult.Nested;
            case 5:
                Console.Clear();
                ConsoleMenu.Run("\tЗВІТ ПРО ЗАВАНТАЖЕННЯ ЛІКАРІВ (процес 5)", ReportItems, "Назад до головного меню", HandleReports);
                return MenuResult.Nested;
            case 6:
                Console.Clear();
                ModelTree.Show();
                return MenuResult.Done;
            case 7:
                Console.Clear();
                SelfTests.Run();
                return MenuResult.Done;
            case 8:
                Console.Clear();
                ConsoleMenu.Run("\tКЛАСИ ТА ПОЛІМОРФІЗМ (ПР №9)", ClassItems, "Назад до головного меню", HandleClasses);
                return MenuResult.Nested;
            default:
                return MenuResult.Unknown;
        }
    }

    // ------------------------------------------------------------ процес 1
    private MenuResult HandlePatients(int choice)
    {
        switch (choice)
        {
            case 1:
                RegisterPatient();
                return MenuResult.Done;
            case 2:
                FindPatient();
                return MenuResult.Done;
            case 3:
                SearchPatients();
                return MenuResult.Done;
            case 4:
                ShowPatients();
                return MenuResult.Done;
            case 5:
                EditPatient();
                return MenuResult.Done;
            case 6:
                DeletePatient();
                return MenuResult.Done;
            default:
                return MenuResult.Unknown;
        }
    }

    private void RegisterPatient()
    {
        string fullName = ConsoleInput.ReadText("ПІБ: ");
        string phone = ConsoleInput.ReadText("Телефон (+380XXXXXXXXX): ");
        DateOnly birth = ConsoleInput.ReadDate("Дата народження (дд.мм.рррр): ");
        string card = ConsoleInput.ReadText("Номер паперової картки (Enter, якщо немає): ");

        if (registration.TryRegister(fullName, phone, birth, card, out Patient? patient, out string error))
            Console.WriteLine("Зареєстровано: " + patient);
        else
            ConsoleMenu.ShowError("Не вдалося зареєструвати: " + error);
    }

    private void FindPatient()
    {
        int id = ConsoleInput.ReadInt("Код пацієнта: ", 1, int.MaxValue);
        Patient? patient = registration.Find(id);
        Console.WriteLine(patient is null ? "Пацієнта не знайдено." : "Знайдено: " + patient);
    }

    private void SearchPatients()
    {
        string query = ConsoleInput.ReadText("Частина ПІБ або телефон: ");
        IReadOnlyList<Patient> found = registration.Search(query);
        if (found.Count == 0)
        {
            Console.WriteLine("Пацієнта не знайдено.");
            return;
        }

        foreach (Patient p in found)
            Console.WriteLine(p);
    }

    private void ShowPatients()
    {
        IReadOnlyList<Patient> all = registration.GetAll();
        if (all.Count == 0)
        {
            Console.WriteLine("Пацієнтів ще немає. Додайте їх пунктом 1.");
            return;
        }

        foreach (Patient p in all)
            Console.WriteLine(p);
        Console.WriteLine($"\nРазом пацієнтів: {all.Count}");
    }

    private void EditPatient()
    {
        int id = ConsoleInput.ReadInt("Код пацієнта: ", 1, int.MaxValue);
        Patient? patient = registration.Find(id);
        if (patient is null)
        {
            Console.WriteLine("Пацієнта не знайдено.");
            return;
        }

        Console.WriteLine("Поточні дані: " + patient);
        Console.WriteLine("Enter - залишити без змін.");
        string name = ConsoleInput.ReadText("Новий ПІБ: ");
        string phone = ConsoleInput.ReadText("Новий телефон: ");
        string card = ConsoleInput.ReadText("Нова картка ('-' прибрати картку): ");

        string newName = name.Length == 0 ? patient.FullName : name;
        string newPhone = phone.Length == 0 ? patient.Phone : phone;
        string? newCard = card.Length == 0 ? patient.PaperCardNumber : (card == "-" ? null : card);

        if (registration.TryUpdate(id, newName, newPhone, newCard, out string error))
            Console.WriteLine("Збережено: " + registration.Find(id));
        else
            ConsoleMenu.ShowError("Не вдалося зберегти: " + error);
    }

    private void DeletePatient()
    {
        int id = ConsoleInput.ReadInt("Код пацієнта: ", 1, int.MaxValue);
        Patient? patient = registration.Find(id);
        if (patient is null)
        {
            Console.WriteLine("Пацієнта не знайдено.");
            return;
        }

        if (!ConsoleInput.ReadYesNo($"Видалити {patient.FullName}? (т/н): "))
        {
            Console.WriteLine("Видалення скасовано.");
            return;
        }

        if (registration.TryRemove(id, out string error))
            Console.WriteLine("Пацієнта видалено.");
        else
            ConsoleMenu.ShowError("Не вдалося видалити: " + error);
    }

    // ------------------------------------------------------------ процес 2
    private MenuResult HandleBooking(int choice)
    {
        switch (choice)
        {
            case 1:
                BookAppointment();
                return MenuResult.Done;
            case 2:
                RescheduleAppointment();
                return MenuResult.Done;
            case 3:
                CancelAppointment();
                return MenuResult.Done;
            case 4:
                ShowAppointments();
                return MenuResult.Done;
            default:
                return MenuResult.Unknown;
        }
    }

    private void BookAppointment()
    {
        int patientId = ConsoleInput.ReadInt("Код пацієнта: ", 1, int.MaxValue);
        Patient? patient = registration.Find(patientId);
        if (patient is null)
        {
            Console.WriteLine("Пацієнта з таким кодом немає. Спочатку зареєструйте його (пункт 1 головного меню).");
            return;
        }

        Console.WriteLine("Пацієнт: " + patient.FullName);
        Specialty specialty = ConsoleInput.ReadSpecialty();
        int minutes = ConsoleInput.ReadMinutes();
        DateOnly date = ConsoleInput.ReadDate("Дата прийому (дд.мм.рррр): ");
        TimeSlot slot = ConsoleInput.ReadSlot(minutes);
        bool repeat = ConsoleInput.ReadYesNo("Повторний візит? (т/н): ");
        bool privileged = ConsoleInput.ReadYesNo("Пільговик? (т/н): ");

        if (booking.TryBook(repeat, privileged, patient.Id, specialty, date, slot,
                out Appointment? appointment, out string error))
            Console.WriteLine("Записано: " + appointment);
        else
            ConsoleMenu.ShowError("Запис не створено: " + error);
    }

    private void RescheduleAppointment()
    {
        int number = ConsoleInput.ReadInt("Номер запису: ", 1, int.MaxValue);
        Appointment? appointment = booking.Find(number);
        if (appointment is null)
        {
            Console.WriteLine("Запису з таким номером немає.");
            return;
        }

        Console.WriteLine("Поточний запис: " + appointment);
        DateOnly date = ConsoleInput.ReadDate("Нова дата (дд.мм.рррр): ");
        TimeSlot slot = ConsoleInput.ReadSlot(appointment.Minutes);

        if (booking.TryReschedule(number, date, slot, out string error))
            Console.WriteLine("Перенесено: " + booking.Find(number));
        else
            ConsoleMenu.ShowError("Не вдалося перенести: " + error);
    }

    private void CancelAppointment()
    {
        int number = ConsoleInput.ReadInt("Номер запису: ", 1, int.MaxValue);
        if (booking.Find(number) is null)
        {
            Console.WriteLine("Запису з таким номером немає.");
            return;
        }

        if (!ConsoleInput.ReadYesNo("Скасувати запис? (т/н): "))
        {
            Console.WriteLine("Скасування відмінено.");
            return;
        }

        if (booking.TryCancel(number, out string error))
            Console.WriteLine("Запис скасовано, час лікаря вільний.");
        else
            ConsoleMenu.ShowError("Не вдалося скасувати: " + error);
    }

    private void ShowAppointments()
    {
        IReadOnlyList<Appointment> all = booking.GetAll();
        if (all.Count == 0)
        {
            Console.WriteLine("Записів ще немає. Додайте їх пунктом 1.");
            return;
        }

        foreach (Appointment a in all)
        {
            string name = registration.Find(a.PatientId)?.FullName ?? "—";
            Console.WriteLine($"{a}  | {name}");
        }

        decimal sum = all.Where(a => a.IsActive).Sum(a => a.CalculateCost());
        Console.WriteLine($"\nРазом: {all.Count} записів, вартість нескасованих: {sum:F2} грн");
    }

    // ------------------------------------------------------------ процес 3
    private void ShowReminders()
    {
        IReadOnlyList<Reminder> list = reminders.GetReminders(DateOnly.FromDateTime(DateTime.Today));
        if (list.Count == 0)
        {
            Console.WriteLine("На завтра нескасованих записів немає.");
            return;
        }

        foreach (Reminder r in list)
            Console.WriteLine($"[SMS -> {r.Phone}] {r.Text}");
        Console.WriteLine($"\nСформовано нагадувань: {list.Count}. Відправку SMS у прототипі імітовано виведенням на екран.");
    }

    // ------------------------------------------------------------ процес 4
    private MenuResult HandleVisits(int choice)
    {
        switch (choice)
        {
            case 1:
                RegisterAttendance();
                return MenuResult.Done;
            case 2:
                CompleteVisit();
                return MenuResult.Done;
            case 3:
                ShowVisits();
                return MenuResult.Done;
            case 4:
                PrintTariffInfo();
                return MenuResult.Done;
            case 5:
                ShowTariffTable();
                return MenuResult.Done;
            default:
                return MenuResult.Unknown;
        }
    }

    private void RegisterAttendance()
    {
        int number = ConsoleInput.ReadInt("Номер запису: ", 1, int.MaxValue);
        bool arrived = ConsoleInput.ReadYesNo("Пацієнт прийшов? (т - прийшов, н - не з'явився): ");

        if (visitService.TryRegisterAttendance(number, arrived, out Visit? visit, out string error))
            Console.WriteLine("Зафіксовано: " + visit);
        else
            ConsoleMenu.ShowError("Не вдалося зафіксувати: " + error);
    }

    private void CompleteVisit()
    {
        int number = ConsoleInput.ReadInt("Номер візиту: ", 1, int.MaxValue);

        if (visitService.TryCompleteVisit(number, out Visit? visit, out string error))
        {
            decimal amount = visit.Amount ?? 0m;
            Console.WriteLine("Прийом проведено, оплату прийнято.");
            Console.WriteLine($"Квитанція {visit.ReceiptNumber}: {amount:F2} грн, категорія: " +
                              DisplayNames.CategoryName(Pricing.GetCategory(amount)));
        }
        else
        {
            ConsoleMenu.ShowError("Не вдалося провести прийом: " + error);
        }
    }

    private void ShowVisits()
    {
        IReadOnlyList<Visit> all = visitService.GetAll();
        if (all.Count == 0)
        {
            Console.WriteLine("Візитів ще немає.");
            return;
        }

        foreach (Visit v in all)
            Console.WriteLine(v);
    }

    private static void PrintTariffInfo()
    {
        Console.WriteLine($"Вартість = ({Pricing.BaseFee} + {Pricing.PricePerMinute} * хвилини) * коефіцієнт лікаря; " +
                          $"тривалість {Pricing.MinMinutes}-{Pricing.MaxMinutes} хв, крок {Pricing.MinuteStep}.");
        Console.WriteLine("Коефіцієнти: " + string.Join("; ", Enum.GetValues<Specialty>()
            .Select(s => $"{DisplayNames.SpecialtyName(s).ToLower()} {Pricing.SpecialtyCoefficient(s):0.00}")) + ".");
        Console.WriteLine("Тарифи задаються у файлі appsettings.json (розділ Tariffs).");
        Console.WriteLine("Знижки: повторний+пільговик 60%, повторний 20%, пільговик 50%.");
        Console.WriteLine($"Категорії: Економ < {Pricing.EconomyLimit}, Стандарт < {Pricing.StandardLimit}, інакше Преміум.");
    }

    private static void ShowTariffTable()
    {
        Specialty specialty = ConsoleInput.ReadSpecialty();
        bool repeat = ConsoleInput.ReadYesNo("Повторний візит? (т/н): ");
        bool privileged = ConsoleInput.ReadYesNo("Пільговик? (т/н): ");
        decimal discount = Pricing.GetDiscount(repeat, privileged);

        decimal sum = 0m;
        int premium = 0;
        Console.WriteLine($"ТАБЛИЦЯ ВАРТОСТІ ({DisplayNames.SpecialtyName(specialty)}, знижка: {discount:P0})");
        Console.WriteLine(new string('-', 45));
        Console.WriteLine($"{"Тривалість",12} | {"Вартість",12} | Категорія");
        Console.WriteLine(new string('-', 45));
        for (int m = Pricing.MinMinutes; m <= Pricing.MaxMinutes; m += Pricing.MinuteStep)
        {
            decimal total = Pricing.CalcTotal(m, specialty, discount);
            PriceCategory category = Pricing.GetCategory(total);
            sum += total;
            if (category == PriceCategory.Premium)
                premium++;
            Console.WriteLine($"{m,9} хв | {total,9:F2} грн | {DisplayNames.CategoryName(category)}");
        }

        Console.WriteLine(new string('-', 45));
        Console.WriteLine($"Загальна сума: {sum:F2} грн");
        Console.WriteLine($"Кількість візитів категорії 'Преміум': {premium}");
    }

    // ------------------------------------------------------------ процес 5
    private MenuResult HandleReports(int choice)
    {
        switch (choice)
        {
            case 1:
                ShowDoctorReport(null, false);
                return MenuResult.Done;
            case 2:
                ShowFilteredReport();
                return MenuResult.Done;
            case 3:
                ShowMonthStats();
                return MenuResult.Done;
            default:
                return MenuResult.Unknown;
        }
    }

    private static (DateOnly Start, DateOnly End) ReadPeriod()
    {
        while (true)
        {
            DateOnly start = ConsoleInput.ReadDate("Початок періоду (дд.мм.рррр): ");
            DateOnly end = ConsoleInput.ReadDate("Кінець періоду (дд.мм.рррр): ");
            if (start <= end)
                return (start, end);
            ConsoleMenu.ShowError("Кінець періоду не може бути раніше початку.");
        }
    }

    private void ShowFilteredReport()
    {
        Specialty? only = null;
        if (ConsoleInput.ReadYesNo("Лише одна спеціальність? (т/н): "))
            only = ConsoleInput.ReadSpecialty();
        bool onlyNoShows = ConsoleInput.ReadYesNo("Лише лікарі з неявками? (т/н): ");
        ShowDoctorReport(only, onlyNoShows);
    }

    private void ShowDoctorReport(Specialty? only, bool onlyNoShows)
    {
        (DateOnly start, DateOnly end) = ReadPeriod();
        IReadOnlyList<DoctorReportRow> rows = reports.GetDoctorReport(start, end, only, onlyNoShows);
        if (rows.Count == 0)
        {
            Console.WriteLine("За вибраними умовами даних немає.");
            return;
        }

        Console.WriteLine($"\nЗвіт за період {start:dd.MM.yyyy} - {end:dd.MM.yyyy}");
        Console.WriteLine($"{"Лікар",-14}{"Записів",9}{"Скасовано",11}{"Проведено",11}{"Неявок",8}{"Дохід, грн",14}");
        foreach (DoctorReportRow r in rows)
        {
            Console.WriteLine($"{DisplayNames.SpecialtyName(r.Specialty),-14}{r.Total,9}{r.Cancelled,11}" +
                              $"{r.Completed,11}{r.NoShow,8}{r.Revenue,14:F2}");
        }

        ReportTotals t = reports.GetTotals(rows);
        Console.WriteLine($"{"Разом",-14}{t.Total,9}{t.Cancelled,11}{t.Completed,11}{t.NoShow,8}{t.Revenue,14:F2}");
    }

    private void ShowMonthStats()
    {
        int year = ConsoleInput.ReadInt("Рік (2000-2100): ", 2000, 2100);
        int month = ConsoleInput.ReadInt("Місяць (1-12): ", 1, 12);
        int[] counts = reports.GetVisitsPerDay(year, month);

        Console.WriteLine($"Усього записів за {counts.Length} днів: {Statistics.Sum(counts)}");
        Console.WriteLine($"Середнє за день: {Statistics.Average(counts):F2}");
        int max = Statistics.FindMax(counts, out int maxIndex);
        Console.WriteLine(max == 0 ? "Записів у цьому місяці немає." : $"Максимум: {max} записів, день {maxIndex + 1}");
    }

    // ------------------------------------------------------------ ПР №9
    private MenuResult HandleClasses(int choice)
    {
        switch (choice)
        {
            case 1:
                ShowPolymorphism();
                return MenuResult.Done;
            case 2:
                foreach (string line in Experiment.Run(WorkCalendar.NextWorkday(DateOnly.FromDateTime(DateTime.Today))))
                    Console.WriteLine(line);
                return MenuResult.Done;
            default:
                return MenuResult.Unknown;
        }
    }

    private static void ShowPolymorphism()
    {
        DateOnly day = WorkCalendar.NextWorkday(DateOnly.FromDateTime(DateTime.Today));
        List<Appointment> list = new()
        {
            new PrimaryAppointment(1, Specialty.Therapist, day, TimeSlot.At(9, 0, 30)),
            new PrimaryAppointment(2, Specialty.Cardiologist, day, TimeSlot.At(10, 0, 45)),
            new RepeatAppointment(1, Specialty.Therapist, day, TimeSlot.At(11, 0, 30)),
            new RepeatAppointment(3, Specialty.Neurologist, day, TimeSlot.At(12, 0, 60), true),
            new PreferentialAppointment(4, Specialty.Pediatrician, day, TimeSlot.At(14, 0, 20)),
            new PreferentialAppointment(2, Specialty.Dermatologist, day, TimeSlot.At(15, 0, 15))
        };

        decimal sum = 0;
        foreach (Appointment a in list)
        {
            Console.WriteLine($"{a}  <- {AppointmentFactory.Describe(a)}");
            Console.WriteLine("     " + a.GetDescription());
            sum += a.CalculateCost();
        }

        Console.WriteLine($"\nСума вартостей: {sum:F2} грн");
    }
}
