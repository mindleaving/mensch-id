using System;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;

namespace Mensch.Id.API.Helpers;

public static class HashingHelpers
{
    public static async Task<string> ComputeSha512Hex(Stream stream)
    {
        var hash = await SHA512.HashDataAsync(stream);
        return Convert.ToHexStringLower(hash);
    }

    public static bool IsSameSha512(
        string expectedHex,
        string actualHex)
    {
        if (string.IsNullOrEmpty(expectedHex) || string.IsNullOrEmpty(actualHex))
            return false;
        byte[] expectedHash;
        byte[] actualHash;
        try
        {
            expectedHash = Convert.FromHexString(expectedHex);
            actualHash = Convert.FromHexString(actualHex);
        }
        catch (FormatException)
        {
            return false;
        }
        return CryptographicOperations.FixedTimeEquals(expectedHash, actualHash);
    }
}
