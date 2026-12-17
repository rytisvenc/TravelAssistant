using System.IO;
using System.Security.Cryptography;
using TravelAssistant.Models;

namespace TravelAssistant.Security;

public static class PasswordHasher
{
    private const int Iterations = 600_000;
    private const int SaltSize = 16;
    private const int HashSize = 32;

    public static PasswordHash Hash(string password)
    {
        // Kiekvienas salt generuojamas atskirai; vienodi slaptažodžiai turi skirtingas maišas.
        byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashSize);
        return new PasswordHash(1, "PBKDF2-SHA256", Iterations,
            Convert.ToBase64String(salt), Convert.ToBase64String(hash));
    }

    public static bool Verify(string password, PasswordHash stored)
    {
        // Ribojame failo parametrus, kad sugadintas failas nesukeltų neriboto skaičiavimo.
        if (stored.Version != 1 || stored.Algorithm != "PBKDF2-SHA256" ||
            stored.Iterations is < 600_000 or > 2_000_000)
            throw new InvalidDataException("Nepalaikomi slaptažodžio saugojimo parametrai.");

        byte[] salt;
        byte[] expected;
        try
        {
            salt = Convert.FromBase64String(stored.Salt);
            expected = Convert.FromBase64String(stored.Hash);
        }
        catch (FormatException exception)
        {
            throw new InvalidDataException("Sugadinti slaptažodžio duomenys.", exception);
        }

        if (salt.Length != SaltSize || expected.Length != HashSize)
            throw new InvalidDataException("Netinkamas slaptažodžio duomenų ilgis.");

        byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, stored.Iterations,
            HashAlgorithmName.SHA256, expected.Length);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}
