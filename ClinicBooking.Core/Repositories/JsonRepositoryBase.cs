using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ClinicBooking.Core.Repositories;

/// <summary>
/// Спільна основа JSON-сховищ: словник у пам'яті та збереження файлу після кожної зміни.
/// T - клас моделі, TRecord - проста структура для запису у файл.
/// </summary>
public abstract class JsonRepositoryBase<T, TRecord> where T : class
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly Dictionary<int, T> items = new();
    private readonly string path;

    /// <summary>Створює сховище для файлу; сам файл читає метод Load, який викликає нащадок.</summary>
    protected JsonRepositoryBase(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("Шлях до файлу даних не може бути порожнім.");
        this.path = path;
    }

    /// <summary>Кількість об'єктів у сховищі.</summary>
    public int Count => items.Count;

    /// <summary>Скільки записів файлу пропущено через некоректні дані під час останнього завантаження.</summary>
    public int SkippedCount { get; private set; }

    /// <summary>Ключ об'єкта.</summary>
    protected abstract int KeyOf(T item);

    /// <summary>Перетворює об'єкт моделі на запис для файлу.</summary>
    protected abstract TRecord ToRecord(T item);

    /// <summary>Відновлює об'єкт моделі із запису файлу; кидає ArgumentException, якщо дані некоректні.</summary>
    protected abstract T FromRecord(TRecord record);

    /// <summary>Читає файл; відсутній файл означає порожнє сховище, пошкоджений - InvalidDataException.</summary>
    protected void Load()
    {
        items.Clear();
        SkippedCount = 0;
        if (!File.Exists(path))
            return;

        List<TRecord>? records;
        try
        {
            records = JsonSerializer.Deserialize<List<TRecord>>(File.ReadAllText(path), Options);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"Файл даних «{path}» пошкоджено: {ex.Message}", ex);
        }

        if (records is null)
            return;

        foreach (TRecord record in records)
        {
            if (record is null)
            {
                SkippedCount++;
                continue;
            }

            try
            {
                T item = FromRecord(record);
                if (!items.TryAdd(KeyOf(item), item))
                    SkippedCount++;
            }
            catch (ArgumentException)
            {
                SkippedCount++;
            }
        }
    }

    /// <summary>Записує всі об'єкти у файл (спочатку у тимчасовий, потім підміна).</summary>
    protected void Save()
    {
        string? directory = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        List<TRecord> records = items.Values.OrderBy(i => KeyOf(i)).Select(i => ToRecord(i)).ToList();
        string temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(records, Options));
        File.Move(temp, path, overwrite: true);
    }

    /// <summary>Додає об'єкт і зберігає файл.</summary>
    protected bool AddCore(T item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (!items.TryAdd(KeyOf(item), item))
            return false;
        Save();
        return true;
    }

    /// <summary>Шукає об'єкт за ключем.</summary>
    protected T? FindCore(int key) => items.TryGetValue(key, out T? found) ? found : null;

    /// <summary>Усі об'єкти, впорядковані за ключем.</summary>
    protected IReadOnlyList<T> GetAllCore() => items.Values.OrderBy(i => KeyOf(i)).ToList();

    /// <summary>Замінює об'єкт за його ключем і зберігає файл.</summary>
    protected bool UpdateCore(T item)
    {
        ArgumentNullException.ThrowIfNull(item);
        int key = KeyOf(item);
        if (!items.ContainsKey(key))
            return false;
        items[key] = item;
        Save();
        return true;
    }

    /// <summary>Видаляє об'єкт за ключем і зберігає файл.</summary>
    protected bool RemoveCore(int key)
    {
        if (!items.Remove(key))
            return false;
        Save();
        return true;
    }
}
