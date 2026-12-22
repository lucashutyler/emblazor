using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;

namespace Emblazor;

/// <summary>
/// Proof that a row action was offered for a row. An action request never loads rows, so it can't ask the
/// action's predicates again; a button that passed them carries the row's key, sealed by the server.
/// </summary>
internal sealed class RowActionTickets(IDataProtectionProvider protection, string grid, string? user)
{
    public string Issue(string action, string key) => Protector(action).Protect(key);

    /// <summary>The key the ticket was issued for, or null when it isn't one for this action and person.</summary>
    public string? Redeem(string action, string? ticket)
    {
        if (string.IsNullOrEmpty(ticket))
        {
            return null;
        }

        try
        {
            return Protector(action).Unprotect(ticket);
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    private IDataProtector Protector(string action) => protection.CreateProtector("Emblazor.EGrid.RowAction", grid, action, user ?? "");
}
