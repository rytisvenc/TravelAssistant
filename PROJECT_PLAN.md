# TravelAssistant – realizavimo planas

## Darbo tvarka

Realizuoti nedideliais, paaiškinamais etapais. Naudotojas pasirinko .NET 10, patvirtino 3 etapą ir leido realizuoti 4 etapą. 4 etapas užbaigtas; 5 etapo nepradėti be atskiro naudotojo patvirtinimo. Po kiekvieno etapo atnaujinti šį failą, pateikti paaiškinimą ir vykdyti build su tinkamu SDK; nesėkmę užfiksuoti ir pašalinti prieš tęsiant priklausomus darbus.

## 0. Esamos aplinkos patikra ir planavimas

- [x] Patikrinti projekto struktūrą ir esamus failus.
- [x] Patikrinti įdiegtus .NET SDK.
- [x] Patikrinti pradinį kompiliavimą.
- [x] Peržiūrėti oficialius trijų API dokumentacijos puslapius ir pažymėti integracijos rizikas.
- [x] Sukurti AGENTS.md ir šį kontrolinį sąrašą.
- [x] Gauti naudotojo patvirtinimą pradėti realizaciją (vėliau atskirai patvirtintas ir 2 etapas).

Patikra 2026-12-17:

- Šaknis: `C:\Users\Rytis\RiderProjects\TravelAssist`.
- Sprendimas: `TravelAssistant.sln`; projektas: `TravelAssistant/TravelAssistant.csproj`.
- Yra pradinis WPF šablonas: App.xaml, MainWindow.xaml su tuščiu Grid, jų C# failai ir AssemblyInfo.cs. Taip pat yra .idea ir sugeneruotas obj katalogas; Models, Services, Security, Views dar nesukurti.
- SDK: 8.0.301, 8.0.413 ir 9.0.320. `dotnet --version` grąžina 9.0.320; .NET 10 SDK neaptiktas.
- Esamas TargetFramework: net10.0-windows. `dotnet build .\TravelAssistant.sln --no-restore` nepavyko: NETSDK1045, SDK nepalaiko .NET 10. Konfigūracija šiuo etapu nepakeista.
- Git repozitorija šiame kataloge neaptikta (`git status` praneša, kad tai nėra Git repozitorija).

## 1. Suderinamas projekto pagrindas

- [x] Pakeisti TargetFramework į net8.0-windows pagal įdiegtą SDK; nereikia diegti naujo SDK.
- [x] Sukurti Models/, Services/, Security/, Views/; išlaikyti paprastą WPF struktūrą ir vardų sritį TravelAssistant.
- [x] Pridėti .gitignore (bin, obj, Rider vietiniai failai, slapti nustatymai); Git inicijavimas nėra būtinas šio etapo rezultatas.
- [x] Paruošti minimalų pagrindinį langą ir paprastą navigaciją, be API ar autentifikacijos realizacijos.
- [x] Patikra: build ir automatinis lango paleidimas bei navigacijos patikra; įrašyti rezultatus.
- [ ] Rankinė vizualinė peržiūra Rider aplinkoje (automatinė patikra jos neatstoja).

1 etapo rezultatai (2026-12-17):

- `TravelAssistant.csproj` skirtas `net8.0-windows`; papildomų bibliotekų nepridėta.
- MainWindow.xaml ir jo C# failas perkelti į Views/, vardų sritis – TravelAssistant.Views. App.xaml StartupUri pakeistas į Views/MainWindow.xaml.
- Lange yra lietuviškas aprašymas ir trys TabControl skiltys: Šalys, Orai, Valiutos. TabControl perjungia turinį be papildomos navigacijos klasės ar įvykių apdorojimo kodo. Rodomi tik būsimo funkcionalumo paaiškinimai.
- Models/, Services/ ir Security/ kol kas yra tik .gitkeep failai, kad tušti katalogai išliktų versijų valdyme.
- `.gitignore` apima kompiliavimo rezultatus, vietinius IDE failus ir numatytus slaptų nustatymų bei naudotojų failus. Git repozitorija neinicijuota.
- `dotnet build .\TravelAssistant.sln` sėkmingas: 0 klaidų, 0 įspėjimų.
- Sukompiliuota programa paleista ir patikrinta Windows UI Automation priemonėmis: rastas TravelAssistant langas, sėkmingai pasirinktos visos trys skiltys, langas uždarytas, proceso išėjimo kodas 0. Patikros scenarijus vykdytas iš terminalo, testavimo bibliotekų į projektą nepridėta.
- Rankinė vizualinė patikra neatlikta. Peržiūrai Rider paleisti TravelAssistant projektą ir įvertinti teksto išdėstymą bei lango dydžio keitimą.
- Tai istoriniai 1 etapo rezultatai. Vėliau naudotojas patvirtino 1 etapą ir pasirinko .NET 10; net8.0-windows pakeistas į net10.0-windows.

