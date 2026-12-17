# TravelAssistant – realizavimo planas

## Papildomas klasių paaiškinimas

- [x] Pagal naudotojo prašymą parengti CLASS_EXPLANATIONS.md su RestApiClient, PasswordHasher, AuthenticationService, CountryService ir WeatherService veikimo paaiškinimais lietuviškai.
- [x] Aprašyti klasių paskirtį, laukus, metodų žingsnius, bendradarbiavimą, klaidas, saugumo ribas ir trumpus atsakymus gynimui; sutikrinti su dabartiniu kodu.
- [x] Pridėti nuorodą README.md, patikrinti dokumento vietines nuorodas ir kompiliavimą: neveikiančių nuorodų 0, build klaidų 0 ir įspėjimų 0. Aplikacijos bei testų kodas nekeistas, nauji testai nekurti.

## Git repozitorijos sutvarkymas po realizavimo

- [x] Patikrinti pagrindinės ir vidinės repozitorijų būseną, sekamus failus, ignoravimą bei origin/master turinį.
- [x] Pašalinti įdėtos repozitorijos ribą iš aplikacijos katalogo, išsaugant jos Git metaduomenis atsarginėje kopijoje už projekto ribų.
- [x] Papildyti .gitignore taisykles .run/, users.json.tmp ir users.json.lock; bin/, obj/, .idea/, .env ir users.json jau buvo ignoruojami.
- [x] Sutikrinti aplikacijos šaltinius su vidinės repozitorijos HEAD – funkcionalumas nekeistas. Patikrinti .NET 10 build: 0 klaidų, 0 įspėjimų.

Priežastis: pagrindinė repozitorija (siunčiama į GitHub) sekė dokumentaciją, Tests/ ir sprendimą, bet TravelAssistant/ joje buvo visiškai nesekamas. Tame kataloge buvo atskiras .git su savo istorija ir be nuotolinio origin; tik jis sekė aplikacijos kodą. Pagrindinės .gitignore taisyklės šaltinių neslėpė. Vidinė repozitorija papildomai sekė bin/ ir obj/, todėl jos istorija į pagrindinę neimportuojama – įtraukiami tik dabartiniai reikalingi failai, laikantis pagrindinio .gitignore.

Vidiniai metaduomenys perkelti į unikalų TravelAssistant-inner-git-backup-* katalogą Windows laikinoje vietoje, o ne ištrinti. Pagrindinė istorija neperrašoma. Šio sutvarkymo commit apima aplikacijos šaltinius, .gitignore ir šį įrašą. Prieš commit tikrinamas indeksas dėl gitlink, ignoruojamų failų ir tikrų konfigūruotų raktų. Po push tikrinamas iš GitHub iš naujo gautas commit, jo medis ir Git archyvas; galutiniai rezultatai pateikiami užduoties atsakyme.

## Darbo tvarka

Naudotojas pasirinko .NET 10, patvirtino 8 etapą ir leido realizuoti 9 etapą. 1–9 etapų realizavimas ir dokumentacija užbaigti; žemiau išsaugoti istoriniai sprendimai, patikrų rezultatai bei apribojimai. Rankinė žmogaus peržiūra tiesiogiai Rider ir skirtingi DPI dar nepatikrinti. Tolesnius pakeitimus vykdyti pagal naujus naudotojo prašymus, po jų atnaujinti planą ir atlikti pakeitimui tinkamas patikras.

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

- [x] Dar kartą patikrinti oficialius endpointus, prieigos sąlygas ir realią JSON schemą; užfiksuoti pasirinktą versiją.
- [x] Realizuoti Country modelį ir CountryService bei paiešką pagal pavadinimą, rezultatų pasirinkimą.
- [x] Rodyti šalies pavadinimą, sostinę, regioną, gyventojų skaičių ir valiutų kodus; išsaugoti sostinės koordinates orams.
- [x] Apdoroti nerastus rezultatus, kelias sostines / valiutas ir trūkstamus duomenis.
- [x] Patikra: įprasta šalis, keli rezultatai, neteisinga įvestis ir trūkstami laukai; tikro API demonstracinis atsakymas per C# klientą; build.
- [ ] Papildoma naudotojo patikra: nustatyti asmeninį RESTCOUNTRIES_API_KEY ir patikrinti tikrą paiešką pagal kelis pavadinimus (rakto šiame procese nėra).

