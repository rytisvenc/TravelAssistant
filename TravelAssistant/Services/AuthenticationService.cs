using System.Text.RegularExpressions;
using TravelAssistant.Models;
using TravelAssistant.Security;

namespace TravelAssistant.Services;

public sealed class AuthenticationService(UserStore store)
{
    public UserSession? CurrentUser { get; private set; }
    public bool CanSetupAdministrator { get; private set; }
    public event EventHandler? SessionChanged;

    public async Task RegisterAsync(string username, string password, string confirmation)
    {
        username = ValidateUsername(username);
        ValidatePassword(password);
        if (password != confirmation)
            throw new ArgumentException("Slaptažodžiai nesutampa.");

        // PBKDF2 skaičiavimą atliekame atskirai nuo WPF sąsajos gijos.
        var hash = await Task.Run(() => PasswordHasher.Hash(password));
        await store.AddAsync(new User(Guid.NewGuid(), username, UserRole.User, hash));
    }

    public async Task LoginAsync(string username, string password)
    {
        Logout();
        username = ValidateUsername(username);
        ValidatePassword(password);
        var users = await store.LoadAsync();
        var user = users.SingleOrDefault(candidate =>
            string.Equals(candidate.Username, username, StringComparison.OrdinalIgnoreCase));
        if (user is null || !await Task.Run(() => PasswordHasher.Verify(password, user.Password)))
            throw new ArgumentException("Neteisingas naudotojo vardas arba slaptažodis.");
        CurrentUser = new UserSession(user.Id, user.Username, user.Role);
        CanSetupAdministrator = !users.Any(candidate => candidate.Role == UserRole.Admin);
        SessionChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Logout()
    {
        CurrentUser = null;
        CanSetupAdministrator = false;
        SessionChanged?.Invoke(this, EventArgs.Empty);
    }

    public async Task RefreshSessionAsync() => UpdateSession(await store.LoadAsync());

    private void UpdateSession(List<User> users)
    {
        var user = users.SingleOrDefault(candidate => candidate.Id == CurrentUser?.Id);
        CurrentUser = user is null ? null : new UserSession(user.Id, user.Username, user.Role);
        CanSetupAdministrator = user is not null && !users.Any(candidate => candidate.Role == UserRole.Admin);
        SessionChanged?.Invoke(this, EventArgs.Empty);
    }

    public async Task SetupAdministratorAsync()
    {
        await store.UpdateAsync(users =>
        {
            UpdateSession(users);
            if (CurrentUser is null)
                throw new UnauthorizedAccessException("Pirmiausia prisijunkite prie savo paskyros.");
            if (users.Any(user => user.Role == UserRole.Admin))
                throw new InvalidOperationException("Administratorius jau sukurtas. Kreipkitės į jį dėl teisių.");
            int index = users.FindIndex(user => user.Id == CurrentUser.Id);
            users[index] = users[index] with { Role = UserRole.Admin };
        });
        await RefreshSessionAsync();
    }

    public async Task<List<UserSession>> GetUsersAsync()
    {
        var users = await store.LoadAsync();
        RequireAdministrator(users);
        // Sąsajai neperduodame slaptažodžių maišų ir salt.
        return users.Select(user => new UserSession(user.Id, user.Username, user.Role))
            .OrderBy(user => user.Username).ToList();
    }

    public async Task ChangeRoleAsync(Guid userId, UserRole role)
    {
        await store.UpdateAsync(users =>
        {
            RequireAdministrator(users);
            if (!Enum.IsDefined(role))
                throw new ArgumentException("Nežinoma rolė.");
            int index = users.FindIndex(user => user.Id == userId);
            if (index < 0)
                throw new ArgumentException("Naudotojas nerastas. Atnaujinkite sąrašą.");
            if (users[index].Role == UserRole.Admin && role != UserRole.Admin &&
                users.Count(user => user.Role == UserRole.Admin) == 1)
                throw new InvalidOperationException("Negalima panaikinti paskutinio administratoriaus teisių.");
            users[index] = users[index] with { Role = role };
        });
        await RefreshSessionAsync();
    }

    private void RequireAdministrator(List<User> users)
    {
        // Tikriname dabartinius failo duomenis, nes kitas administratorius galėjo pakeisti rolę.
        UpdateSession(users);
        if (CurrentUser?.Role != UserRole.Admin)
            throw new UnauthorizedAccessException("Šį veiksmą gali atlikti tik administratorius.");
    }

    private static string ValidateUsername(string username)
    {
        username = username.Trim();
        if (!Regex.IsMatch(username, @"\A[\p{L}\p{Nd}_.-]{3,32}\z"))
            throw new ArgumentException("Vardą turi sudaryti 3–32 raidės, skaitmenys arba ženklai _ . -.");
        return username;
    }

    private static void ValidatePassword(string password)
    {
        if (password.Length is < 12 or > 128 || string.IsNullOrWhiteSpace(password))
            throw new ArgumentException("Slaptažodį turi sudaryti 12–128 simboliai; vien tarpų nepakanka.");
    }
}
