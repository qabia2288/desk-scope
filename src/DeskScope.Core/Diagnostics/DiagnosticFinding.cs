namespace DeskScope.Core.Diagnostics;

public enum DiagnosticSeverity
{
    Information,
    Warning,
    Critical
}

public sealed record DiagnosticFinding(
    string Code,
    string Title,
    string Description,
    DiagnosticSeverity Severity);