5 etapo rezultatai (2026-12-17):

- Oficialūs šaltiniai: https://restcountries.com/docs ir https://restcountries.com/docs/countries. Tiesioginė v3.1 patikra grąžino HTTP 200 su success:false ir version_deprecated klaida; pasirinkta v5, be automatinio grįžimo prie senos versijos.
- Naudojamas GET https://api.restcountries.com/countries/v5/name su koduotu q, limit=100, offset=0 ir response_fields=names,codes,capitals,region,population,currencies. Raktas skaitomas iš RESTCOUNTRIES_API_KEY ir siunčiamas Bearer antrašte. Jo nėra kode, JSON failuose ar URL.
- Pagal dokumentaciją pavadinimų grupė ieško common, official, alternates ir native laukuose; vertimai į šią grupę neįtraukti. Sąsajoje pateikiami Lithuania, Canada ir land pavyzdžiai, lietuviški pavadinimai nežadami.
- CountryService naudoja vieną RestApiClient su 24 val. TTL ir 1 sek. intervalu. Oficialioje dokumentacijoje nurodyta 20 užklausų per 10 sek. riba ir Free plano 1000 užklausų per mėnesį; mėnesinės kvotos klientas neskaičiuoja. 24 val. TTL telpa dokumentuotame iki 3 dienų talpyklos lange.
- Country, Capital, Coordinates ir Currency modeliai saugo šalies informaciją, visas pateiktas sostines ir valiutas. Koordinatės imamos tik iš sostinės, ne iš šalies centro. Trūkstami neprivalomi laukai rodomi aiškiai; daugiau nei 100 rezultatų atveju prašoma patikslinti paiešką.
- CountriesView pridėta į Šalys skiltį. Veikia Ieškoti / Enter, rezultatų pasirinkimas, krovimo būsena, Atšaukti, įvesties keitimo atšaukimas ir pasenusio atsakymo ignoravimas. Atsijungiant išvaloma paieška bei pasirinkta šalis. Perjungus skiltį aktyvi paieška atšaukiama, užbaigtas pasirinkimas išlaikomas.
- RestApiClient papildytas pasirinktine validate funkcija prieš įrašymą į talpyklą. CountryService atmeta HTTP 200 klaidos apvalkalus ir netinkamą šalies tapatybę; klaidų pranešimai neperduodami tiesiai iš API.
- Sėkmingos 39 CountryChecks patikros, įskaitant WPF valdiklių scenarijų su netikru atsakymu. Taip pat sėkmingai perleistos 67 bendro REST kliento ir 49 autentifikacijos patikros. Naudotojų failai testuose nekeičiami.
- Tikras HTTPS bandymas per CountryService atliktas su tiekėjo oficialiai dokumentuotu viešu demonstraciniu raktu: grąžintas Canada / Ottawa pavyzdys, IsDemo=true. API demonstracija neatitinka q; programoje rodoma aiški pastaba. Automatinė saugos peržiūra pirmą bandymą atmetė kaip nepatvirtintą kredencialą; po dokumentuoto viešo naudojimo patikros pakartotinė užklausa leista. Nieko nebeliko užblokuota, išskyrus pilnos paieškos patikrą be asmeninio rakto.
- Galutinis .NET 10 build: 0 klaidų, 0 įspėjimų. Rankinė vizualinė peržiūra ir tikro rakto paieškos scenarijus dar neatlikti. Konfigūravimas ir paaiškinimai pateikti COUNTRIES.md. 6 etapas nepradėtas.

## 6. OpenWeather – sostinės orai

