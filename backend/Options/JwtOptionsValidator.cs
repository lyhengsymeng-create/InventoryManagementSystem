
using Microsoft.Extensions.Options;

namespace backend.Options;

public sealed class JwtOptionsValidator
    : IValidateOptions<JwtOptions>
{
    public ValidateOptionsResult Validate(
        string? name,
        JwtOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(options.Issuer))
        {
            errors.Add("JWT Issuer is required.");
        }

        if (string.IsNullOrWhiteSpace(options.Audience))
        {
            errors.Add("JWT Audience is required.");
        }

        try
        {
            if (string.IsNullOrWhiteSpace(options.Key))
            {
                errors.Add("JWT Key is required.");
            }
            else
            {
                byte[] keyBytes =
                    Convert.FromBase64String(options.Key);

                if (keyBytes.Length != 32)
                {
                    errors.Add(
                        "JWT Key must decode to exactly 32 bytes.");
                }
            }
        }
        catch (FormatException)
        {
            errors.Add("JWT Key must be a valid Base64 string.");
        }

        if (options.ExpiresMinutes is < 1 or > 1440)
        {
            errors.Add(
                "JWT ExpiresMinutes must be between 1 and 1440.");
        }

        return errors.Count > 0
            ? ValidateOptionsResult.Fail(errors)
            : ValidateOptionsResult.Success;
    }
}
