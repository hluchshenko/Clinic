using System;

namespace ClinicBooking.ConsoleUI;

/// <summary>Результат обробки пункту меню.</summary>
public enum MenuResult { Unknown, Done, Nested }

/// <summary>Універсальне меню (рефакторинг з ПР №8): один метод Run для всіх меню програми.</summary>
public static class ConsoleMenu
{
    private const int MenuWidth = 65;

    /// <summary>Показує меню в циклі, поки не обрано пункт 0.</summary>
    public static void Run(string title, string[] items, string exitText, Func<int, MenuResult> handle)
    {
        while (true)
        {
            Print(title, items, exitText);
            int choice = ConsoleInput.ReadMenuChoice();
            Console.WriteLine();

            if (choice == 0)
                break;

            MenuResult result = handle(choice);
            if (result == MenuResult.Unknown)
                ShowError($"Немає такого пункту меню. Оберіть 0-{items.Length}.");
            if (result != MenuResult.Nested)
                PauseAndClear("\nНатисніть Enter, щоб повернутися до меню...");
        }

        Console.Clear();
    }

    /// <summary>Друкує меню.</summary>
    public static void Print(string title, string[] items, string exitText)
    {
        Console.WriteLine(new string('=', MenuWidth));
        Console.WriteLine("  " + title);
        Console.WriteLine(new string('-', MenuWidth));
        for (int i = 0; i < items.Length; i++)
            Console.WriteLine($"[{i + 1}] - {items[i]}");
        Console.WriteLine($"[0] - {exitText}");
        Console.WriteLine(new string('=', MenuWidth));
        Console.Write("Оберіть пункт: ");
    }

    /// <summary>Виводить повідомлення про помилку червоним кольором.</summary>
    public static void ShowError(string message)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine(message);
        Console.ResetColor();
    }

    /// <summary>Пауза до натискання Enter і очищення екрана.</summary>
    public static void PauseAndClear(string message)
    {
        Console.Write(message);
        ConsoleInput.ReadLine();
        Console.Clear();
    }
}