- [x] Patikrinti Current Weather, Geocoding ir viešo plano kvotų dokumentaciją.
- [x] Patikrinti tikro naudotojo OpenWeather rakto aktyvumą: vėlesniu naudotojo prašymu raktas perskaitytas iš vietinės Rider paleidimo konfigūracijos ir atlikta viena HTTPS užklausa Vilniaus koordinatėms; HTTP 200, API vietovė Užupis. Rakto reikšmė nerodyta ir nekeista.
- [ ] Patikrinti konkrečios OpenWeather paskyros kvotas; patikrinti tik viešai dokumentuojami limitai.
- [x] Skaityti OPENWEATHER_API_KEY aplinkos kintamąjį; trūkstant rakto rodyti konfigūravimo paaiškinimą.
- [x] Realizuoti Weather modelį ir WeatherService: užklausa pagal sostinės koordinates, units=metric, lang=lt.
- [x] Jei šalių API neteikia sostinės koordinačių, naudoti OpenWeather geokodavimą su miestu ir šalies kodu; nenaudoti šalies centro kaip sostinės.
- [x] Rodyti temperatūrą, orų aprašymą, drėgmę ir vėjo greitį; pateikti duomenų laiką.
- [x] Patikra su kontroliuojamais atsakymais: sostinės atitikimas, trūkstamas / neteisingas raktas, sostinės nebuvimas, ryšio klaida; build.

6 etapo rezultatai (2026-12-17):

- Oficialiai peržiūrėti https://openweathermap.org/api/current, https://openweathermap.org/api/geocoding-api ir https://openweathermap.org/price. Naudojami Current Weather 2.5 ir Direct Geocoding 1.0; One Call ir mokami planai neprijungti.
- WeatherService skaito tik OPENWEATHER_API_KEY. OpenWeather dokumentuotą appid perduoda koduotu užklausos parametru per HTTPS; pilnas URL ir originalios tinklo klaidos sąsajai neperduodami. Rakto kode ir projekto nustatymuose nėra.
- Weather modelyje saugoma sostinė, API grąžinta vietovė, temperatūra °C, aprašymas, drėgmė %, vėjas m/s ir Unix laikas, paverstas UTC. Netinkami ar nepilni duomenys atmetami prieš talpyklą. API gali pateikti artimiausios vietovės pavadinimą, todėl jis rodomas atskirai nuo pasirinktos sostinės.
- Užklausa siunčiama pagal pasirinktos sostinės koordinates su units=metric ir lang=lt. Jei koordinačių nėra, geokoduojamas miestas ir šalies kodas; atmetami kitos šalies bei nevienareikšmiai rezultatai. Geokodavimo ir orų užklausos naudoja tą patį RestApiClient ir jo bendrą ribojimą.
- RestApiClient pridėtas pasirenkamas waitForRateLimit: prieš dar nesiųstą užklausą leidžia asinchroniškai palaukti intervalo / Retry-After pabaigos. Laukimas atšaukiamas naudotojo token; HTTP automatiškai nekartojamas. Numatytasis ankstesnių klientų elgesys nepasikeitė.
- WeatherView prijungta prie MainWindow Orai skilties. CountriesView praneša apie pasirinktą ar išvalytą šalį. Galima pasirinkti vieną iš kelių sostinių ir spausti Rodyti orus. Užklausos automatiškai vien nuo skilties atvėrimo nesiunčiamos.
- Veikia krovimo būsena, Atšaukti, pasenusio atsakymo ignoravimas, išvalymas pakeitus šalį / sostinę ar atsijungus. Perjungus skiltį aktyvi užklausa atšaukiama, užbaigtas orų rezultatas išlaikomas. Be sostinės duomenų užklausa negalima ir pateikiamas paaiškinimas.
- Orų talpykla – 10 min., pradinis intervalas – 1 sek., timeout – 15 sek. Viešame Current Weather plane dokumentuojama 60 užklausų/min. ir 1 000 000/mėn.; faktinė naudotojo paskyra nepatikrinta, mėnesinės kvotos programa neskaičiuoja.
- .NET 10 build sėkmingas: 0 klaidų, 0 įspėjimų. Praėjo 45 WeatherChecks, 39 CountryChecks, 67 RestApiChecks ir 49 AuthenticationChecks patikros. Orų WPF scenarijus patikrintas testiniu nematomu langu, įskaitant pasirinkimą, rodmenis, atšaukimą ir sostinės nebuvimą. Testai tikrų naudotojų duomenų nekeičia.
- Tikra OpenWeather užklausa ir rakto aktyvumas nepatikrinti, nes OPENWEATHER_API_KEY nenustatytas. Paruošta pasirinktinė WeatherChecks --live patikra naudotojo sukonfigūruotam raktui. Rankinė vizualinė peržiūra neatlikta. Konfigūravimas ir veikimas aprašyti WEATHER.md. 7 etapas nepradėtas.

