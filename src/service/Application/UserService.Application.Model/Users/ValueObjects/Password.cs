namespace Itmo.HighLoad.Application.Model.Users.ValueObjects;

public readonly record struct Password
{
    public Password(string value)
    {
        if (value.Length <= 6)
        {
            throw new ArgumentException("Password must have a length of at least 7");
        }

        Value = value;
    }

    public string Value { get; }
}