## 2. Vietinė registracija ir prisijungimas

- [x] Sukurti User ir UserRole modelius bei vietinę JSON saugyklą LocalApplicationData/TravelAssistant.
- [x] Realizuoti PBKDF2 su individualiu salt, parametrų saugojimu ir saugiu maišų palyginimu.
- [x] Sukurti registracijos ir prisijungimo Views su PasswordBox bei įvesties validacija.
- [x] Įgyvendinti vardo unikalumą, prisijungimo sesiją, atsijungimą, suprantamą neteisingo prisijungimo pranešimą.
- [x] Patikra: teisingas / neteisingas slaptažodis, pasikartojantis vardas, tušti laukai, skirtingi salt vienodiems slaptažodžiams, išsaugojimas ir prisijungimas po perkrovimo; build.

2 etapo rezultatai (2026-12-17):

- Rastas atskiras .NET diegimas: `C:\Users\Rytis\.dotnet\dotnet.exe`, SDK 10.0.405, WindowsDesktop runtime 10.0.16. Projektas jau buvo naudotojo pakeistas į net10.0-windows; ši reikšmė išlaikyta. Ankstesnė prielaida apie .NET 10 nebuvimą galiojo tik PATH rastam diegimui.
- Modeliai: User, UserRole, PasswordHash ir UserSession. Sesijoje nelaikoma slaptažodžio maiša.
- UserStore asinchroniškai skaito / rašo `%LOCALAPPDATA%\TravelAssistant\users.json`. Registracijos metu failo užraktas apima skaitymą ir įrašymą; duomenys pirmiausia rašomi į laikiną failą. Sugadintas failas neperrašomas tuščiu sąrašu.
- PasswordHasher naudoja PBKDF2-HMAC-SHA256: 600 000 iteracijų, 16 baitų atsitiktinį salt, 32 baitų maišą; parametrai ir versija saugomi JSON, palyginimas atliekamas FixedTimeEquals. Parametrų pagrindimas ir apribojimai – AUTHENTICATION.md.
- AuthenticationService validuoja įvestį, tikrina vardo unikalumą be raidžių dydžio skirtumo, registruoja tik User, prisijungus kuria atminties sesiją, atsijungus ją išvalo. PBKDF2 atliekamas per Task.Run, ne WPF sąsajos gijoje.
- AuthenticationView turi prisijungimo ir registracijos skiltis, PasswordBox laukus bei klaidų / laukimo būseną. Slaptažodžių laukai po operacijos išvalomi. Kelionių skiltys rodomos prisijungus, atsijungus grįžtama į autentifikaciją.
- Kompiliavimas su .NET 10 sėkmingas: 0 klaidų, 0 įspėjimų. Komanda: `& "$env:USERPROFILE\.dotnet\dotnet.exe" build .\TravelAssistant.sln`.
- `Tests/AuthenticationChecks` – atskira konsolinė patikrų programa be papildomų bibliotekų. Visos 28 patikros sėkmingos. Duomenys kuriami tik unikaliame laikiname kataloge ir išvalomi; tikra naudotojo saugykla nenaudojama. Prisijungimas po perkrovimo modeliuojamas sukuriant naujus saugyklos ir autentifikacijos objektus.
- Windows UI Automation patikra: .NET 10 programa paleista, perjungtos prisijungimo / registracijos skiltys, patikrinti registracijos PasswordBox laukai ir kelionių skilčių nebuvimas prieš prisijungimą; langas uždarytas su kodu 0. Visas registracijos ir prisijungimo scenarijus patikrintas paslaugų lygiu, tačiau pilnas scenarijus suvedant duomenis grafinėje sąsajoje ir rankinė vizualinė peržiūra dar neatlikti.
- Administratoriaus kūrimas, rolių keitimas ir administravimo operacijų autorizacija nepradėti – tai 3 etapas. Kadangi 2 etape jau galima sukurti User, 3 etapo sąranka turės numatyti ir saugyklą su naudotojais, kurioje dar nėra Admin.