## 7. Frankfurter – valiutos konvertavimas

Paieškos elgesio patikslinimas prieš 7 etapą (2026-12-17):

- Naudotojas pastebėjo, kad „land“ pateikia šalis be šios dalies rodomame pavadinime. Ankstesnis /name endpointas ieškojo ir oficialiuose, vietiniuose bei alternatyviuose pavadinimuose. Pagal aktualią dokumentaciją pakeista į /names.common?q=... – ieškoma tik rodomame pavadinime pagal dalį, nepaisant raidžių dydžio.
- Atnaujintas sąsajos paaiškinimas ir COUNTRIES.md. Ankstesnis endpointo aprašymas 5 etapo rezultatuose yra istorinis; dabartinė realizacija naudoja names.common. Naujas URL taip pat nebesinaudoja ankstesnės platesnės paieškos talpyklos įrašais.
- Build sėkmingas: 0 klaidų, 0 įspėjimų. Praėjo 45 CountryChecks patikros. Patikrinta užklausos paskirtis ir testinis Finland / Iceland / Poland / Thailand atsakymas. Tikra užklausa su naudotojo raktu neperleista. 7 etapas nepradėtas.

Prieš 7 etapą atliktas paieškos klaidos taisymas (2026-12-17):

- Naudotojas pranešė apie bendrą netinkamų duomenų klaidą ieškant „land“. Aptiktas viso sąrašo atmetimas, jei bent vienas rezultatas neturi tinkamo alpha_2 kodo. Tikras naudotojo API atsakymas neprieinamas, nes raktas nėra šio proceso ar Windows naudotojo aplinkoje, todėl konkretaus API įrašo priežastis nepatvirtinta.
- Country.Code padarytas nullable, nežinomas ar netinkamas kodas nebeatmeta visos paieškos, sąsajoje rodomas „Duomenų nėra“. Tinkami kodai normalizuojami. Klaidos pranešimai atskirti pagal API klaidos apvalkalą, trūkstamą sąrašą ir trūkstamą pavadinimą.
- Orams pakanka sostinės koordinačių net be šalies kodo; geokodavimas be kodo nevykdomas ir pateikia aiškų paaiškinimą.
- Pridėtos mišraus „land“ sąrašo ir WPF rodymo regresijos patikros. Build: 0 klaidų, 0 įspėjimų; 43 CountryChecks ir 47 WeatherChecks patikros sėkmingos. Tikras „land“ atsakymas dar nepatikrintas. 7 etapas nepradėtas.

- [x] Patikrinti pasirinktą API versiją ir gauti palaikomų valiutų sąrašą.
- [x] Sukurti ExchangeRate modelį ir CurrencyService, pasirinkimus „iš“ / „į“ ir sumos lauką.
- [x] Skaičiuoti decimal suma × kursas, rodyti kurso datą; vienodoms valiutoms grąžinti tą pačią sumą be kurso užklausos.
- [x] Validuoti sumą ir kultūros formatus; nepalaikomą šalies valiutą aiškiai pažymėti ir leisti pasirinkti kitą.
- [x] Patikra: žinomas skaičiavimo pavyzdys, vienodos valiutos, neteisinga suma, nepalaikoma valiuta, kurso data; tikra API užklausa; build.

7 etapo rezultatai (2026-12-17):

