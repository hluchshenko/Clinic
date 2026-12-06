using System;
using System.Globalization;
using System.IO;
using System.Linq;
using ClinicBooking.Core.Models;
using ClinicBooking.Core.Repositories;
using ClinicBooking.Core.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ClinicBooking.ConsoleUI;

/// <summary>Самоперевірка: тести ПР №7-№10, що запускаються пунктом 7 головного меню.</summary>
internal static class SelfTests
{
    private const string PhoneA = "+380501234567";
    private const string PhoneA2 = "+380671112233";
    private const string PhoneB = "+380509998877";
    private const string PhoneD = "+380931112233";

    private static int number;
    private static int passed;

    /// <summary>Тестове середовище: окрема тимчасова папка з файлами JSON, що видаляється після тестів.</summary>
    private sealed class TestEnv : IDisposable
    {
        public string Dir { get; }
        public JsonPatientRepository Patients { get; }
        public JsonAppointmentRepository Appointments { get; }
        public JsonVisitRepository Visits { get; }
        public RegistrationService Registration { get; }
        public BookingService Booking { get; }
        public ReminderService Reminders { get; }
        public VisitService VisitService { get; }
        public ReportService Reports { get; }

        public TestEnv()
        {
            Dir = Path.Combine(Path.GetTempPath(), "clinic_selftest_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Dir);
            Patients = new JsonPatientRepository(FilePath("patients.json"));
            Appointments = new JsonAppointmentRepository(FilePath("appointments.json"));
            Visits = new JsonVisitRepository(FilePath("visits.json"));
            Registration = new RegistrationService(Patients, Appointments);
            Booking = new BookingService(Patients, Appointments, Visits);
            Reminders = new ReminderService(Patients, Appointments);
            VisitService = new VisitService(Appointments, Visits);
            Reports = new ReportService(Appointments, Visits);
        }

        public string FilePath(string name) => Path.Combine(Dir, name);

        public void Dispose()
        {
            try
            {
                Directory.Delete(Dir, true);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }

    /// <summary>Журнал для тестів: запам'ятовує повідомлення в списку.</summary>
    private sealed class ListLogger<T> : ILogger<T>
    {
        public System.Collections.Generic.List<string> Messages { get; } = new();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) =>
            Messages.Add($"{logLevel}: {formatter(state, exception)}");
    }

    private static void Check(string group, string input, string expected, string actual)
    {
        number++;
        bool ok = expected == actual;
        if (ok)
            passed++;
        Console.WriteLine($"Т{number,-4}{group,-11}{input,-52}{expected,-30}{actual,-30}{(ok ? "Так" : "Ні")}");
    }

    private static string M(decimal value) => value.ToString("F2");

    private static string YesNo(bool value) => value ? "так" : "ні";

    private static string Thrown(Action action)
    {
        try
        {
            action();
            return "немає винятку";
        }
        catch (Exception ex)
        {
            return ex.GetType().Name;
        }
    }

    private static string StatusOf(Appointment? a) => a is null ? "—" : DisplayNames.StatusName(a.Status);

    /// <summary>Запускає всі тести й друкує таблицю.</summary>
    public static void Run()
    {
        number = 0;
        passed = 0;
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        DateOnly day = WorkCalendar.NextWorkday(today);
        DateOnly nextDay = WorkCalendar.NextWorkday(day);
        DateOnly birth = new(2000, 5, 14);
        DateOnly saturday = today;
        while (saturday.DayOfWeek != DayOfWeek.Saturday)
            saturday = saturday.AddDays(1);

        Console.WriteLine("=== САМОПЕРЕВІРКА: ТЕСТИ ПР №7-№10 ===");
        Console.WriteLine($"{"№",-5}{"Група",-11}{"Вхідні дані",-52}{"Очікуваний",-30}{"Фактичний",-30}Пройдено");

        TariffSettings savedTariffs = Pricing.Settings;
        try
        {
            Pricing.Configure(new TariffSettings());
            RunPricingTests();
            RunModelTests(day, birth, saturday);
            RunScenarioTests(day, nextDay, birth);
            RunMiscTests();
            RunExtraTests(day, birth);
        }
        catch (Exception ex)
        {
            ConsoleMenu.ShowError($"\nТестування перервано винятком {ex.GetType().Name}: {ex.Message}");
        }
        finally
        {
            Pricing.Configure(savedTariffs);
        }

        Console.WriteLine($"\nПройдено тестів: {passed} з {number}");
    }

    // ------------------------------------------------------------ ПР №7: таблиця рішень і межі
    private static void PriceCase(string input, int minutes, bool repeat, bool privileged, decimal expected,
        PriceCategory category)
    {
        decimal total = Pricing.CalcTotal(minutes, Specialty.Therapist, Pricing.GetDiscount(repeat, privileged));
        Check("ПР7", input, $"{M(expected)}, {DisplayNames.CategoryName(category)}",
            $"{M(total)}, {DisplayNames.CategoryName(Pricing.GetCategory(total))}");
    }

    private static void RunPricingTests()
    {
        PriceCase("30 хв, повторний + пільговик (В1)", 30, true, true, 264m, PriceCategory.Economy);
        PriceCase("30 хв, повторний, не пільговик (В2)", 30, true, false, 528m, PriceCategory.Standard);
        PriceCase("30 хв, не повторний, пільговик (В3)", 30, false, true, 330m, PriceCategory.Economy);
        PriceCase("30 хв, не повторний, не пільговик (В4)", 30, false, false, 660m, PriceCategory.Standard);
        PriceCase("15 хв (нижня межа тривалості), В4", 15, false, false, 480m, PriceCategory.Economy);
        PriceCase("50 хв (межа категорій, S = 900), В4", 50, false, false, 900m, PriceCategory.Premium);
    }

    // ------------------------------------------------------------ ПР №9: модель
    private static void RunModelTests(DateOnly day, DateOnly birth, DateOnly saturday)
    {
        bool ok1 = Patient.TryCreate(1, "Коваленко Олена Іванівна", PhoneA, birth, null, out Patient? p1, out _);
        Check("ПР9", "Patient.TryCreate: коректні дані, код 1", "так, Id=1, картка null",
            $"{YesNo(ok1)}, Id={p1?.Id}, картка {(p1?.PaperCardNumber is null ? "null" : "є")}");

        bool ok2 = Patient.TryCreate(2, "Іваненко Іван", "0501234567", birth, null, out _, out string e2);
        Check("ПР9", "Patient.TryCreate: телефон без +380", "ні, помилка про телефон",
            $"{YesNo(ok2)}, {(e2.Contains("Телефон") ? "помилка про телефон" : e2)}");

        Check("ПР9", "Appointment: 08:30-09:00 (TimeSlot дозволяє)", "ArgumentException",
            Thrown(() => new PrimaryAppointment(1, Specialty.Therapist, day, TimeSlot.At(8, 30, 30))));

        Check("ПР9", "Appointment: запис на суботу", "ArgumentException",
            Thrown(() => new PrimaryAppointment(1, Specialty.Therapist, saturday, TimeSlot.At(9, 0, 30))));

        PrimaryAppointment primary = new(1, Specialty.Therapist, day, TimeSlot.At(9, 0, 30));
        RepeatAppointment repeat = new(1, Specialty.Therapist, day, TimeSlot.At(10, 0, 30));
        RepeatAppointment repeatPriv = new(1, Specialty.Therapist, day, TimeSlot.At(11, 0, 30), true);
        PreferentialAppointment pref = new(1, Specialty.Therapist, day, TimeSlot.At(12, 0, 30));

        System.Collections.Generic.List<Appointment> list = new() { primary, repeat, pref };
        decimal sum = 0;
        foreach (Appointment a in list)
            sum += a.CalculateCost();
        Check("ПР9", "Поліморфізм: Primary + Repeat + Preferential", M(1518m), M(sum));

        bool same = primary.Discount == Pricing.GetDiscount(false, false)
                    && repeat.Discount == Pricing.GetDiscount(true, false)
                    && repeatPriv.Discount == Pricing.GetDiscount(true, true)
                    && pref.Discount == Pricing.GetDiscount(false, true);
        Check("ПР9", "Знижки класів і Pricing.GetDiscount (4 комбінації)", "збігаються",
            same ? "збігаються" : "розбіжність");

        string description = repeat.GetDescription();
        Check("ПР9", "RepeatAppointment.GetDescription: override + base", "база + override",
            description.Contains("Терапевт") && description.Contains("знижка 20 %") ? "база + override" : description);

        string[] lines = Experiment.Run(day);
        bool lineA = lines[0].Contains("[override]");
        bool lineB = !lines[1].Contains("[new]");
        bool lineC = lines[2].Contains("[new]");
        Check("ПР9", "Експеримент override / new на ієрархії Appointment", "override, base, new",
            $"{(lineA ? "override" : "?")}, {(lineB ? "base" : "?")}, {(lineC ? "new" : "?")}");
    }

    // ------------------------------------------------------------ сервіси, стани, звіт, збереження
    private static void RunScenarioTests(DateOnly day, DateOnly nextDay, DateOnly birth)
    {
        using TestEnv env = new();

        // Процес 1
        bool regA = env.Registration.TryRegister("Мельник Марія Петрівна", PhoneA, birth, "К-0050",
            out Patient? patientA, out _);
        int idA = patientA?.Id ?? 0;
        Check("Процес 1", "TryRegister: коректні дані", "так, у сховищі: 1",
            $"{YesNo(regA)}, у сховищі: {env.Patients.Count}");

        bool dup = env.Registration.TryRegister("Мельник М. П.", PhoneA, birth, null, out _, out _);
        Check("Процес 1", "TryRegister: той самий телефон і дата народження", "ні, у сховищі: 1",
            $"{YesNo(dup)}, у сховищі: {env.Patients.Count}");

        env.Registration.TryRegister("Шевченко Іван Ігорович", PhoneB, birth, null, out Patient? patientB, out _);
        int idB = patientB?.Id ?? 0;

        bool upd = env.Registration.TryUpdate(idA, "Мельник Марія Олексіївна", PhoneA2, null, out _);
        Patient? updated = env.Patients.Find(idA);
        Check("Процес 1", "TryUpdate: нові ПІБ і телефон, картку прибрано", "так, +380671112233, картка null",
            $"{YesNo(upd)}, {updated?.Phone}, картка {(updated?.PaperCardNumber is null ? "null" : "є")}");

        int byName = env.Registration.Search("мельник").Count;
        int byPhone = env.Registration.Search("067 111 22 33").Count;
        Check("Процес 1", "Search: «мельник» і телефон із пробілами", "1 і 1", $"{byName} і {byPhone}");

        env.Registration.TryRegister("Тимчасовий Пацієнт", PhoneD, birth, null, out Patient? temp, out _);
        bool removedTemp = env.Registration.TryRemove(temp?.Id ?? 0, out _);
        Check("Процес 1", "TryRemove: пацієнт без записів", "так, у сховищі: 2",
            $"{YesNo(removedTemp)}, у сховищі: {env.Patients.Count}");

        // Процес 2
        bool b1 = env.Booking.TryBook(false, false, idA, Specialty.Therapist, day, TimeSlot.At(9, 0, 30),
            out Appointment? ap1, out _);
        Check("Процес 2", "TryBook: терапевт, 09:00-09:30", $"так, Підтверджений, {M(660m)}",
            $"{YesNo(b1)}, {StatusOf(ap1)}, {M(ap1?.CalculateCost() ?? 0m)}");

        bool bUnknown = env.Booking.TryBook(false, false, 9999, Specialty.Therapist, day, TimeSlot.At(14, 0, 30),
            out _, out _);
        Check("Процес 2", "TryBook: пацієнта з кодом 9999 немає", "ні", YesNo(bUnknown));

        bool bOverlap = env.Booking.TryBook(false, false, idB, Specialty.Therapist, day, TimeSlot.At(9, 15, 30),
            out _, out _);
        Check("Процес 2", "TryBook: накладка 09:15-09:45 на запис 09:00-09:30", "ні", YesNo(bOverlap));

        bool bAdjacent = env.Booking.TryBook(false, false, idB, Specialty.Therapist, day, TimeSlot.At(9, 30, 30),
            out Appointment? ap2, out _);
        Check("Процес 2", "TryBook: 09:30-10:00 одразу після 09:00-09:30 (межа)", "так", YesNo(bAdjacent));

        bool removedA = env.Registration.TryRemove(idA, out _);
        Check("Процес 2", "TryRemove: пацієнт має запис на прийом", "ні, пацієнт залишився",
            $"{YesNo(removedA)}, {(env.Patients.Find(idA) is null ? "видалено" : "пацієнт залишився")}");

        bool cancelled = env.Booking.TryCancel(ap2?.Number ?? 0, out _);
        Check("Процес 2", "TryCancel: запис 09:30-10:00", "так, Скасований", $"{YesNo(cancelled)}, {StatusOf(ap2)}");

        bool bFreed = env.Booking.TryBook(false, false, idB, Specialty.Therapist, day, TimeSlot.At(9, 30, 30),
            out Appointment? ap3, out _);
        Check("Процес 2", "TryBook: скасований час знову вільний", "так", YesNo(bFreed));

        bool reCancelled = env.Booking.TryReschedule(ap2?.Number ?? 0, nextDay, TimeSlot.At(10, 0, 30), out _);
        Check("Процес 2", "TryReschedule: скасований запис (перехід заборонено)", "ні", YesNo(reCancelled));

        bool moved = env.Booking.TryReschedule(ap1?.Number ?? 0, nextDay, TimeSlot.At(10, 0, 30), out _);
        Check("Процес 2", "TryReschedule: запис 09:00 на наступний робочий день 10:00",
            $"так, Перенесений, {nextDay:dd.MM.yyyy} 10:00-10:30",
            $"{YesNo(moved)}, {StatusOf(ap1)}, {ap1?.Date:dd.MM.yyyy} {ap1?.Slot}");

        // Процес 3
        System.Collections.Generic.IReadOnlyList<Reminder> reminders = env.Reminders.GetReminders(day.AddDays(-1));
        Check("Процес 3", "GetReminders: на завтра один активний і один скасований", $"1, {PhoneB}",
            $"{reminders.Count}, {reminders.FirstOrDefault()?.Phone}");

        // Процес 4
        bool arrived = env.VisitService.TryRegisterAttendance(ap3?.Number ?? 0, true, out Visit? visitArrived, out _);
        Check("Процес 4", "XOR J1: гілка «пацієнт прийшов»", "так, Прийшов",
            $"{YesNo(arrived)}, {(visitArrived is null ? "—" : DisplayNames.StatusName(visitArrived.Status))}");

        bool again = env.VisitService.TryRegisterAttendance(ap3?.Number ?? 0, true, out _, out _);
        Check("Процес 4", "Повторна відмітка явки для того самого запису", "ні", YesNo(again));

        bool noShow = env.VisitService.TryRegisterAttendance(ap1?.Number ?? 0, false, out Visit? visitNoShow, out _);
        Check("Процес 4", "XOR J1: гілка «пацієнт не з'явився»", "так, Неявка",
            $"{YesNo(noShow)}, {(visitNoShow is null ? "—" : DisplayNames.StatusName(visitNoShow.Status))}");

        bool completeNoShow = env.VisitService.TryCompleteVisit(visitNoShow?.Number ?? 0, out _, out _);
        Check("Процес 4", "TryCompleteVisit: візит зі статусом Неявка", "ні, Неявка",
            $"{YesNo(completeNoShow)}, {(visitNoShow is null ? "—" : DisplayNames.StatusName(visitNoShow.Status))}");

        bool completed = env.VisitService.TryCompleteVisit(visitArrived?.Number ?? 0, out Visit? visitDone, out _);
        string receipt = visitDone?.ReceiptNumber ?? string.Empty;
        Check("Процес 4", "TryCompleteVisit: AND J2 і J3 (оплата + проведено)", $"так, Проведено, {M(660m)}, є квитанція",
            $"{YesNo(completed)}, {(visitDone is null ? "—" : DisplayNames.StatusName(visitDone.Status))}, " +
            $"{M(visitDone?.Amount ?? 0m)}, {(receipt.StartsWith("R-") ? "є квитанція" : "немає квитанції")}");

        bool cancelAfterVisit = env.Booking.TryCancel(ap3?.Number ?? 0, out _);
        Check("Процес 4", "TryCancel: запис, за яким уже є візит", "ні", YesNo(cancelAfterVisit));

        // Процес 5
        System.Collections.Generic.IReadOnlyList<DoctorReportRow> rows = env.Reports.GetDoctorReport(day, nextDay);
        ReportTotals totals = env.Reports.GetTotals(rows);
        DoctorReportRow therapist = rows.First(r => r.Specialty == Specialty.Therapist);
        Check("Процес 5", "Звіт за період: записів/скасовано/проведено/неявок, дохід",
            $"3/1/1/1, {M(660m)}; разом 3",
            $"{therapist.Total}/{therapist.Cancelled}/{therapist.Completed}/{therapist.NoShow}, " +
            $"{M(therapist.Revenue)}; разом {totals.Total}");

        System.Collections.Generic.IReadOnlyList<DoctorReportRow> cardiologyOnly =
            env.Reports.GetDoctorReport(day, nextDay, Specialty.Cardiologist);
        System.Collections.Generic.IReadOnlyList<DoctorReportRow> withNoShows =
            env.Reports.GetDoctorReport(day, nextDay, onlyWithNoShows: true);
        Check("Процес 5", "Фільтри: лише кардіолог; лише лікарі з неявками", "1 рядок, 0 записів; 1 рядок, Терапевт",
            $"{cardiologyOnly.Count} рядок, {cardiologyOnly.FirstOrDefault()?.Total} записів; " +
            $"{withNoShows.Count} рядок, {(withNoShows.Count > 0 ? DisplayNames.SpecialtyName(withNoShows[0].Specialty) : "—")}");

        DateOnly future = new(2099, 6, 1);
        while (!WorkCalendar.IsWorkday(future))
            future = future.AddDays(1);
        env.Booking.TryBook(false, false, idA, Specialty.Cardiologist, future, TimeSlot.At(9, 0, 30), out _, out _);
        env.Booking.TryBook(false, false, idA, Specialty.Cardiologist, future, TimeSlot.At(11, 0, 30), out _, out _);
        int[] perDay = env.Reports.GetVisitsPerDay(future.Year, future.Month);
        int max = Statistics.FindMax(perDay, out int maxIndex);
        Check("Процес 5", "GetVisitsPerDay: червень 2099, два записи в один день",
            $"30 днів, сума 2, макс 2 (день {future.Day})",
            $"{perDay.Length} днів, сума {Statistics.Sum(perDay)}, макс {max} (день {maxIndex + 1})");

        // Збереження й повторне завантаження
        JsonPatientRepository patients2 = new(env.FilePath("patients.json"));
        Patient? reloadedA = patients2.Find(idA);
        Check("Збереження", "Повторне завантаження пацієнтів з файлу", "2, +380671112233, картка null",
            $"{patients2.Count}, {reloadedA?.Phone}, картка {(reloadedA?.PaperCardNumber is null ? "null" : "є")}");

        JsonAppointmentRepository appointments2 = new(env.FilePath("appointments.json"));
        Appointment? r1 = appointments2.Find(ap1?.Number ?? 0);
        Appointment? r2 = appointments2.Find(ap2?.Number ?? 0);
        Check("Збереження", "Повторне завантаження записів (стан, час, клас)",
            "Перенесений, 10:00-10:30, PrimaryAppointment; Скасований; 5 записів",
            $"{StatusOf(r1)}, {r1?.Slot}, {r1?.GetType().Name}; {StatusOf(r2)}; {appointments2.Count} записів");

        JsonVisitRepository visits2 = new(env.FilePath("visits.json"));
        Visit? reloadedVisit = visits2.Find(visitDone?.Number ?? 0);
        Check("Збереження", "Повторне завантаження візитів (стан, сума, квитанція)",
            $"2 візити; Проведено, {M(660m)}, {receipt}",
            $"{visits2.Count} візити; {(reloadedVisit is null ? "—" : DisplayNames.StatusName(reloadedVisit.Status))}, " +
            $"{M(reloadedVisit?.Amount ?? 0m)}, {reloadedVisit?.ReceiptNumber}");

        int maxNumber = appointments2.GetAll().Max(a => a.Number);
        Appointment extra = AppointmentFactory.Create(false, false, idA, Specialty.Pediatrician, future,
            TimeSlot.At(15, 0, 30));
        bool added = appointments2.Add(extra);
        Check("Збереження", "Новий запис після завантаження: унікальний номер", "так, унікальний, записів 6",
            $"{YesNo(added)}, {(extra.Number > maxNumber ? "унікальний" : "дубль")}, записів {appointments2.Count}");

        File.WriteAllText(env.FilePath("bad.json"), "{ це не JSON");
        Check("Збереження", "Пошкоджений файл JSON", "InvalidDataException",
            Thrown(() => new JsonPatientRepository(env.FilePath("bad.json"))));

        string mixed = @"[{""Id"":1,""FullName"":""Тест Тестович"",""Phone"":""+380501234567"",""BirthDate"":""2000-05-14"",""PaperCardNumber"":null},"
                       + @"{""Id"":2,""FullName"":""Погані Дані"",""Phone"":""123"",""BirthDate"":""2000-05-14"",""PaperCardNumber"":null}]";
        File.WriteAllText(env.FilePath("mixed.json"), mixed);
        JsonPatientRepository mixedRepo = new(env.FilePath("mixed.json"));
        Check("Збереження", "Файл із одним коректним і одним некоректним записом", "завантажено 1, пропущено 1",
            $"завантажено {mixedRepo.Count}, пропущено {mixedRepo.SkippedCount}");
    }

    // ------------------------------------------------------------ введення, масиви, рекурсія
    private static void RunMiscTests()
    {
        bool d1 = ConsoleInput.TryParseDate("31.02.2026", out _);
        bool d2 = ConsoleInput.TryParseDate("abc", out _);
        bool d3 = ConsoleInput.TryParseDate("5.3.2026", out _);
        Check("Введення", "TryParseDate: 31.02.2026; abc; 5.3.2026", "ні, ні, так",
            $"{YesNo(d1)}, {YesNo(d2)}, {YesNo(d3)}");

        bool t1 = ConsoleInput.TryParseTime("25:00", out _);
        bool t2 = ConsoleInput.TryParseTime("", out _);
        bool t3 = ConsoleInput.TryParseTime("9:30", out _);
        Check("Введення", "TryParseTime: 25:00; порожньо; 9:30", "ні, ні, так",
            $"{YesNo(t1)}, {YesNo(t2)}, {YesNo(t3)}");

        int maxValue = Statistics.FindMax(new[] { 5, 9, 2 }, out int index);
        int emptyMax = Statistics.FindMax(new int[0], out int emptyIndex);
        double average = Statistics.Average(new[] { 1, 2, 3, 4 });
        Check("ПР8", "Statistics: FindMax {5,9,2}; FindMax {}; Average {1,2,3,4}", "9 (1); 0 (-1); 2.5",
            $"{maxValue} ({index}); {emptyMax} ({emptyIndex}); {average.ToString(CultureInfo.InvariantCulture)}");

        int nodes = ModelTree.PrintChildren(ModelTree.WorkNames, ModelTree.WorkParents, -1, 0, print: false);
        Check("ПР8", "PrintChildren: дерево моделі IDEF0 + IDEF3", "13", nodes.ToString());
    }

    // ------------------------------------------------------------ додаткова вимога 13: тарифи в конфігурації, журнал
    private static void RunExtraTests(DateOnly day, DateOnly birth)
    {
        TariffSettings custom = new() { BaseFee = 100m, PricePerMinute = 10m };
        Pricing.Configure(custom);
        decimal customTotal = Pricing.CalcTotal(30, Specialty.Therapist, 0m);
        Pricing.Configure(new TariffSettings());
        Check("Тарифи", "Pricing.Configure: BaseFee 100, хвилина 10, 30 хв, терапевт", M(400m), M(customTotal));

        TariffSettings invalid = new() { PricePerMinute = 0m };
        string rejected = Thrown(() => Pricing.Configure(invalid));
        Check("Тарифи", "Pricing.Configure: ціна хвилини 0 (некоректно)", "ArgumentException, тариф не змінено",
            $"{rejected}, {(Pricing.PricePerMinute == 12m ? "тариф не змінено" : "тариф змінено")}");

        string json = Path.Combine(Path.GetTempPath(), "clinic_selftest_" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            File.WriteAllText(json, @"{ ""Tariffs"": { ""BaseFee"": 400, ""PricePerMinute"": 10.5 } }");
            IConfigurationRoot configuration = new ConfigurationBuilder().AddJsonFile(json, optional: false).Build();
            TariffSettings loaded = configuration.GetSection("Tariffs").Get<TariffSettings>() ?? new TariffSettings();
            Check("Тарифи", "Читання тарифів з JSON-конфігурації (BaseFee 400, хвилина 10.5)",
                $"{M(400m)}, {M(10.5m)}, {M(1m)}, коректно",
                $"{M(loaded.BaseFee)}, {M(loaded.PricePerMinute)}, {M(loaded.GetCoefficient(Specialty.Therapist))}, " +
                (loaded.Validate() is null ? "коректно" : "некоректно"));
        }
        finally
        {
            File.Delete(json);
        }

        using TestEnv env = new();
        ListLogger<BookingService> log = new();
        BookingService booking = new(env.Patients, env.Appointments, env.Visits, log);
        env.Registration.TryRegister("Журнал Тестовий", PhoneA, birth, null, out Patient? patient, out _);
        int id = patient?.Id ?? 0;
        booking.TryBook(false, false, id, Specialty.Therapist, day, TimeSlot.At(9, 0, 30), out _, out _);
        booking.TryBook(false, false, id, Specialty.Therapist, day, TimeSlot.At(9, 15, 30), out _, out _);
        int infos = log.Messages.Count(m => m.StartsWith("Information"));
        int warnings = log.Messages.Count(m => m.StartsWith("Warning"));
        Check("Журнал", "ILogger у BookingService: запис і відхилена накладка", "Information: 1, Warning: 1",
            $"Information: {infos}, Warning: {warnings}");
    }
}