## 3. Admin ir User prieigos valdymas

- [x] User suteikti kelionių skilčių prieigą, Admin papildomai – vietinių naudotojų sąrašą ir rolių keitimą. Tikros kelionių funkcijos lieka 5–7 etapams.
- [x] Numatyti pirmojo Admin sąranką po registracijos ir prisijungimo, kai nėra Admin; palaikyti ir 2 etape jau sukurtas User paskyras. Įprasta registracija kuria tik User. Dokumentuoti saugyklos ištrynimo ribotumą.
- [x] Rolių patikras įdėti ir į administravimo operacijas; neleisti pašalinti paskutinio Admin teisių, atnaujinti aktyvios sesijos teises po pakeitimų.
- [x] Patikra: User negali vykdyti administravimo operacijų, Admin gali, atsijungimas panaikina prieigą; build.

3 etapo rezultatai (2026-12-17):

- Kai saugykloje dar nėra Admin, prisijungus rodoma atskira „Tapti pirmuoju Admin“ sąranka su patvirtinimo dialogu. Registracija automatiškai Admin nesuteikia. Tai sąmoningai pritaikyta ir esamoms 2 etapo paskyroms.
- AuthenticationService tikrina teises pagal aktualų failą prieš sąrašo gavimą ir rolių keitimą. Sąsajai grąžinami tik ID, vardas ir rolė. Neprisijungęs naudotojas ir User administravimo operacijų vykdyti negali.
- UserStore.UpdateAsync užrakina skaitymą, patikrą ir įrašymą kartu: apsaugota pirmojo Admin sąranka ir paskutinio Admin taisyklė. Atmetama nežinoma rolė ir neegzistuojantis naudotojas.
- AdministrationView leidžia Admin peržiūrėti vietinius naudotojus, atnaujinti sąrašą ir keisti pasirinktą rolę. Pakeitus savo rolę, sesija bei administravimo skilties matomumas atnaujinami iškart.
- Kitoje programos kopijoje pakeistos teisės perskaitomos aktyvavus langą ir prieš kiekvieną administravimo operaciją. Nuolatinio failo stebėjimo nėra; pasenusi sesija operacijai teisių nesuteikia.
- .NET 10 build sėkmingas: 0 klaidų, 0 įspėjimų. Visos 49 AuthenticationChecks patikros sėkmingos, įskaitant tiesioginį paslaugų autorizacijos tikrinimą, sesijos atnaujinimą, paskutinio Admin apsaugą ir lygiagretų teisių atsisakymą.
- Windows UI Automation patikrintas lango paleidimas ir administravimo bei kelionių skilčių nebuvimas neprisijungus; uždarymo kodas 0. Pilnas grafinis Admin scenarijus ir rankinė vizualinė peržiūra neatlikti; administravimo logika patikrinta paslaugų lygiu. Testai tikrų naudotojų duomenų nekeičia.
- AUTHENTICATION.md papildytas sąrankos, teisių ir demonstravimo paaiškinimais. 4 etapas nepradėtas.

## 4. Bendras REST užklausų vykdymas

- [x] Paruošti pakartotinai naudojamą HttpClient, HTTPS adresus, JSON apdorojimą, timeout ir CancellationToken.
- [x] Įgyvendinti paprastą atminties talpyklą su TTL ir atskirą dažnio ribojimą kiekvienam API klientui.
- [x] Paruošti pradines nuostatas: šalys 24 val., orai 10 min., kursai 1 val.; tai aplikacijos sprendimai. Pradinis intervalas 1 sek., timeout 15 sek. Tikros paskyros kvotos ir API sąlygos bus patikrintos kiekvienos integracijos etape.
- [x] Apdoroti HTTP statusus, 429 / Retry-After, ryšio, timeout ir JSON klaidas, neatskleisti rakto.
- [x] Numatyti krovimo būseną, pasikartojančių veiksmų ribojimą ir senų užklausų atšaukimą per LatestRequest; su konkrečia API sąsaja sujungti integracijos etape.
- [x] Patikra: talpyklos galiojimas ir raktai, ribojimas, timeout, 401, 404, 429 ir 5xx su kontroliuojamais atsakymais, build.