- Peržiūrėta https://frankfurter.dev/ dokumentacija ir tikri v2 atsakymai. Naudojami GET https://api.frankfurter.dev/v2/currencies ir GET https://api.frankfurter.dev/v2/rate/{base}/{quote}. Rakto nereikia, konvertavimo endpointo nėra – skaičiuojama vietoje.
- CurrencyService gauna iso_code, name ir type laukus. Sąsajai paliekamos tik type=currency valiutos su trijų raidžių kodu; kriptovaliutos ir metalai neįtraukiami. Palaikomas sąrašas turi būti įkeltas prieš konvertavimą. Sąrašas tikrinamas ir paslaugos lygiu, ne vien per ComboBox.
- ExchangeRate saugo bazinę ir tikslinę valiutas, decimal kursą ir DateOnly datą. CurrencyConversion saugo įvestą ir konvertuotą sumą. Skaičiavimas decimal, rezultatas apvalinamas iki 2 skaitmenų AwayFromZero. Vienodoms valiutoms suma grąžinama nepakeista, kursas 1, data null ir kurso užklausa nesiunčiama (valiutų sąrašas būna jau įkeltas).
- ParseAmount priima kablelį arba tašką nepriklausomai nuo kultūros, neleidžia grupavimo, mišrių skirtukų ar eksponentinio formato. Suma nuo 0 iki 1 000 000 000 000, iki 6 skaitmenų po skirtuko. Tiesioginio paslaugos kvietimo sumos ir kodai taip pat tikrinami; skaičiavimo perpildymas apdorojamas.
- CurrencyView prijungta prie Valiutos skilties. Sąrašas įkeliamas pirmą kartą ją atvėrus, galimas pakartotinis įkėlimas per mygtuką. Yra „iš“, „į“, sumos laukas, Konvertuoti, Atšaukti, krovimo būsena ir klaidų pranešimai. Rodomas rezultatas, naudotas kursas ir API kurso data, šaltinis ir referencinio kurso paaiškinimas.
- Pasirinkta šalis perduodama iš CountriesView. Automatiškai parenkama viena iš palaikomų šalies valiutų; visos nepalaikomos pažymimos. Kai nė viena nepalaikoma ar duomenų nėra, tikslinė valiuta nepasirenkama ir naudotojas gali rinktis kitą. Galima konvertuoti ir be pasirinktos šalies.
- Vienas CurrencyService naudoja bendrą RestApiClient: 1 val. talpykla sąrašui ir kursams, 1 sek. intervalas, 15 sek. tinklo timeout. Tikrinami atsakymo poros kodai, teigiamas kursas ir data prieš talpyklą. 404 / 422 pateikia neprieinamos poros paaiškinimą; 429 ir tinklo klaidas apdoroja bendras klientas.
- LatestRequest atšaukia pasenusį konvertavimą pakeitus įvestį, šalį, perjungus skiltį ar atsijungus. Atsijungiant suma ir asmeninis pasirinkimas išvalomi; viešų kursų talpykla gali išlikti atmintyje.
- Sėkmingos 59 CurrencyChecks patikros su kontroliuojamais atsakymais, įskaitant WPF scenarijų. Papildoma --live patikra sėkmingai gavo tikrą sąrašą ir EUR/USD kursą per CurrencyService: 161 atrinkta valiuta, 100 EUR = 107.10 USD, kurso data 2026-12-17 (patikros metu, ne kode įrašyta reikšmė).
- Galutinis sprendimo ir naujos patikrų programos build: 0 klaidų, 0 įspėjimų. Ankstesnės patikros taip pat sėkmingos: 47 WeatherChecks, 45 CountryChecks, 67 RestApiChecks, 49 AuthenticationChecks. Pilna 8 etapo bendra demonstracija ir rankinė vizualinė peržiūra dar neatliktos.
- Naudojimas ir apribojimai – CURRENCY.md. 8 etapas nepradėtas.

## 8. Bendra sąsaja ir galutinė patikra

Papildymas po 7 etapo pagal naudotojo prašymą (2026-12-17):

- [x] Pridėti „Apkeisti valiutas“ mygtuką: EUR → CAD tampa CAD → EUR, suma nesikeičia. Pasirinkimai atnaujinami kartu, vykstantis konvertavimas atšaukiamas, pasenęs rezultatas išvalomas. Naujam skaičiavimui spaudžiama Konvertuoti.
- [x] Atnaujinti CURRENCY.md, patikrinti kompiliavimą ir esamas valiutų patikras. Build: 0 klaidų, 0 įspėjimų; 59 CurrencyChecks patikros sėkmingos. Atskira rankinė naujo mygtuko patikra neatlikta.
- Šis papildymas atliktas prieš 8 etapą. Vėliau naudotojas atskirai patvirtino 8 etapo pradžią.

