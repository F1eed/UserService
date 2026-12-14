namespace Itmo.HighLoad.Application.Model.Users.ValueObjects;

public readonly record struct UserId
{
    public UserId(long value)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value);

        Value = value;
    }

    public long Value { get; }
}