4 etapo rezultatai (2026-12-17):

- Services/RestApiClient.cs pakartotinai naudoja statinį HttpClient su SocketsHttpHandler ir 5 min. ryšių gyvavimo trukme. Automatiniai peradresavimai bei slapukai išjungti; sertifikatų tikrinimas nepakeistas. Leidžiamas tik to paties serverio HTTPS.
- GetJsonAsync naudoja System.Text.Json, bendrą antraščių ir kūno skaitymo timeout bei perduodamą CancellationToken. Naudotojo atšaukimas išlieka OperationCanceledException; timeout ir kitos klaidos perduodamos kaip ApiException su lietuvišku pranešimu, kategorija ir prireikus statusu / RetryAt.
- Vienas RestApiClient egzempliorius turi savo talpyklą ir dažnio ribojimą; būsimi servisai turi pakartotinai naudoti vieną egzempliorių kiekvienam API. SemaphoreSlim nuosekliai vykdo užklausas ir leidžia vienodoms užklausoms panaudoti jau gautą talpyklos įrašą.
- Talpyklos indeksas yra SHA256 iš URL, atsakymo tipo ir Bearer rakto. Talpykla ribojama iki 100 įrašų vienam API klientui; pasenę įrašai šalinami. No-store / no-cache atsakymai nelaikomi; max-age ir Age gali sutrumpinti aplikacijos TTL.
- 429 ir 503 Retry-After apdorojami sekundžių arba HTTP datos forma. Jei antraštės nėra, naudojamas 30 sek. laukimas. Naujos tinklo užklausos laukimo metu atmetamos vietine klaida; automatinio pakartojimo nėra. Talpyklos skaitymas tinklo kvotos nenaudoja.
- LatestRequest paruošia IsBusy, ankstesnės užklausos atšaukimą ir versijos tikrinimą, kad pasenęs atsakymas nekeistų turinio ar naujos užklausos krovimo būsenos. Matomą būseną, mygtukus ir rezultatus prie jo prijungsime kartu su API sąsaja.
- Pridėta Tests/RestApiChecks konsolinė programa be išorinių bibliotekų. Visos 67 patikros sėkmingos; naudojamas netikras HttpMessageHandler ir valdomas laikas, tikrų REST API užklausų nėra.
- Galutinis .NET 10 build sėkmingas: 0 klaidų, 0 įspėjimų. Sąsaja šiame etape nekeista; naujo grafinio scenarijaus nėra. REST_CLIENT.md paaiškina naudojimą, patikras ir ribotumus. 5 etapas nepradėtas.

## 5. REST Countries – šalies paieška ir informacija

- [ ] Dar kartą patikrinti oficialius endpointus, prieigos sąlygas ir realią JSON schemą; užfiksuoti pasirinktą versiją.
- [ ] Realizuoti Country modelį ir CountryService bei paiešką pagal pavadinimą, rezultatų pasirinkimą.
- [ ] Rodyti šalies pavadinimą, sostinę, regioną, gyventojų skaičių ir valiutų kodus; išsaugoti sostinės koordinates orams.
- [ ] Apdoroti nerastus rezultatus, kelias sostines / valiutas ir trūkstamus duomenis.
- [ ] Patikra: įprasta šalis, keli rezultatai, neteisinga įvestis ir trūkstami laukai; patikrinti tikrą API integraciją; build.

## 6. OpenWeather – sostinės orai

- [ ] Patikrinti Current Weather dokumentaciją, rakto aktyvumą ir paskyros kvotas.
- [ ] Skaityti OPENWEATHER_API_KEY aplinkos kintamąjį; trūkstant rakto rodyti konfigūravimo paaiškinimą.
- [ ] Realizuoti Weather modelį ir WeatherService: užklausa pagal sostinės koordinates, units=metric, lietuviškas aprašymas, jei palaikomas.
- [ ] Jei šalių API neteikia sostinės koordinačių, naudoti OpenWeather geokodavimą su miestu ir šalies kodu; nenaudoti šalies centro kaip sostinės.
- [ ] Rodyti temperatūrą, orų aprašymą, drėgmę ir vėjo greitį; pateikti duomenų laiką.
- [ ] Patikra: sostinės atitikimas, trūkstamas / neteisingas raktas, sostinės nebuvimas, ryšio klaida; build.