- [x] Sujungti prisijungimą, šalies paiešką, orus, konvertavimą ir administravimą į nuoseklią, paprastą sąsają.
- [x] Suvienodinti lietuviškus tekstus, krovimo ir klaidų būsenas, laukų validaciją.
- [x] Patikrinti visą scenarijų su visais trimis API, atšaukimą keičiant šalį, talpyklą, dažnio ribojimą ir darbą be interneto.
- [x] Patikrinti kodo / dokumentacijos failus dėl tikrų API raktų ir projekto katalogą dėl naudotojų JSON; žr. vietinių IDE nustatymų išimtį bei testinių duomenų paaiškinimą žemiau.
- [x] Patikrinti build, automatinį WPF vykdomosios programos paleidimą ir sugeneruotus langų atvaizdus; aiškiai atskirti nuo neatliktos rankinės peržiūros tiesiogiai Rider.

8 etapo rezultatai (2026-12-17):

- Pagrindiniame lange aiškiai rodomi prisijungęs naudotojas, rolė ir pasirinkta šalis. Šalies pasirinkimas nuosekliai perduodamas orų bei valiutų skiltims. Atsijungimas grąžina į autentifikaciją ir pradinę šalių skiltį, išvalo susijusius pasirinkimus ir atšaukia darbą.
- Suvienodinti šriftai, valdiklių aukščiai ir skirtukų tarpai; pradinis langas 980 × 740, minimalus 760 × 540. Valiutų pasirinkimai su apkeitimo mygtuku išdėstyti vienoje eilėje, kad rezultatui ir kurso datai liktų daugiau vietos. Kur reikia, turinys slenkamas.
- ApiException.DisplayMessage suvienodina saugius klaidų ir RetryAt pranešimus šalių, orų bei valiutų skiltyse. Naudotojo validacija tebevyksta ir paslaugų lygiu, kontrolės bei atšaukimo būsenos tikrinamos kartu su sąsaja.
- MainWindow papildytas konstruktoriumi, priimančiu keturis servisus; įprastas paleidimas naudoja tas pačias numatytąsias realizacijas. Tai leidžia testuoti tikrą langą su laikina paskyrų saugykla ir valdomu tinklu, be papildomo karkaso ar išorinių bibliotekų.
- Pridėta Tests/ApplicationChecks. 20 patikrų pereina per realius WPF valdiklius: registracija per PasswordBox, prisijungimas, User būsena, šalies paieška, orai, valiutų konvertavimas, apkeitimas ir atvirkštinis kursas, administravimo sąrašas ir rolės keitimas, savo Admin teisių atsisakymas bei atsijungimas. Pirmojo Admin sąrankos patvirtinimo dialogas neautomatizuotas – šiame bendrame teste sąranka iškviečiama per tą pačią paslaugą; rolių keitimas atliekamas per sąsają.
- Bendrame lange patikrinta, kad galiojanti orų talpykla veikia be interneto, naujos šalies orai ir naujos valiutų poros kursas rodo ryšio klaidą, o seni rezultatai neberodomi. Nesėkminga nauja šalies paieška išvalo susijusią orų vietą. Pakeitus šalį dar vykstant orų užklausai, pasenęs atsakymas negrįžta. Dažnio limitas, TTL ir Retry-After papildomai patikrinti RestApiChecks.
- ApplicationChecks --live papildomai sėkmingai patikrino realų duomenų kelią per tris servisus: Lithuania → Vilnius → OpenWeather (API vietovė Užupis) → Frankfurter EUR/USD. Patikros metu 100 EUR = 107.06 USD, kurso data 2026-12-17; tai rezultato pavyzdys, ne kode įrašyta reikšmė. Raktai paimti tik vykdymo metu iš esamos vietinės Rider konfigūracijos, proceso aplinka po patikros atkurta.
- Tikrų konfigūruotų raktų sutapimų kodo ir dokumentacijos failuose nerasta. Naudotojų users.json, .tmp ir .lock failų projekto kataloge nerasta. Tikros paskyros lieka LocalApplicationData. Testuose esančios frazės ir raktų pakaitalai yra tik testiniai duomenys, o laikina testų saugykla pašalinama. Aplikacijos kode žurnalų rašymo vietų nerasta.
- Tikri raktai yra naudotojo jau sukonfigūruotuose vietiniuose .idea/workspace.xml nustatymuose; visas .idea katalogas ignoruojamas per .gitignore. Tai sąmoninga vietinė IDE konfigūracija, ne programos kodas; jos su raktais nepublikuoti. Git repozitorija šioje darbo vietoje neinicijuota, todėl patikrinti esamą Git istoriją ar jau įkeltus nuotolinius failus nebuvo galimybės.
- Galutinis `dotnet build TravelAssistant.sln` su .NET 10 sėkmingas: 0 klaidų, 0 įspėjimų. Visos patikros sėkmingos: 20 ApplicationChecks (+3 tikro tinklo patikros), 59 CurrencyChecks, 47 WeatherChecks, 45 CountryChecks, 67 RestApiChecks ir 49 AuthenticationChecks – iš viso 287 kontroliuojamos patikros ir 3 papildomos tikros API patikros.
- Sukompiliuotas TravelAssistant.exe atskirai paleistas ir patikrintas Windows UI Automation: pradinėje būsenoje prieinami tik Prisijungimas ir Registracija, uždarymo kodas 0. Sugeneruoti ir vizualiai peržiūrėti WPF langų atvaizdai (prisijungimas, šalys, orai, valiutos, administravimas ir minimalus lango dydis); atvaizdai laikomi tik Windows laikiname kataloge ir nėra projekto failai.
- Apribojimai: rankinė žmogaus sąveika tiesiogiai Rider ir skirtingų Windows mastelio / DPI reikšmių patikra neatliktos. Tinklo nebuvimas imituotas per HttpMessageHandler, kompiuterio internetas neišjungtas. Tikras trijų API scenarijus patikrintas servisų lygiu, o visa grafinė eiga – su kontroliuojamais atsakymais. Konkrečių paskyrų kvotos, failų valdymo ir klientinės apsaugos ribotumai lieka tokie, kaip dokumentuota ankstesniuose etapuose.
- 9 etapas nepradėtas: README, gynimo teorija ir galutinė demonstracijos medžiaga šiame etape nerengiami.

