using System.Text.Json;
using TravelAssistant.Models;
using TravelAssistant.Security;
using TravelAssistant.Services;

// Nepriklausomos nuo WPF patikros be išorinių testavimo bibliotekų.
string directory = Path.Combine(Path.GetTempPath(), "TravelAssistantChecks-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(directory);
string filePath = Path.Combine(directory, "users.json");
const string password = "Testavimo slaptažodis 42!";
int passed = 0;

void Check(bool condition, string name)
{
    if (!condition) throw new InvalidOperationException("Nepavyko: " + name);
    passed++;
    Console.WriteLine("OK: " + name);
}

async Task Reject<T>(Func<Task> action, string name) where T : Exception
{
    try { await action(); }
    catch (T) { Check(true, name); return; }
    throw new InvalidOperationException("Tikėtasi klaidos: " + name);
}

try
{
    var store = new UserStore(filePath);
    var authentication = new AuthenticationService(store);
    Check((await store.LoadAsync()).Count == 0, "Nesamas failas reiškia tuščią saugyklą");
    await Reject<ArgumentException>(() => authentication.RegisterAsync("", password, password), "Tuščias vardas");
    await Reject<ArgumentException>(() => authentication.RegisterAsync("bad name", password, password), "Netinkami vardo simboliai");
    await Reject<ArgumentException>(() => authentication.RegisterAsync("Tester", "short", "short"), "Trumpas slaptažodis");
    await Reject<ArgumentException>(() => authentication.RegisterAsync("Tester", new string(' ', 12), new string(' ', 12)), "Vien tarpai");
    await Reject<ArgumentException>(() => authentication.RegisterAsync("Tester", new string('a', 129), new string('a', 129)), "Per ilgas slaptažodis");
    await Reject<ArgumentException>(() => authentication.RegisterAsync("Tester", password, "other"), "Nesutampantys slaptažodžiai");

    await authentication.RegisterAsync(" Tester ", password, password);
    await authentication.RegisterAsync("Kitas", password, password);
    var users = await store.LoadAsync();
    Check(users.Count == 2 && users.All(user => user.Role == UserRole.User), "Registracija kuria tik User");
    Check(authentication.CurrentUser is null, "Registracija automatiškai neprijungia");
    Check(users[0].Username == "Tester", "Pašalinami tik vardo kraštiniai tarpai");
    Check(users[0].Password.Salt != users[1].Password.Salt && users[0].Password.Hash != users[1].Password.Hash,
        "Vienodi slaptažodžiai turi skirtingus salt ir maišas");
    Check(users[0].Password.Iterations == 600_000 && users[0].Password.Version == 1 &&
          users[0].Password.Algorithm == "PBKDF2-SHA256", "Išsaugoti algoritmo parametrai");
    Check(!File.ReadAllText(filePath).Contains(password), "Faile nėra atviro slaptažodžio");
    await Reject<ArgumentException>(() => authentication.RegisterAsync("tester", password, password), "Vardų unikalumas nepaiso raidžių dydžio");

    // Nauji objektai atkuria paskyrą iš failo kaip po programos perkrovimo.
    authentication = new AuthenticationService(new UserStore(filePath));
    await authentication.LoginAsync("TESTER", password);
    Check(authentication.CurrentUser?.Username == "Tester", "Prisijungimas perskaičius failą iš naujo");
    authentication.Logout();
    Check(authentication.CurrentUser is null, "Atsijungimas išvalo sesiją");
    await Reject<ArgumentException>(() => authentication.LoginAsync("Tester", "Neteisingas slaptažodis"), "Neteisingas slaptažodis");
    Check(authentication.CurrentUser is null, "Nesėkmingas prisijungimas nesukuria sesijos");
    await Reject<ArgumentException>(() => authentication.LoginAsync("Nezinomas", password), "Nežinomas naudotojas");
    await Reject<ArgumentException>(() => authentication.LoginAsync("Tester", ""), "Tuščias slaptažodis");

    var hash = users[0].Password;
    Check(PasswordHasher.Verify(password, hash) && !PasswordHasher.Verify(password + " ", hash), "Slaptažodžio tarpai yra reikšmingi");
    await Reject<InvalidDataException>(() => Task.Run(() => PasswordHasher.Verify(password, hash with { Iterations = int.MaxValue })), "Neribotų iteracijų atmetimas");
    await Reject<InvalidDataException>(() => Task.Run(() => PasswordHasher.Verify(password, hash with { Salt = "invalid" })), "Sugadinto salt atmetimas");

    // Du atskiri saugyklos objektai negali kartu užregistruoti to paties vardo.
    var raceUser = new User(Guid.NewGuid(), "Concurrent", UserRole.User, hash);
    async Task<bool> TryAdd(UserStore target)
    {
        try { await target.AddAsync(raceUser); return true; }
        catch (Exception exception) when (exception is IOException or ArgumentException) { return false; }
    }
    var results = await Task.WhenAll(TryAdd(new UserStore(filePath)), TryAdd(new UserStore(filePath)));
    Check(results.Count(result => result) == 1 && (await store.LoadAsync()).Count(user => user.Username == "Concurrent") == 1,
        "Lygiagreti registracija nesukuria dublikatų");

    await File.WriteAllTextAsync(filePath, "{broken");
    await Reject<JsonException>(() => store.LoadAsync(), "Sugadintas JSON neužmaskuojamas");
    await Reject<JsonException>(() => authentication.RegisterAsync("Naujas", password, password), "Registracija neperrašo sugadinto failo");
    Check(await File.ReadAllTextAsync(filePath) == "{broken", "Sugadintas failas išsaugotas nepakeistas");
    await File.WriteAllTextAsync(filePath, "null");
    await Reject<InvalidDataException>(() => store.LoadAsync(), "Null duomenys neatkuria tuščios saugyklos");
    Console.WriteLine($"Sėkmingos patikros: {passed}");
}
finally
{
    // Valomi tik šios patikros sukurti failai ir konkretus unikalus katalogas.
    foreach (string suffix in new[] { "", ".lock", ".tmp" })
        File.Delete(filePath + suffix);
    Directory.Delete(directory);
}
