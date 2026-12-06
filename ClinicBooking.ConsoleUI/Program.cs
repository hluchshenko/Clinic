using System;
using System.IO;
using System.Text;
using ClinicBooking.Core.Models;
using ClinicBooking.Core.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ClinicBooking.ConsoleUI;

internal static class Program
{
    private static int Main()
    {
        ConfigureConsole();

        try
        {
            string rootDirectory = ResolveRootDirectory();
            string dataDirectory = Path.Combine(rootDirectory, "data");
            Directory.CreateDirectory(dataDirectory);

            IConfigurationRoot configuration = new ConfigurationBuilder()
                .SetBasePath(rootDirectory)
                .AddJsonFile("appsettings.json", optional: true)
                .Build();

            LogLevel level = Enum.TryParse(configuration["Logging:MinimumLevel"], true, out LogLevel parsed)
                ? parsed
                : LogLevel.Information;

            using ILoggerFactory loggerFactory = LoggerFactory.Create(builder => builder
                .SetMinimumLevel(level)
                .AddProvider(new FileLoggerProvider(Path.Combine(dataDirectory, "clinic.log"))));
            ILogger logger = loggerFactory.CreateLogger("Program");
            logger.LogInformation("Програму запущено, папка даних: {DataDirectory}", dataDirectory);

            ApplyTariffs(configuration, logger);

            JsonPatientRepository patients;
            JsonAppointmentRepository appointments;
            JsonVisitRepository visits;
            try
            {
                patients = new(Path.Combine(dataDirectory, "patients.json"));
                appointments = new(Path.Combine(dataDirectory, "appointments.json"));
                visits = new(Path.Combine(dataDirectory, "visits.json"));
            }
            catch (InvalidDataException ex)
            {
                logger.LogError(ex, "Не вдалося завантажити файли даних");
                throw;
            }

            int skipped = patients.SkippedCount + appointments.SkippedCount + visits.SkippedCount;
            if (skipped > 0)
            {
                logger.LogWarning("Під час завантаження пропущено некоректних записів: {Skipped}", skipped);
                ConsoleMenu.ShowError($"Увага: під час завантаження пропущено некоректних записів: {skipped}.");
            }

            ClinicApp app = new(patients, appointments, visits, dataDirectory, loggerFactory);
            app.Run();
            logger.LogInformation("Роботу програми завершено");
            Console.WriteLine("Роботу програми завершено.");
            return 0;
        }
        catch (InvalidDataException ex)
        {
            ConsoleMenu.ShowError(ex.Message);
            ConsoleMenu.ShowError("Виправте або видаліть пошкоджений файл і запустіть програму знову.");
            return 1;
        }
        catch (FormatException ex)
        {
            ConsoleMenu.ShowError("Файл appsettings.json має некоректний формат: " + ex.Message);
            return 1;
        }
        catch (EndOfStreamException)
        {
            Console.WriteLine();
            Console.WriteLine("Введення завершено. Роботу програми завершено.");
            return 0;
        }
        catch (IOException ex)
        {
            ConsoleMenu.ShowError("Помилка роботи з файлами даних: " + ex.Message);
            return 1;
        }
    }

    // Тарифи читаються з розділу Tariffs файлу appsettings.json; некоректні значення замінюються стандартними.
    private static void ApplyTariffs(IConfiguration configuration, ILogger logger)
    {
        TariffSettings tariffs;
        try
        {
            tariffs = configuration.GetSection("Tariffs").Get<TariffSettings>() ?? new TariffSettings();
        }
        catch (InvalidOperationException ex)
        {
            logger.LogError(ex, "Не вдалося прочитати тарифи з appsettings.json");
            ConsoleMenu.ShowError("Тарифи в appsettings.json мають некоректні значення. Використано стандартні.");
            return;
        }

        string? problem = tariffs.Validate();
        if (problem is not null)
        {
            logger.LogError("Некоректні тарифи в appsettings.json: {Problem}. Використано стандартні.", problem);
            ConsoleMenu.ShowError($"Тарифи в appsettings.json некоректні ({problem}). Використано стандартні.");
            return;
        }

        Pricing.Configure(tariffs);
        logger.LogInformation("Тарифи: базова плата {BaseFee}, ціна хвилини {PricePerMinute}",
            tariffs.BaseFee, tariffs.PricePerMinute);
    }

    // Вивід у UTF-8; ввід у Windows - у кодуванні 1251, бо UTF-8 ввід у консолі Windows ламає кирилицю,
    // а кодування за замовчуванням (866) не має української літери і.
    private static void ConfigureConsole()
    {
        Console.OutputEncoding = Encoding.UTF8;
        if (OperatingSystem.IsWindows())
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            Console.InputEncoding = Encoding.GetEncoding(1251);
        }
    }

    // Файли appsettings.json і папка data лежать поруч із файлом .sln; якщо його не знайдено, поруч із програмою.
    private static string ResolveRootDirectory()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (dir.GetFiles("*.sln*").Length > 0)
                return dir.FullName;
            dir = dir.Parent;
        }

        return AppContext.BaseDirectory;
    }
}
