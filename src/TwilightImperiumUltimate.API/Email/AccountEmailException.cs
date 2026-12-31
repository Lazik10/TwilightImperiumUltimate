namespace TwilightImperiumUltimate.API.Email;

/// <summary>Reports an account email failure without exposing recipient or transport details.</summary>
public sealed class AccountEmailException : Exception
{
    /// <summary>Creates a sanitized account email failure.</summary>
    public AccountEmailException()
        : base("Account email could not be sent.")
    {
    }

    /// <summary>Creates an account email failure with a custom message.</summary>
    /// <param name="message">Sanitized failure message.</param>
    public AccountEmailException(string message)
        : base(message)
    {
    }

    /// <summary>Creates an account email failure that keeps its cause.</summary>
    /// <param name="message">Sanitized failure message.</param>
    /// <param name="innerException">Underlying failure.</param>
    public AccountEmailException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
