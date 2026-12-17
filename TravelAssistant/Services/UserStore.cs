using System.IO;
using System.Text.Json;
using TravelAssistant.Models;

namespace TravelAssistant.Services;

public sealed class UserStore
{
    private readonly string filePath;
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public UserStore(string? filePath = null)
    {
        this.filePath = filePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "TravelAssistant", "users.json");
    }

    public async Task<List<User>> LoadAsync()
    {
        if (!File.Exists(filePath))
            return [];

        await using var stream = File.OpenRead(filePath);
        var users = await JsonSerializer.DeserializeAsync<List<User>>(stream)
            ?? throw new InvalidDataException("Naudotojų failas neturi tinkamo sąrašo.");
        if (users.Any(user => user is null || user.Id == Guid.Empty ||
                string.IsNullOrWhiteSpace(user.Username) || !Enum.IsDefined(user.Role) ||
                user.Password is null || user.Password.Salt is null || user.Password.Hash is null) ||
            users.Select(user => user.Username).Distinct(StringComparer.OrdinalIgnoreCase).Count() != users.Count ||
            users.Select(user => user.Id).Distinct().Count() != users.Count)
            throw new InvalidDataException("Naudotojų failo duomenys netinkami.");
        return users;
    }

    public async Task AddAsync(User user)
    {
        await UpdateAsync(users =>
        {
            if (users.Any(existing => string.Equals(existing.Username, user.Username, StringComparison.OrdinalIgnoreCase)))
                throw new ArgumentException("Toks naudotojo vardas jau užregistruotas.");
            users.Add(user);
        });
    }

    internal async Task UpdateAsync(Action<List<User>> update)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(filePath))!);
        // Užraktas apima skaitymą ir įrašymą: dvi programos negali kartu registruoti to paties vardo.
        await using var fileLock = new FileStream(filePath + ".lock", FileMode.OpenOrCreate,
            FileAccess.ReadWrite, FileShare.None);
        var users = await LoadAsync();
        // Teisių patikra ir pakeitimas vyksta su tuo pačiu failo užraktu.
        update(users);

        string temporaryPath = filePath + ".tmp";
        try
        {
            await using (var stream = new FileStream(temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                await JsonSerializer.SerializeAsync(stream, users, JsonOptions);
                await stream.FlushAsync();
            }
            // Pakeičiame tik baigtą failą; sugadinto pradinio failo automatiškai neištriname.
            File.Move(temporaryPath, filePath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }
}
