# TravelAssistant

Universitetinis inžinerinis projektas: Windows kelionių informacijos aplikacija, naudojanti tris išorinius REST API. Naudotojas gali surasti šalį, peržiūrėti jos sostinės orus ir konvertuoti valiutas. Vietinės paskyros turi User ir Admin roles.

Kuriama tik klientinė dalis. Nuosavo backend, REST serverio ar duomenų bazės serverio nėra. Pasirinkta nesudėtinga, gynimo metu paaiškinama apimtis iki siekiamo 8 balų įvertinimo; be universiteto vertinimo rubrikos balas negarantuojamas.

## Technologijos ir reikalavimai

- Windows, JetBrains Rider ir **.NET 10 SDK** su WPF palaikymu.
- C#, WPF, XAML; tikslinė platforma `net10.0-windows`.
- HttpClient, System.Text.Json, async/await ir standartinės .NET kriptografijos priemonės.
- Aplikacijoje nėra išorinių NuGet paketų, ASP.NET Core, Docker ar Entity Framework.
- Tikriems duomenims reikia interneto ir asmeninių REST Countries bei OpenWeather raktų. Frankfurter rakto nereikia.

## Paleidimas Rider

1. Atverkite `TravelAssistant.sln`.
2. Rider .NET įrankių nustatymuose pasirinkite .NET 10 diegimą. Šiame kompiuteryje jis yra `C:\Users\Rytis\.dotnet\dotnet.exe`, SDK versija 10.0.405. Numatytasis PATH gali rodyti senesnį diegimą.
3. Atverkite **Run → Edit Configurations…**, pasirinkite **TravelAssistant** ir laukelyje **Environment variables** pridėkite:

   | Kintamasis | Reikšmė |
   |---|---|
   | `RESTCOUNTRIES_API_KEY` | Savo REST Countries paskyros raktas |
   | `OPENWEATHER_API_KEY` | Savo OpenWeather paskyros raktas |

4. Išsaugokite konfigūraciją ir paleiskite TravelAssistant. Pakeitę kintamuosius paleiskite programą iš naujo. Jei kintamuosius nustatėte Windows naudotojo aplinkoje, iš naujo paleiskite ir Rider.

Rakto neklijuokite į `.csproj`, C# ar dokumentacijos failus. Konfigūracijai su raktais neįjunkite **Store as project file**. Vietinę Rider konfigūraciją ignoruoja `.gitignore` taisyklė `.idea/`; IDE failų su paslaptimis neperduokite kartu su projektu. Aplinkos kintamieji nustatomi pagal [Rider instrukciją](https://www.jetbrains.com/help/rider/Run_Debug_Configuration.html).

