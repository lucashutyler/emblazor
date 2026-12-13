using System.Linq.Expressions;
using Microsoft.AspNetCore.Components.Forms;

namespace KindlingUI;

/// <summary>
/// A valid submission of a <see cref="KForm"/>. The form's Model already holds the posted values, bound fresh
/// from this request. Add errors to reject it; they're shown next to the fields like validation errors.
/// </summary>
public sealed record FormSubmission
{
    private readonly Forms.KFormContext _context;

    internal FormSubmission(object model, Forms.KFormContext context)
    {
        Model = model;
        _context = context;
    }

    /// <summary>The form's Model, the same object the page passed in.</summary>
    public object Model { get; }

    public bool HasErrors => _context.HasErrors;

    /// <summary>Adds an error for the whole form, shown above the fields.</summary>
    public void AddError(string message) => _context.AddError(new FieldIdentifier(Model, ""), message);

    /// <summary>Adds an error for one field, e.g. <c>AddError(() => Input.Email, "That address is taken.")</c>.</summary>
    public void AddError<TValue>(Expression<Func<TValue>> field, string message) =>
        _context.AddError(FieldIdentifier.Create(field), message);
}