Pakartojamos patikrų komandos iš sprendimo šaknies (naudoti įdiegtą .NET 10 dotnet.exe):

```powershell
& "$env:USERPROFILE\.dotnet\dotnet.exe" build .\TravelAssistant.sln
& "$env:USERPROFILE\.dotnet\dotnet.exe" run --project .\Tests\ApplicationChecks\ApplicationChecks.csproj
```

`--live` parinktis papildomai vykdo tikras užklausas ir reikalauja proceso aplinkoje nustatytų RESTCOUNTRIES_API_KEY ir OPENWEATHER_API_KEY. Rider programos konfigūracijos kintamieji terminalui automatiškai neperduodami. Jokio rakto į komandą ar šį planą įrašyti nereikia.

## 9. Dokumentacija ir gynimas

- [x] Parengti README su paleidimu Rider, SDK, API raktų konfigūravimu ir vietinių duomenų vieta.
- [x] Aprašyti API versijas, endpointus, parametrus, JSON pavyzdžius be raktų, HTTP statusų apdorojimą ir talpyklos / ribojimo parametrus.
- [x] Aiškiai dokumentuoti vietinės autentifikacijos, autorizacijos, klientinio ribojimo ir klientinės API rakto apsaugos ribotumus.
- [x] Parengti trumpus paaiškinimus: REST, client-server, statelessness, cacheability, layered system, uniform interface, HTTP metodai, URL, resursai, reprezentacijos, JSON, statusai, autentifikacija ir autorizacija.
- [x] Paruošti demonstraciją: registracija → prisijungimas → šalis → sostinės orai → valiutos konvertavimas → Admin / User skirtumas → klaidos ir talpykla.
- [x] Galutinis build; sutikrinti įgyvendintus reikalavimus, nevertinant jų kaip garantuoto balo be universiteto rubrikos.

9 etapo rezultatai (2026-12-17):

