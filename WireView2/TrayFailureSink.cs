using System;
using System.Linq;
using Avalonia.Logging;

namespace WireView2;

/// <summary>
/// Reports a tray icon that Avalonia could not register. Avalonia handles that
/// failure itself and only logs it, as an error with the exception attached and
/// the D-Bus tray icon as its source. Everything is passed on to the sink that
/// was there before.
/// </summary>
internal sealed class TrayFailureSink : ILogSink
{
    private const string TraySource = "Avalonia.FreeDesktop.DBusTrayIconImpl";

    private readonly ILogSink? _next;
    private readonly Action<Exception> _onFailure;

    public TrayFailureSink(ILogSink? next, Action<Exception> onFailure)
    {
        _next = next;
        _onFailure = onFailure;
    }

    public bool IsEnabled(LogEventLevel level, string area) =>
        level >= LogEventLevel.Error || _next?.IsEnabled(level, area) == true;

    public void Log(LogEventLevel level, string area, object? source, string messageTemplate)
    {
        if (_next?.IsEnabled(level, area) == true)
            _next.Log(level, area, source, messageTemplate);
    }

    public void Log(LogEventLevel level, string area, object? source, string messageTemplate,
        params object?[] propertyValues)
    {
        if (_next?.IsEnabled(level, area) == true)
            _next.Log(level, area, source, messageTemplate, propertyValues);
        if (level >= LogEventLevel.Error && source?.GetType().FullName == TraySource
            && propertyValues.OfType<Exception>().FirstOrDefault() is { } error)
            _onFailure(error);
    }
}
