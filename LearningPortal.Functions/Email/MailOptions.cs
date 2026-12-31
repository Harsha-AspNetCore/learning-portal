// The Mail settings section, from Section 16. In Azure, Password comes from Key Vault, as the secret Mail--Password.
public sealed class MailOptions
{
    public string Host { get; set; } = "";

    public int Port { get; set; }

    public string From { get; set; } = "";

    public string? UserName { get; set; }

    public string? Password { get; set; }
}