- README.md yra pagrindinis įėjimas į projektą: .NET 10, Rider ir terminalo paleidimas, dviejų API raktų kintamieji, vietinių duomenų vieta, naudojimas, struktūra, saugumo ribos, patikrų komandos ir dažnos situacijos. Nurodyta, kad patikrų projektai paleidžiami tiesiogiai, nėra dotnet test projektai ir nėra įtraukti į pagrindinį sprendimą.
- API_REFERENCE.md su kodu sutikrinti konkretūs trijų API endpointai ir versijos, parametrai, Bearer / appid skirtumas, iliustraciniai JSON be tikrų raktų, modelių laukų reikšmės, statusų interpretacija, TTL, intervalai, timeout bei atšaukimas. JSON pavyzdžiai aiškiai pažymėti kaip iliustracijos.
- DEFENSE_GUIDE.md parengtas trumpas pristatymas, Mermaid architektūros schema, REST apribojimai, uniform interface ir HATEOAS ribos, HTTP metodai, URL, resursai ir reprezentacijos, JSON, statusai, autentifikacija bei autorizacija. Aptartas vietinės sesijos ir išorinių API stateless užklausų skirtumas; layered system nevadinamas vien kodo katalogų atskyrimu.
- Gynimo gide yra 7–10 min. demonstracijos seka, klausimų ir atsakymų lentelė, svarbiausių klasių paaiškinimai bei reikalavimų atitikties lentelė. Saugus demonstracijos planas nereikalauja trinti tikrų paskyrų, viešinti raktų ar sukelti realų 429 srautą.
- Sutikrinant dokumentaciją pataisyti pasenę COUNTRIES.md, WEATHER.md, CURRENCY.md ir REST_CLIENT.md teiginiai apie dar neprijungtą orų funkciją, nepatikrintus raktus, ateityje skaitysimus aplinkos kintamuosius ir ankstesnius patikrų skaičius. Istoriniai etapo rezultatai šiame plane palikti su datomis.
- Teoriniai šaltiniai: Fielding REST disertacija, RFC 9110, RFC 9111, RFC 3986, RFC 5789 ir RFC 6585; API bei Rider dokumentacijos nuorodos pateiktos prie atitinkamų paaiškinimų. Aiškiai nenurodoma, kad projektas realizuoja REST serverį ar visą HATEOAS architektūrą.
- Aplikacijos ir testų C# / XAML kodas šiame etape nekeistas, todėl nauji testai nekurti ir 287 jau sėkmingos kontroliuojamos patikros be reikalo nekartotos. Tikrų trijų API scenarijaus įrodymai lieka 8 etapo rezultatuose.
- Patikrintos visos 18 vietinių Markdown nuorodų – neveikiančių nėra. Visi 6 naujų dokumentų JSON pavyzdžiai sintaksiškai patikrinti. Dokumentų turinys palygintas su konfigūruotais raktais jų nerodant – sutapimų 0. Galutinis `dotnet build TravelAssistant.sln` su .NET 10 sėkmingas: 0 klaidų, 0 įspėjimų.
- Reikalavimų atitiktis sutikrinta su kodu ir README / DEFENSE_GUIDE lentelėmis. Siekiamas balas nevertinamas kaip garantuotas, nes universiteto rubrika nepateikta. Lieka anksčiau įvardyti vietinės apsaugos, rankinės peržiūros, DPI ir paskyrų kvotų patikros ribotumai. Naujo backend ar papildomų bibliotekų nepridėta.

## Oficialių šaltinių pradinė patikra (2026-12-17)

- REST Countries: https://restcountries.com/docs. Svetainė pristato v5, Bearer rakto autentifikaciją ir naują duomenų schemą. Neprisiimti, kad ankstesni v3.1 pavyzdžiai veikia be rakto; prieš 5 etapą patikrinti prieinamumą ir paskyros sąlygas. Jei reikia rakto, jį perduoti per aplinkos kintamąjį, kaip ir OpenWeather raktą.
- OpenWeather: https://openweathermap.org/api/current. Current Weather endpointas `https://api.openweathermap.org/data/2.5/weather` priima lat, lon, appid ir units=metric; integruota miestų paieška pažymėta pasenusia, todėl teikti pirmenybę koordinatėms.
- Frankfurter: https://frankfurter.dev/. Viešas API nereikalauja rakto; dokumentuojama v2, pvz. `https://api.frankfurter.dev/v2/rate/eur/usd`. Kursai yra referenciniai, todėl rodyti jų datą ir nežadėti realaus laiko banko keitimo kurso.
- Šiuo etapu peržiūrėta dokumentacija; tikros API užklausos, paskyrų teisės ir kvotos dar nepatikrintos. API integracijų realizavimas nepradėtas.
