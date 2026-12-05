using System;
using System.IO;
using System.Text;
using ClinicBooking.Core.Repositories;

namespace ClinicBooking.ConsoleUI;

internal static class Program
{
    private static int Main()
    {
        ConfigureConsole();
        string dataDirectory = ResolveDataDirectory();

        try
        {
            JsonPatientRepository patients = new(Path.Combine(dataDirectory, "patients.json"));
            JsonAppointmentRepository appointments = new(Path.Combine(dataDirectory, "appointments.json"));
            JsonVisitRepository visits = new(Path.Combine(dataDirectory, "visits.json"));

            int skipped = patients.SkippedCount + appointments.SkippedCount + visits.SkippedCount;
            if (skipped > 0)
                ConsoleMenu.ShowError($"Увага: під час завантаження пропущено некоректних записів: {skipped}.");

            ClinicApp app = new(patients, appointments, visits, dataDirectory);
            app.Run();
            Console.WriteLine("Роботу програми завершено.");
            return 0;
        }
        catch (InvalidDataException ex)
        {
            ConsoleMenu.ShowError(ex.Message);
            ConsoleMenu.ShowError("Виправте або видаліть пошкоджений файл і запустіть програму знову.");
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

    private static void ConfigureConsole()
    {
        Console.OutputEncoding = Encoding.UTF8;
        if (OperatingSystem.IsWindows())
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            Console.InputEncoding = Encoding.GetEncoding(1251);
        }
    }

    private static string ResolveDataDirectory()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (dir.GetFiles("*.sln*").Length > 0)
                return Path.Combine(dir.FullName, "data");
            dir = dir.Parent;
        }

        return Path.Combine(AppContext.BaseDirectory, "data");
    }
}
