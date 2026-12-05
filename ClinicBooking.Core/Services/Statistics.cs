namespace ClinicBooking.Core.Services;

/// <summary>Прості обчислення над масивами (методи з ПР №8), що використовуються у звіті.</summary>
public static class Statistics
{
    /// <summary>Сума елементів.</summary>
    public static int Sum(int[] values)
    {
        int sum = 0;
        foreach (int v in values)
            sum += v;
        return sum;
    }

    /// <summary>Середнє значення; для порожнього масиву 0.</summary>
    public static double Average(int[] values)
    {
        if (values.Length == 0)
            return 0;
        return (double)Sum(values) / values.Length;
    }

    /// <summary>Максимум; індекс першого максимуму повертається через out (для порожнього масиву -1).</summary>
    public static int FindMax(int[] values, out int index)
    {
        index = -1;
        if (values.Length == 0)
            return 0;

        index = 0;
        for (int i = 1; i < values.Length; i++)
            if (values[i] > values[index])
                index = i;
        return values[index];
    }
}
