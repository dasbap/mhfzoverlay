using System.Reflection;
using RainOverlay.App;
using Xunit;

namespace RainOverlay.Tests;

public class CrashDiagnosticsTests
{
    [Fact]
    public void ConstructorWrapperDoesNotHideTheActualCause()
    {
        var cause = new InvalidOperationException("Owner window not shown");
        var exception = new Exception("XAML construction failed", new TargetInvocationException(cause));
        Assert.Equal("Owner window not shown", CrashDiagnostics.Summary(exception));
    }
    [Fact]
    public void FullReportKeepsTheVersionAndTheWholeExceptionChain()
    {
        var exception = new Exception("XAML wrapper", new InvalidOperationException("Actual startup cause"));
        var time = new DateTimeOffset(2026, 11, 1, 12, 0, 0, TimeSpan.Zero);
        string report = CrashDiagnostics.Format(exception, "0.1.4+test", time);
        Assert.Contains("0.1.4+test", report);
        Assert.Contains("2026-11-01T12:00:00", report);
        Assert.Contains("XAML wrapper", report);
        Assert.Contains("InvalidOperationException", report);
        Assert.Contains("Actual startup cause", report);
    }
}
