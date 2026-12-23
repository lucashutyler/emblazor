using System.Text.Json;
using Emblazor.Actions;
using Emblazor.Documents;

namespace Emblazor;

/// <summary>What <see cref="ESpreadsheet"/> and the other document tools share: the document's identity and the save protocol's actions.</summary>
public abstract class DocumentToolBase : EmblazorComponentBase
{
    /// <summary>
    /// Identifies the document. A save or a sync from a page that shows another one is refused, so derive it from what
    /// <c>DocumentProvider</c> opens.
    /// </summary>
    [Parameter, EditorRequired] public string DocumentId { get; set; } = "";

    /// <summary>The name other people see on what this person is editing. Read on the server for every request.</summary>
    [Parameter] public string? EditorName { get; set; }

    /// <summary>What the document is, for assistive technology.</summary>
    [Parameter] public string? AriaLabel { get; set; }

    /// <summary>Identifies the component on the page. Required when a page has more than one of the same type.</summary>
    [Parameter] public string? Name { get; set; }

    [CascadingParameter] private protected HttpContext? HttpContext { get; set; }

    [Inject] private protected TimeProvider Time { get; set; } = default!;

    private protected CancellationToken Aborted => HttpContext?.RequestAborted ?? CancellationToken.None;

    private protected DateTimeOffset Now => Time.GetUtcNow();

    private protected abstract bool CanSave { get; }

    protected override void OnParametersSet()
    {
        if (string.IsNullOrEmpty(DocumentId))
        {
            throw new InvalidOperationException($"{GetType().Name} needs a {nameof(DocumentId)} that identifies the document it shows.");
        }

        base.OnParametersSet();
    }

    private protected abstract Task SaveAsync(EmblazorAction action, ChangeRequest request);

    private protected abstract Task ReadAsync(EmblazorAction action);

    private protected async Task HandleActionAsync(EmblazorAction action)
    {
        if (action.Single(ChangeRequest.DocumentField) != DocumentId)
        {
            Reject("This page shows another document now. Reload it.");
            return;
        }

        try
        {
            if (action.Type != "save")
            {
                await ReadAsync(action);
                return;
            }

            if (!CanSave)
            {
                Reject("This document is read-only.");
                return;
            }

            await SaveAsync(action, ChangeRequest.Parse(action, EditorName));
        }
        catch (BadRequestException ex)
        {
            Reject(ex.Message);
        }
    }

    private protected void Reject(string message) => PageRequest.SetResult(ActionResponse.Failure(StatusCodes.Status400BadRequest, message));

    private protected void Answer(object answer) =>
        PageRequest.SetResult(ActionResponse.Success(JsonSerializer.SerializeToElement(answer, answer.GetType(), DocumentJson.Options)));

    private protected void AnswerSave(SyncAnswer? answer, string? rejection, string type)
    {
        if (rejection is not null)
        {
            PageRequest.SetResult(ActionResponse.Failure(StatusCodes.Status422UnprocessableEntity, rejection));
            return;
        }

        Answer(answer ?? throw new InvalidOperationException($"{type}.OnSave must call ApplyTo, ApplyToAsync or Reject on the changes it receives."));
    }

    private protected static string ToJson(object value) => JsonSerializer.Serialize(value, value.GetType(), DocumentJson.Options);
}
