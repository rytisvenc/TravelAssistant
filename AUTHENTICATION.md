# Vietinė autentifikacija – 2 etapas

## Paleidimas ir patikros

Naudojamas .NET 10. Šiame kompiuteryje SDK 10.0.405 yra atskirame kataloge. PowerShell komandos iš sprendimo šaknies:

```powershell
& "$env:USERPROFILE\.dotnet\dotnet.exe" build .\TravelAssistant.sln
& "$env:USERPROFILE\.dotnet\dotnet.exe" run --project .\TravelAssistant\TravelAssistant.csproj
& "$env:USERPROFILE\.dotnet\dotnet.exe" run --project .\Tests\AuthenticationChecks\AuthenticationChecks.csproj
```

Rider .NET CLI konfigūracijoje pasirinkti `C:\Users\Rytis\.dotnet\dotnet.exe`. Jei vykdomasis .exe neranda .NET 10 runtime, paleidimo aplinkoje nustatyti `DOTNET_ROOT=C:\Users\Rytis\.dotnet` arba naudoti aukščiau pateiktą dotnet run komandą. Sistemos PATH šiame etape nekeistas.

## Kaip veikia registracija ir prisijungimas

1. AuthenticationView priima vardą ir slaptažodį. Slaptažodžiai įvedami PasswordBox, po kiekvienos operacijos valdikliai išvalomi. Vardui leidžiamos 3–32 raidės, skaitmenys ir ženklai `_ . -`; kraštiniai vardo tarpai pašalinami. Slaptažodis turi turėti 12–128 simbolius ir negali būti vien tarpai. Slaptažodžio tarpai yra reikšmingi.
2. AuthenticationService patikrina įvestį ir slaptažodžio pakartojimą. Registruojami tik User; registracija automatiškai neprijungia.
3. PasswordHasher generuoja 16 atsitiktinių baitų salt ir išveda 32 baitų PBKDF2-HMAC-SHA256 maišą su 600 000 iteracijų. Šis iteracijų skaičius pagrįstas [OWASP Password Storage Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html) PBKDF2-HMAC-SHA256 rekomendacija (patikrinta 2026-12-17). PBKDF2 pasirinktas pagal projekto reikalavimą, realizuotas standartinėmis .NET priemonėmis.
4. UserStore saugo ID, vardą, rolę, maišos versiją, algoritmą, iteracijų skaičių, salt ir maišą. Salt ir maiša koduojami Base64; Base64 pats savaime nėra šifravimas. Atviro slaptažodžio faile nėra.
5. Prisijungiant paskyra surandama nepaisant vardo raidžių dydžio. Maiša apskaičiuojama iš įvesto slaptažodžio ir išsaugoto salt bei parametrų, palyginama CryptographicOperations.FixedTimeEquals. Neteisingam vardui ar slaptažodžiui pateikiamas bendras pranešimas, jei įvestis atitinka formato taisykles.
6. Sėkmingai prisijungus atmintyje laikoma UserSession su ID, vardu ir role. Kelionių skiltys atveriamos tik prisijungus. Atsijungiant sesija išvaloma; langą uždarius prisijungimas neišsaugomas.

PBKDF2 skaičiavimas perkeltas į Task.Run, failai skaitomi ir rašomi asinchroniškai. Operacijos metu autentifikacijos valdikliai išjungiami, kad naudotojas nepradėtų antros operacijos. PasswordBox išvalymas nepanaikina garantuotai visų slaptažodžio kopijų valdomoje atmintyje.

## Saugojimas ir ribotumai

Failas: `%LOCALAPPDATA%\TravelAssistant\users.json`. Greta gali būti `users.json.lock` (registracijos užraktas) ir operacijos metu `users.json.tmp` (laikinas įrašas). Užraktas apsaugo nuo dviejų programos kopijų vienalaikio įrašymo; užimtumas rodomas kaip saugyklos klaida. Duomenys pirmiausia įrašomi į laikiną failą ir tik tada pakeičiamas pagrindinis failas. Sugadintas JSON ar netinkama struktūra laikomi klaida, automatinis duomenų atkūrimas jų neištrina.

Vietinė autentifikacija ir autorizacija nėra lygiavertės serveriniam prieigos valdymui. Kompiuterį ar vietinius failus kontroliuojantis asmuo gali pakeisti roles, pakeisti programą ar apeiti patikras. PBKDF2 apsunkina slaptažodžio atspėjimą iš pavogto failo, bet neužtikrina failo autentiškumo. Atmintyje laikoma sesija yra vietinės programos būsena, nesusijusi su išorinių REST API stateless užklausomis.

Visos naujos paskyros yra User. Administratoriaus sąranka ir rolių valdymas realizuoti 3 etape, kaip aprašyta žemiau.

## Pirmasis administratorius ir rolės – 3 etapas

Jeigu nėra nė vieno Admin, prisijungus rodoma **Tapti pirmuoju Admin**. Paspaudus ir patvirtinus, prisijungusio naudotojo paskyra tampa Admin. Tuščioje saugykloje pirmiausia reikia įprastai užsiregistruoti ir prisijungti. Tas pats veiksmas tinka jau 2 etape sukurtoms paskyroms. Kai Admin jau yra, sąranka nebegalima, o teises suteikia esamas administratorius. Sąrankos sąlyga tikrinama paslaugoje su failo užraktu, todėl vien mygtuko iškvietimo nepakanka.

Tai vietinė pradinė sąranka: kol nėra Admin, bet kuri prisijungusi vietinė paskyra gali ją atlikti. Tai nėra nuotolinis tapatybės ar kompiuterio savininko patvirtinimas. Ištrynus saugyklą prarandamos paskyros ir sąranka tampa prieinama iš naujo; failą valdantis asmuo taip pat gali tiesiogiai pakeisti roles. Todėl šis modelis nepakeičia serverinės autorizacijos.

User mato kelionių skiltis. Admin papildomai mato **Administravimas**: naudotojų vardus, roles, sąrašo atnaujinimą ir rolės keitimą. Pasirinkite naudotoją, norimą User arba Admin rolę ir spauskite **Keisti pasirinktą rolę**. Slaptažodžių maišos ir salt sąsajai neperduodami.

Negalima panaikinti paskutinio Admin teisių. Savo Admin teisių galima atsisakyti tik esant kitam administratoriui; tada administravimo skiltis iškart paslepiama. Teisės tikrinamos AuthenticationService operacijose pagal aktualius saugyklos duomenis. Kitų programos kopijų pakeitimai sesijoje atnaujinami aktyvavus langą ir prieš administravimo operaciją; nuolatinio stebėjimo nėra. Atsijungimas sesiją ir administravimo prieigą panaikina.

Demonstracijai sukurkite dvi paskyras. Pirmąją per atskirą sąranką paverskite Admin ir jos administravimo skiltyje antrajai suteikite Admin. Tada pirmoji gali pakeisti savo rolę į User ir iškart netekti administravimo skilties. Antroji, likusi vieninteliu Admin, negalės panaikinti savo teisių. Automatinės patikros vykdo šiuos scenarijus atskirame laikiname faile.

## Rankinė demonstracija

Paleisti programą, pasirinkti Registracija, sukurti paskyrą ir prisijungti. Patikrinti, kad atsiveria trys kelionių skiltys ir matomas Atsijungti mygtukas. Atsijungti, pabandyti neteisingą slaptažodį ir pakartotinę to paties vardo registraciją. Uždaryti programą, vėl paleisti ir prisijungti prie tos pačios paskyros. Slaptažodžių į demonstracijos užrašus ar ekrano nuotraukas neįtraukti.
