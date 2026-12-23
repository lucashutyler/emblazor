namespace Emblazor.Rendering;

/// <summary>An action waiting to be confirmed, and everything its form has to post again for it to run.</summary>
internal sealed record ConfirmationStep(string FormId, string? Title, string Message, bool Danger, IReadOnlyList<(string Name, string Value)> Fields)
{
    public const string ConfirmedField = "e.confirmed";
}
