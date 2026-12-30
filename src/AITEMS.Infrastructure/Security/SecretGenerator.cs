using System.Security.Cryptography;
using AITEMS.Application.Abstractions;

namespace AITEMS.Infrastructure.Security;

public class SecretGenerator : ISecretGenerator
{
    private const string Upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
    private const string Lower = "abcdefghijkmnopqrstuvwxyz";
    private const string Digits = "23456789";
    private const string Special = "!@#$%*?";

    public string NumericCode(int digits) =>
        string.Concat(Enumerable.Range(0, digits).Select(_ => RandomNumberGenerator.GetInt32(10)));

    public string Password()
    {
        const int length = 12;
        const string all = Upper + Lower + Digits + Special;

        // One of each required kind, the rest from the whole set, then shuffled.
        var chars = new char[length];
        chars[0] = Pick(Upper);
        chars[1] = Pick(Lower);
        chars[2] = Pick(Digits);
        chars[3] = Pick(Special);
        for (var i = 4; i < length; i++) chars[i] = Pick(all);
        RandomNumberGenerator.Shuffle<char>(chars);
        return new string(chars);
    }

    private static char Pick(string from) => from[RandomNumberGenerator.GetInt32(from.Length)];
}
