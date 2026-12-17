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

    await Reject<UnauthorizedAccessException>(() => authentication.SetupAdministratorAsync(), "Neprisijungęs negali vykdyti sąrankos");
    await Reject<UnauthorizedAccessException>(() => authentication.GetUsersAsync(), "Neprisijungęs nemato naudotojų");
    await authentication.LoginAsync("Tester", password);
    Check(authentication.CanSetupAdministrator, "Sąranka galima esamiems User, kai nėra Admin");
    await Reject<UnauthorizedAccessException>(() => authentication.GetUsersAsync(), "User negali skaityti administravimo sąrašo");
    await Reject<UnauthorizedAccessException>(() => authentication.ChangeRoleAsync(users[1].Id, UserRole.Admin), "User negali keisti rolių tiesiogiai per paslaugą");
    await authentication.SetupAdministratorAsync();
    Check(authentication.CurrentUser?.Role == UserRole.Admin && !authentication.CanSetupAdministrator,
        "Pirmojo Admin sąranka išsaugota ir sesija atnaujinta");
    Check((await authentication.GetUsersAsync()).Count == 2, "Admin mato naudotojų sąrašą");
    await Reject<InvalidOperationException>(() => authentication.SetupAdministratorAsync(), "Pakartotinė sąranka uždrausta");
    await Reject<InvalidOperationException>(() => authentication.ChangeRoleAsync(users[0].Id, UserRole.User), "Paskutinis Admin negali atsisakyti teisių");
    await Reject<ArgumentException>(() => authentication.ChangeRoleAsync(Guid.NewGuid(), UserRole.Admin), "Neegzistuojantis rolės gavėjas");
    await Reject<ArgumentException>(() => authentication.ChangeRoleAsync(users[1].Id, (UserRole)99), "Nežinoma rolė atmetama");

    var secondSession = new AuthenticationService(new UserStore(filePath));
    await secondSession.LoginAsync("Kitas", password);
    Check(!secondSession.CanSetupAdministrator, "Kitas User negali siūlytis pirmuoju Admin");
    await Reject<InvalidOperationException>(() => secondSession.SetupAdministratorAsync(), "Sąranka draudžiama net kviečiant tiesiogiai");
    await authentication.ChangeRoleAsync(users[1].Id, UserRole.Admin);
    await secondSession.RefreshSessionAsync();
    Check(secondSession.CurrentUser?.Role == UserRole.Admin, "Kita sesija perima suteiktą Admin rolę");
    await authentication.ChangeRoleAsync(users[0].Id, UserRole.User);
    Check(authentication.CurrentUser?.Role == UserRole.User, "Pakeitus savo rolę sesija iškart atnaujinama");
    await Reject<UnauthorizedAccessException>(() => authentication.GetUsersAsync(), "Savo teisių atsisakęs Admin netenka prieigos");
    await secondSession.ChangeRoleAsync(users[0].Id, UserRole.Admin);
    await authentication.RefreshSessionAsync();
    await secondSession.ChangeRoleAsync(users[0].Id, UserRole.User);
    // Pirma sesija dar turi seną Admin reikšmę atmintyje; operacija privalo tikrinti failą.
    await Reject<UnauthorizedAccessException>(() => authentication.ChangeRoleAsync(users[1].Id, UserRole.User), "Pasenusi Admin sesija nesuteikia teisių");
    Check(authentication.CurrentUser?.Role == UserRole.User, "Atšauktos teisės atnaujintos atmetant operaciją");
    await secondSession.ChangeRoleAsync(users[0].Id, UserRole.Admin);
    await authentication.RefreshSessionAsync();
    var demotions = await Task.WhenAll(TryDemote(authentication, users[0].Id), TryDemote(secondSession, users[1].Id));
    Check(demotions.Count(success => success) == 1 && (await store.LoadAsync()).Count(user => user.Role == UserRole.Admin) == 1,
        "Lygiagretus rolių keitimas išsaugo paskutinį Admin");
    secondSession.Logout();
    await Reject<UnauthorizedAccessException>(() => secondSession.GetUsersAsync(), "Atsijungimas panaikina administravimo prieigą");
    await authentication.RegisterAsync("Regular", password, password);
    Check((await store.LoadAsync()).Single(user => user.Username == "Regular").Role == UserRole.User,
        "Registracija po sąrankos tebekuria tik User");

    async Task<bool> TryDemote(AuthenticationService service, Guid id)
    {
        try { await service.ChangeRoleAsync(id, UserRole.User); return true; }
        catch (Exception exception) when (exception is IOException or InvalidOperationException or UnauthorizedAccessException) { return false; }
    }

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
