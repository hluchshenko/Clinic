using System;
using System.IO;
using System.Linq;
using Microsoft.Extensions.Logging;

namespace ClinicBooking.ConsoleUI;

/// <summary>Провайдер журналу, що дописує повідомлення у текстовий файл (щоб журнал не заважав меню на екрані).</summary>
internal sealed class FileLoggerProvider : ILoggerProvider
{
    private readonly string path;
    private readonly object sync = new();

    public FileLoggerProvider(string path)
    {
        this.path = path;
    }

    public ILogger CreateLogger(string categoryName) => new FileLogger(path, categoryName, sync);

    public void Dispose()
    {
    }
}

/// <summary>Журнал одного класу: рядок виду «дата [рівень] клас: повідомлення».</summary>
internal sealed class FileLogger : ILogger
{
    private readonly string path;
    private readonly string category;
    private readonly object sync;

    public FileLogger(string path, string categoryName, object sync)
    {
        this.path = path;
        category = categoryName.Split('.').Last();
        this.sync = sync;
    }

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        if (!IsEnabled(logLevel))
            return;

        string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{logLevel}] {category}: {formatter(state, exception)}";
        if (exception is not null)
            line += Environment.NewLine + exception;

        lock (sync)
        {
            try
            {
                File.AppendAllText(path, line + Environment.NewLine);
            }
            catch (IOException)
            {
                // Помилка запису в журнал не повинна зупиняти роботу програми.
            }
        }
    }
}
