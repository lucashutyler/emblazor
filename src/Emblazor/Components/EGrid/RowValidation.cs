using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Emblazor.Binding;

namespace Emblazor;

/// <summary>The validation of an edit that needs the object it was applied to.</summary>
internal static class RowValidation
{
    public static void Validate<TItem>(
        object item, IReadOnlyDictionary<string, object?> values, IReadOnlyDictionary<string, EColumnBase<TItem>> columns,
        IServiceProvider? services, Action<string, string> addError)
    {
        var failed = false;
        void Fail(string field, string message)
        {
            failed = true;
            addError(field, message);
        }

        // A nested field, such as Address.City, is validated against the object that holds it.
        foreach (var fields in values.Keys.GroupBy(field => field[..(field.LastIndexOf('.') + 1)]))
        {
            var prefix = fields.Key;
            var owner = OwnerOf(item, prefix);
            foreach (var field in fields)
            {
                foreach (var message in columns[field].Validate(values[field], owner, services))
                {
                    Fail(field, message);
                }
            }

            ComparisonsWithEditedFields(owner, prefix, values, services, Fail);
        }

        // As with Validator, rules about the whole object wait until its properties are right.
        if (failed)
        {
            return;
        }

        foreach (var prefix in values.Keys.Select(field => field[..(field.LastIndexOf('.') + 1)]).Append("").Distinct())
        {
            var owner = OwnerOf(item, prefix);
            var context = new ValidationContext(owner, services, items: null);
            var results = owner.GetType().GetCustomAttributes<ValidationAttribute>(inherit: true)
                .Select(rule => rule.GetValidationResult(owner, context))
                .Concat(owner is IValidatableObject validatable ? validatable.Validate(context) : []);
            foreach (var result in results)
            {
                if (result?.ErrorMessage is { } message)
                {
                    var field = result.MemberNames.Select(member => prefix + member).FirstOrDefault(values.ContainsKey);
                    addError(field ?? "", message);
                }
            }
        }
    }

    // [Compare] sits on one property; editing the other one can break it too.
    private static void ComparisonsWithEditedFields(
        object owner, string prefix, IReadOnlyDictionary<string, object?> values, IServiceProvider? services, Action<string, string> addError)
    {
        foreach (var property in owner.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (values.ContainsKey(prefix + property.Name)
                || property.GetCustomAttribute<CompareAttribute>() is not { } compare
                || !values.ContainsKey(prefix + compare.OtherProperty))
            {
                continue;
            }

            var context = new ValidationContext(owner, services, items: null)
            {
                MemberName = property.Name,
                DisplayName = FieldMetadata.For(property).Label,
            };
            if (compare.GetValidationResult(property.GetValue(owner), context)?.ErrorMessage is { } message)
            {
                addError(prefix + compare.OtherProperty, message);
            }
        }
    }

    // The path is built from the consumer's own field expression, never from a request.
    private static object OwnerOf(object item, string prefix) => prefix
        .Split('.', StringSplitOptions.RemoveEmptyEntries)
        .Aggregate(item, (owner, name) => owner.GetType().GetProperty(name)!.GetValue(owner)!);
}