Raktai gaunami iš [REST Countries](https://restcountries.com/sign-up) ir [OpenWeather](https://home.openweathermap.org/api_keys). Vietinė TravelAssistant registracija šių paskyrų nesukuria ir API raktų neišduoda.

## Paleidimas terminale

Jei .NET 10 yra PATH:

```powershell
dotnet --list-sdks
dotnet build .\TravelAssistant.sln
dotnet run --project .\TravelAssistant\TravelAssistant.csproj
```

Jei PATH rodo kitą diegimą, šiame kompiuteryje naudokite:

```powershell
& "$env:USERPROFILE\.dotnet\dotnet.exe" --list-sdks
& "$env:USERPROFILE\.dotnet\dotnet.exe" build .\TravelAssistant.sln
& "$env:USERPROFILE\.dotnet\dotnet.exe" run --project .\TravelAssistant\TravelAssistant.csproj
```

Terminalo procesas turi turėti abu API kintamuosius savo aplinkoje. Vien Rider aplikacijos paleidimo konfigūracijoje pridėti kintamieji terminalui automatiškai neperduodami. Jei paleidžiamas `.exe` neranda .NET 10 runtime, jo paleidimo aplinkoje nurodykite `DOTNET_ROOT=C:\Users\Rytis\.dotnet` arba naudokite tinkamo diegimo `dotnet run`.

## Naudojimas

1. Užsiregistruokite ir prisijunkite. Vardas: 3–32 raidės, skaitmenys arba `_ . -`. Slaptažodis: 12–128 simbolių, ne vien tarpai.
2. Skiltyje **Šalys** įveskite `Lithuania`, `Canada` arba pavadinimo dalį, pvz., `land`. Ieškoma sąraše rodomame pavadinime, nepaisant raidžių dydžio. Pasirinkite rezultatą.
3. Skiltyje **Orai** pasirinkite sostinę ir spauskite **Rodyti orus**. Rodomi matavimo vienetai, duomenų laikas UTC ir API vietovė.
4. Skiltyje **Valiutos** pasirinkite valiutas, įveskite sumą ir spauskite **Konvertuoti**. **Apkeisti valiutas** sukeičia kryptį, palikdamas tą pačią sumą. Naujam rezultatui vėl spauskite Konvertuoti.
5. Jei dar nėra administratoriaus, prisijungęs naudotojas gali paspausti **Tapti pirmuoju Admin** ir patvirtinti vietinę sąranką. Įprasta registracija visada kuria User. Admin skiltyje **Administravimas** mato paskyras ir keičia roles; paskutinio Admin teisių panaikinti negalima.
6. **Atsijungti** panaikina sesiją, išvalo asmeninius įvesties pasirinkimus ir atšaukia aktyvias užklausas.

Suma priimama su kableliu arba tašku, be tūkstančių skirtukų, nuo 0 iki 1 000 000 000 000 ir iki 6 skaitmenų po skirtuko. Skirtingų valiutų rezultatas apvalinamas iki 2 skaitmenų. Vienodoms valiutoms suma nekeičiama ir kurso užklausa nevykdoma, tačiau palaikomų valiutų sąrašas jau turi būti įkeltas.

## Projekto struktūra

```text
TravelAssistant.sln
TravelAssistant/
  Models/       – šalys, sostinės, valiutos, orai, kursai ir paskyros
  Services/     – API užklausos, talpykla, ribojimas, paskyrų saugykla ir autentifikacija
  Security/     – PBKDF2 slaptažodžių maišos
  Views/        – WPF langas ir atskiros sąsajos skiltys
  App.xaml      – paleidimas ir bendri valdiklių stiliai
Tests/          – šešios konsolinės patikrų programos be išorinių testavimo paketų
```

MainWindow sujungia skiltis ir perduoda pasirinktą šalį. Servisai gauna išorinius duomenis, modeliai juos aprašo, o Views rodo rezultatą. Naudojamas paprastas WPF įvykių apdorojimas; projekte nėra MVVM karkaso ar priklausomybių konteinerio.

## Vietiniai duomenys ir saugumo ribos

Paskyros saugomos `%LOCALAPPDATA%\TravelAssistant\users.json`. Greta gali būti `.lock` ir operacijos metu `.tmp` failai. Saugykloje yra vardai, rolės ir PBKDF2 parametrai su salt bei maišomis; atvirų slaptažodžių nėra. JSON failas nėra šifruotas. Sugadintas failas automatiškai neperrašomas tuščiu sąrašu.

| Priemonė | Įgyvendinimas ir praktinė riba |
|---|---|
| HTTPS | Tik to paties sukonfigūruoto API serverio HTTPS; standartinis sertifikatų tikrinimas, automatiniai peradresavimai išjungti. |
| PasswordBox ir PBKDF2 | PBKDF2-HMAC-SHA256, 600 000 iteracijų, 16 baitų salt ir 32 baitų maiša, palyginimas pastoviu laiku. Valdiklių išvalymas negarantuoja visų slaptažodžio kopijų pašalinimo iš valdomos atminties. |
| Vietinės rolės | Admin teisės tikrinamos operacijose pagal aktualų failą. Failus ar programą kontroliuojantis asmuo gali patikras apeiti. Tai nėra serverinė autorizacija. |
| API raktai | Gaunami iš aplinkos; vietinė IDE konfigūracija gali turėti reikšmes. Klientinė programa negali visiškai paslėpti rakto nuo kompiuterio valdytojo. |
| Ribojimas ir talpykla | Veikia viename programos procese; ribojimas nėra DDoS apsauga. Talpykla laikoma atmintyje ir gali būti pasenusi iki TTL pabaigos. |
| Validacija ir klaidos | Tikrinamos įvestys, JSON ir HTTP statusai; rodomi saugūs pranešimai be rakto ir pilno užklausos URL. |

Ištrynus vietinį paskyrų failą prarandamos paskyros ir pirmojo Admin sąranka tampa prieinama iš naujo. Tokia savybė sąmoningai dokumentuota kaip vietinės apsaugos apribojimas; demonstracijai tikrų naudotojų failo trinti nereikia.

## Patikros

Patikrų projektai paleidžiami tiesiogiai; jie nėra `dotnet test` projektai ir nėra įtraukti į pagrindinį sprendimą.

```powershell
foreach ($checkProject in @('AuthenticationChecks','RestApiChecks','CountryChecks','WeatherChecks','CurrencyChecks','ApplicationChecks')) {
    & "$env:USERPROFILE\.dotnet\dotnet.exe" run --project ".\Tests\$checkProject\$checkProject.csproj"
    if ($LASTEXITCODE -ne 0) { throw "Nepavyko: $checkProject" }
}
```

8 etape praėjo 287 kontroliuojamos patikros: autentifikacijos 49, bendro REST kliento 67, šalių 45, orų 47, valiutų 59 ir bendros aplikacijos 20. Jos apima ir WPF valdiklius, atskirą laikiną naudotojų failą, talpyklą, dažnio ribojimą bei imituotą ryšio nebuvimą. Tikros naudotojų paskyros testuose nekeičiamos.

`ApplicationChecks --live` papildomai tikrina tikrą trijų API grandinę, kai terminalo aplinkoje nustatyti abu raktai:

```powershell
& "$env:USERPROFILE\.dotnet\dotnet.exe" run --project .\Tests\ApplicationChecks\ApplicationChecks.csproj -- --live
```

8 etape sėkmingos ir šios 3 papildomos tinklo patikros. Grafinis bendras scenarijus patikrintas su kontroliuojamais atsakymais, tikras tinklas – servisų lygiu. Rankinė žmogaus sąveika Rider ir skirtingi DPI nepatikrinti. Programos paleidimas bei uždarymas patikrinti automatiškai, WPF atvaizdai vizualiai peržiūrėti.

## Dažnos situacijos

| Situacija | Veiksmas |
|---|---|
| NETSDK1045 | Pasirinkti .NET 10 SDK; tikrinti ir alternatyvų diegimo kelią. |
| Trūksta API rakto | Patikrinti aktyvios Rider konfigūracijos kintamąjį ir iš naujo paleisti programą. |
| 401 / 403 | Tikrinti rakto aktyvumą, API prieigą ir paskyros būseną; vietinė User/Admin rolė šių teisių nekeičia. |
| 429 | Palaukti nurodyto laiko arba atšaukti laukimą; nesiųsti kartojamų užklausų ciklo. |
| Paieškoje nėra šalies | Naudoti rodomą pavadinimą, pvz., Lithuania; lietuviški vertimai negarantuojami. |
| Orų vietovė Užupis vietoje Vilnius | Užklausa siunčiama sostinės koordinatėms; API gali pavadinti artimiausią vietovę. |
| Nėra sostinės / valiutos duomenų | Pasirinkti kitą šalį, kitą sostinę ar palaikomą valiutą; programa trūkstamų duomenų neišgalvoja. |
| Nėra interneto | Galiojanti talpykla gali padėti; neįkeltiems duomenims rodoma ryšio klaida. Tai nėra pilnas darbo neprisijungus režimas. |

## Dokumentacija ir gynimas

- [Penkių pagrindinių klasių veikimo paaiškinimai](CLASS_EXPLANATIONS.md).
- [API versijos, užklausos ir JSON](API_REFERENCE.md).
- [REST sąvokos, klausimai ir demonstracija](DEFENSE_GUIDE.md).
- [Vietinė autentifikacija ir administravimas](AUTHENTICATION.md).
- [Bendras REST klientas ir jo ribotumai](REST_CLIENT.md).
- [Šalys](COUNTRIES.md), [orai](WEATHER.md), [valiutos](CURRENCY.md).
- [Etapų planas ir patikrų įrodymai](PROJECT_PLAN.md), [projekto taisyklės](AGENTS.md).

Perduodant projektą įtraukti sprendimą, aplikacijos ir Tests šaltinius bei dokumentaciją. Neįtraukti `.idea`, `.run` konfigūracijų su raktais, `.env`, naudotojų JSON ir sugeneruotų bin/obj katalogų. `.gitignore` saugo Git darbų eigą, tačiau pats nefiltruoja rankiniu būdu kuriamo ZIP archyvo.