## 7. Frankfurter – valiutos konvertavimas

- [ ] Patikrinti pasirinktą API versiją ir gauti palaikomų valiutų sąrašą.
- [ ] Sukurti ExchangeRate modelį ir CurrencyService, pasirinkimus „iš“ / „į“ ir sumos lauką.
- [ ] Skaičiuoti decimal suma × kursas, rodyti kurso datą; vienodoms valiutoms grąžinti tą pačią sumą be užklausos.
- [ ] Validuoti sumą ir kultūros formatus; nepalaikomą šalies valiutą aiškiai pažymėti ir leisti pasirinkti kitą.
- [ ] Patikra: žinomas skaičiavimo pavyzdys, vienodos valiutos, neteisinga suma, nepalaikoma valiuta, kurso data; tikra API užklausa; build.

## 8. Bendra sąsaja ir galutinė patikra

- [ ] Sujungti prisijungimą, šalies paiešką, orus, konvertavimą ir administravimą į nuoseklią, paprastą sąsają.
- [ ] Suvienodinti lietuviškus tekstus, krovimo ir klaidų būsenas, laukų validaciją.
- [ ] Patikrinti visą scenarijų su visais trimis API, atšaukimą keičiant šalį, talpyklą, dažnio ribojimą ir darbą be interneto.
- [ ] Patikrinti, kad nėra atvirų slaptažodžių, tikrų API raktų ar naudotojų duomenų projekto failuose.
- [ ] Patikrinti build ir rankinį WPF paleidimą; nurodyti visas nepatikrintas dalis ir likusius ribotumus.

## 9. Dokumentacija ir gynimas

- [ ] Parengti README su paleidimu Rider, SDK, API raktų konfigūravimu ir vietinių duomenų vieta.
- [ ] Aprašyti API versijas, endpointus, parametrus, JSON pavyzdžius be raktų, HTTP statusų apdorojimą ir talpyklos / ribojimo parametrus.
- [ ] Aiškiai dokumentuoti vietinės autentifikacijos, autorizacijos, klientinio ribojimo ir klientinės API rakto apsaugos ribotumus.
- [ ] Parengti trumpus paaiškinimus: REST, client-server, statelessness, cacheability, layered system, uniform interface, HTTP metodai, URL, resursai, reprezentacijos, JSON, statusai, autentifikacija ir autorizacija.
- [ ] Paruošti demonstraciją: registracija → prisijungimas → šalis → sostinės orai → valiutos konvertavimas → Admin / User skirtumas → klaidos ir talpykla.
- [ ] Galutinis build; sutikrinti įgyvendintus reikalavimus, nevertinant jų kaip garantuoto balo be universiteto rubrikos.

## Oficialių šaltinių pradinė patikra (2026-12-17)

- REST Countries: https://restcountries.com/docs. Svetainė pristato v5, Bearer rakto autentifikaciją ir naują duomenų schemą. Neprisiimti, kad ankstesni v3.1 pavyzdžiai veikia be rakto; prieš 5 etapą patikrinti prieinamumą ir paskyros sąlygas. Jei reikia rakto, jį perduoti per aplinkos kintamąjį, kaip ir OpenWeather raktą.
- OpenWeather: https://openweathermap.org/api/current. Current Weather endpointas `https://api.openweathermap.org/data/2.5/weather` priima lat, lon, appid ir units=metric; integruota miestų paieška pažymėta pasenusia, todėl teikti pirmenybę koordinatėms.
- Frankfurter: https://frankfurter.dev/. Viešas API nereikalauja rakto; dokumentuojama v2, pvz. `https://api.frankfurter.dev/v2/rate/eur/usd`. Kursai yra referenciniai, todėl rodyti jų datą ir nežadėti realaus laiko banko keitimo kurso.
- Šiuo etapu peržiūrėta dokumentacija; tikros API užklausos, paskyrų teisės ir kvotos dar nepatikrintos. API integracijų realizavimas nepradėtas.
