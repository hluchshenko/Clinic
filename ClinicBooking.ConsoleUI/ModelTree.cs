using System;

namespace ClinicBooking.ConsoleUI;

/// <summary>Ієрархія робіт моделі IDEF0 і IDEF3 (рекурсія з ПР №8).</summary>
public static class ModelTree
{
    /// <summary>Назви робіт: А0, А1-А5 (IDEF0), UOW 1-7 (IDEF3 роботи А4).</summary>
    public static readonly string[] WorkNames =
    {
        "А0 Обслуговувати запис пацієнтів до клініки",
        "А1 Зареєструвати пацієнта", "А2 Записати пацієнта на прийом", "А3 Нагадати про візит",
        "А4 Обслужити візит пацієнта", "А5 Сформувати звіт про завантаження лікарів",
        "UOW 1 Перевірити явку пацієнта", "UOW 2 Відмітити прихід пацієнта", "UOW 3 Провести прийом",
        "UOW 4 Прийняти оплату та видати квитанцію", "UOW 5 Внести відмітку про проведення прийому",
        "UOW 6 Позначити неявку пацієнта", "UOW 7 Зафіксувати запис про візит"
    };

    /// <summary>Індекс батьківської роботи для кожної роботи (у кореня -1).</summary>
    public static readonly int[] WorkParents = { -1, 0, 0, 0, 0, 0, 4, 4, 4, 4, 4, 4, 4 };

    /// <summary>Рекурсивно друкує нащадків роботи з відступами й повертає кількість вузлів.</summary>
    public static int PrintChildren(string[] names, int[] parents, int parent, int level, bool print = true)
    {
        int count = 0;
        for (int i = 0; i < names.Length; i++)
        {
            if (parents[i] != parent)
                continue;

            if (print)
                Console.WriteLine(new string(' ', level * 4) + names[i]);

            count += 1 + PrintChildren(names, parents, i, level + 1, print);
        }

        return count;
    }

    /// <summary>Друкує все дерево моделі.</summary>
    public static void Show()
    {
        int count = PrintChildren(WorkNames, WorkParents, -1, 0);
        Console.WriteLine($"\nУсього робіт: {count}");
    }
}
