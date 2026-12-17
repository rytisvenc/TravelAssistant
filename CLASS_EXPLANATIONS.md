# Penkių pagrindinių TravelAssistant klasių paaiškinimai

Šis failas skirtas suprasti esamą kodą ir pasiruošti gynimui. Aprašymas sutikrintas su dabartiniais projekto failais; programos funkcionalumo jis nekeičia. Klasių ir metodų pavadinimai palikti angliški, paaiškinimai pateikti lietuviškai.

## Kaip klasės susijusios

| Klasė | Pagrindinė atsakomybė |
|---|---|
| RestApiClient | Vykdo bendras HTTPS GET užklausas, tikrina atsakymus, valdo talpyklą, dažnio ribojimą, timeout ir atšaukimą. |
| PasswordHasher | Sukuria slaptažodžio PBKDF2 maišą ir patikrina įvestą slaptažodį. |
| AuthenticationService | Registruoja ir prijungia vietinius naudotojus, valdo sesiją ir tikrina administravimo teises. |
| CountryService | Ieško šalių REST Countries API ir iš JSON paruošia Country modelius. |
| WeatherService | Pagal pasirinktos šalies sostinę gauna OpenWeather orus; prireikus nustato koordinates. |

```mermaid
flowchart LR
    Views[WPF sąsaja] --> Auth[AuthenticationService]
    Auth --> Hasher[PasswordHasher]
    Auth --> Store[UserStore ir vietinis JSON]
    Views --> Countries[CountryService]
    Countries --> Country[Pasirinkta Country ir Capital]
    Country --> Weather[WeatherService]
    Countries --> Rest[RestApiClient]
    Weather --> Rest
    Rest --> APIs[Išoriniai API serveriai]
```

Svarbu atskirti dvi eigas: registracija ir prisijungimas vyksta vietoje per UserStore, o šalių ir orų duomenys gaunami iš išorinių serverių. Vietinės paskyros slaptažodis į šiuos API nesiunčiamas. API raktas yra atskiras tiekėjo suteiktas prieigos duomuo.

## 1. RestApiClient.cs

Failas: [TravelAssistant/Services/RestApiClient.cs](TravelAssistant/Services/RestApiClient.cs).

### Paskirtis

Tai bendras užklausų vykdytojas. CountryService ir WeatherService neturi atskirai kartoti HttpClient, talpyklos bei klaidų apdorojimo logikos – jie pateikia adresą, laukiamą atsakymo tipą ir duomenų tikrinimo funkciją.

RestApiClient nežino, kas yra šalies sostinė ar orų temperatūra. Jo užduotis – patikimai gauti JSON ir paversti jį nurodyto tipo objektu. Ar konkretūs duomenys prasmingi, papildomai nusprendžia juos naudojantis servisas.

### Svarbiausi laukai ir konstruktorius

| Laukas / argumentas | Kam reikalingas |
|---|---|
| `SharedClient` | Statinis HttpClient, pagal nutylėjimą bendras visiems šios klasės egzemplioriams. Ryšiai naudojami pakartotinai. |
| `baseAddress` | Patikimas API bazinis adresas, pvz., `https://api.openweathermap.org/`. |
| `options` | CacheDuration, MinimumInterval ir RequestTimeout nuostatos. |
| `clock` | TimeProvider laikui gauti; testuose galima valdyti laiką. |
| `gate` | SemaphoreSlim su vienu leidimu – vienas API klientas vienu metu vykdo vieną šio metodo operaciją. |
| `cache` | Atminties žodynas: užklausos rakto maiša → atsakymo objektas ir galiojimo pabaiga. |
| `nextAllowedAt` | Ankstyviausias laikas, kai galima siųsti kitą tinklo užklausą. |

Konstruktorius leidžia perduoti atskirą HttpClient ir TimeProvider, kad testai galėtų grąžinti kontroliuojamus atsakymus be tikro serverio. Įprastai naudojami SharedClient ir TimeProvider.System.

Bazinis adresas turi būti absoliutus HTTPS adresas be prisijungimo duomenų, query ir fragmento. Talpyklos ir intervalo trukmės negali būti neigiamos; timeout turi būti didesnis už nulį ir ne ilgesnis kaip 5 minutės. Dabartinės aplikacijos nuostatos naudoja 15 sekundžių tinklo timeout.

SharedClient naudoja SocketsHttpHandler: automatiniai peradresavimai ir slapukai išjungti, ryšių gyvavimo trukmė – 5 minutės. Sertifikatų tikrinimas neišjungiamas. HttpClient.Timeout nustatytas begalinis todėl, kad kiekvienos užklausos trukmę atskirai valdo CancellationTokenSource – užklausos nėra paliktos be timeout.

### GetJsonAsync<T> parametrai

```csharp
Task<T> GetJsonAsync<T>(
    string relativeUrl,
    CancellationToken cancellationToken = default,
    string? bearerToken = null,
    Action<T>? validate = null,
    bool waitForRateLimit = false) where T : notnull
```

- `T` – pageidaujamas C# atsakymo tipas, pavyzdžiui, CountryResponse arba WeatherDto.
- `relativeUrl` – kelias ir parametrai, pridedami prie bazinio adreso.
- `cancellationToken` – leidžia naudotojui ar skilčiai nutraukti darbą.
- `bearerToken` – pasirinktinis raktas Authorization antraštei; CountryService jį naudoja, WeatherService naudoja API reikalaujamą appid URL parametrą.
- `validate` – serviso pateiktas papildomas atsakymo tikrinimas. Action nieko negrąžina; netinkamų duomenų atveju išmeta išimtį.
- `waitForRateLimit` – ar prieš siuntimą galima asinchroniškai palaukti, užuot iškart grąžinus vietinę ribojimo klaidą.

### Užklausos vykdymas žingsniais

1. **Sukuriamas ir patikrinamas adresas.** Leidžiamas tik HTTPS su tuo pačiu hostu bei portu kaip bazinio adreso, be vartotojo prisijungimo dalies ir fragmento. Taip servisas negali paprastai nukreipti užklausos su raktu į kitą serverį.
2. **Apskaičiuojamas talpyklos raktas.** SHA256 maiša sudaroma iš viso URL, laukiamo tipo ir Bearer reikšmės. Skirtingi parametrai, tipai ar raktai nesumaišomi. Tai identifikatorius, ne visos atminties šifravimas.
3. **Laukiama gate leidimo.** Laukimą galima atšaukti. Į finally patekęs metodas visada grąžina jau gautą leidimą su Release.
4. **Išvalomi pasenę talpyklos įrašai.** Galiojantis atsakymas dar kartą perduodamas validate ir grąžinamas be tinklo užklausos.
5. **Tikrinamas dažnio limitas.** Jei dar per anksti, numatytuoju režimu grąžinama ApiException su RateLimit ir RetryAt. Kai waitForRateLimit=true, laukiama per Task.Delay su atšaukimo token. Talpyklos skaitymas tinklo limito nenaudoja, nes patikrintas anksčiau.
6. **Pradedamas tinklo timeout.** Sukuriami atskiras timeout šaltinis ir susietas token, kuris sureaguoja tiek į timeout, tiek į naudotojo atšaukimą. Laukimas prie gate ar dažnio intervalo į tinklo timeout neįeina.
7. **Siunčiamas GET.** Pridedama Accept: application/json ir, kai pateiktas, Bearer raktas. nextAllowedAt atnaujinamas pagal minimalų intervalą. ResponseHeadersRead leidžia pradėti atsakymo apdorojimą gavus antraštes, nelaukiant, kol visas kūnas bus sukauptas į buferį.
8. **Tikrinamas HTTP statusas.** Nesėkmingam atsakymui sukuriama saugi ApiException. Gavus 429 arba 503, Retry-After gali nukelti kitą leidžiamą siuntimą. Priimamos sekundės arba HTTP data; nesant antraštės numatytas laukimas – 30 sekundžių.
9. **Skaitomas ir deserializuojamas JSON.** Tas pats susietas token taikomas ir kūnui. null atsakymas atmetamas. validate patikrina konkretaus API schemą ir semantiką prieš įrašymą į talpyklą.
10. **Parenkamas TTL ir grąžinamas objektas.** no-store ir no-cache atsakymai nekaupiami; max-age bei Age gali sutrumpinti programos TTL. Laikoma daugiausia 100 įrašų vienam API klientui; pasiekus ribą pašalinamas pirmas žodyne rastas raktas. Tai nėra sudėtinga LRU talpykla.

### Klaidų atskyrimas

| Atvejis | Kas grąžinama |
|---|---|
| Naudotojo token atšauktas | OperationCanceledException paliekama kaip atšaukimas. |
| Kitas operacijos atšaukimas, įskaitant timeout | ApiException su Timeout kategorija. |
| HttpRequestException | Network kategorija. |
| IOException skaitant kūną | Network kategorija su kitu saugiu pranešimu. |
| JsonException | InvalidJson kategorija. |
| Nesėkmingas HTTP statusas | CreateHttpError sukurtas pranešimas; 429 turi RateLimit, kiti – Http kategoriją. |

CreateHttpError parenka lietuvišką pranešimą pagal statusą, nepersiunčia API klaidos kūno. Pradinis URL ir originalios tinklo išimtys nepridedami, nes ten gali būti raktas. AddDelay apskaičiuoja laiką saugiai, neleisdamas datos sudėčiai viršyti DateTimeOffset.MaxValue.

**Pavyzdys.** Du kartus paprašius tų pačių sostinės orų per 10 minučių, antras kvietimas gali grįžti iš talpyklos. Jis nepaleidžia antro GET ir nevartoja tinklo kvotos. Bet pakeitus koordinates susidaro kitas raktas, todėl reikia kitos užklausos.

**Sakinys gynimui:** „RestApiClient yra bendras HTTPS GET vykdytojas: jis pakartotinai naudoja HttpClient, tikrina adresus bei statusus, deserializuoja JSON, valdo atminties talpyklą, užklausų intervalą, timeout ir atšaukimą.“

## 2. PasswordHasher.cs

Failas: [TravelAssistant/Security/PasswordHasher.cs](TravelAssistant/Security/PasswordHasher.cs).

### Paskirtis

Klasė leidžia tikrinti slaptažodį, nesaugant jo atviru tekstu. Ji failų neskaito ir paskyrų nekuria – tik apskaičiuoja bei patikrina PasswordHash duomenis. Tai statinė klasė, todėl nereikia `new PasswordHasher()`.

### Parametrai

| Parametras | Reikšmė kode | Paskirtis |
|---|---|---|
| Algoritmas | PBKDF2 su HMAC-SHA256 | Slaptažodžio maišos išvedimas. |
| Iterations | 600 000 | Padidina vieno bandymo apskaičiavimo kainą. |
| SaltSize | 16 baitų | Kiekvienai naujai maišai generuojami atskiri atsitiktiniai duomenys. |
| HashSize | 32 baitai | Išvestos maišos ilgis. |
| Saugojimo versija | 1 | Nurodo palaikomą įrašo formatą. |

### Hash(string password)

1. RandomNumberGenerator.GetBytes sugeneruoja kriptografiškai atsitiktinį salt.
2. Rfc2898DeriveBytes.Pbkdf2 gauna slaptažodį, salt, iteracijų skaičių, SHA256 ir norimą išvesties ilgį.
3. Salt ir maiša paverčiami Base64 tekstu, kad juos būtų patogu saugoti JSON.
4. Grąžinamas PasswordHash su versija, algoritmo pavadinimu, iteracijomis, salt ir maiša.

Base64 nėra šifravimas. Salt nėra paslaptis – jis saugomas kartu su maiša. Tas pats slaptažodis su skirtingais salt paprastai duos skirtingas maišas, todėl dvi paskyros su vienodais slaptažodžiais neturės vienodų įrašų.

### Verify(string password, PasswordHash stored)

1. Tikrina, ar versija yra 1, algoritmas – PBKDF2-SHA256, o iteracijų skaičius nuo 600 000 iki 2 000 000. Viršutinė riba neleidžia pakeistam failui pareikalauti neproporcingai ilgo skaičiavimo.
2. Iš Base64 atkuria salt ir saugotą maišą. Neteisingas formatas tampa InvalidDataException.
3. Patikrina, ar salt yra 16 baitų, o maiša – 32 baitų.
4. Iš įvesto slaptažodžio **su tuo pačiu išsaugotu salt** ir parametrais apskaičiuoja naują maišą. Prisijungiant naujas salt negeneruojamas.
5. CryptographicOperations.FixedTimeEquals palygina naują ir saugotą maišas; metodas grąžina true arba false.

Pastovaus laiko palyginimas vengia ankstyvo išėjimo radus pirmą nesutampantį baitą. Tai yra maišų palyginimo savybė, o ne pažadas, kad visas prisijungimo procesas visais atvejais trunka identiškai.

**Pavyzdys.** Registruojantis išsaugoma slaptažodžio maiša. Prisijungiant tas pats tekstas ir išsaugotas salt atkuria tokią pačią maišą. Klaidingas tekstas duoda kitą maišą, todėl Verify grąžina false. Pradinio slaptažodžio iš maišos „iššifruoti“ programa nemoka ir jai to nereikia.

**Ribos.** PBKDF2 apsunkina atspėjimą iš pavogtų maišų, tačiau neužrakina vietinio JSON failo. Failą valdantis asmuo vis tiek gali keisti roles. Slaptažodžio ilgio ir formato validacija atliekama AuthenticationService, ne šioje klasėje.

**Sakinys gynimui:** „PasswordHasher kiekvienai paskyrai naudoja atskirą salt, išveda PBKDF2 maišą ir prisijungiant palygina iš naujo apskaičiuotą maišą pastoviu laiku; atviras slaptažodis faile nesaugomas.“

## 3. AuthenticationService.cs

Failas: [TravelAssistant/Services/AuthenticationService.cs](TravelAssistant/Services/AuthenticationService.cs).

### Paskirtis ir būsena

Tai vietinių paskyrų ir teisių valdymas. Konstruktoriuje gaunamas UserStore, o jis atlieka JSON failo skaitymą bei įrašymą. AuthenticationService priima sprendimus dėl paskyros ir rolės; PasswordHasher atlieka slaptažodžio skaičiavimą.

| Narys | Reikšmė |
|---|---|
| CurrentUser | Atmintyje laikoma UserSession su ID, vardu ir role; null reiškia, kad neprisijungta. Sesijoje nėra maišos ar atviro slaptažodžio. |
| CanSetupAdministrator | Ar prisijungęs naudotojas gali atlikti pirmojo Admin sąranką, nes saugykloje dar nėra Admin. |
| SessionChanged | Įvykis, pranešantis sąsajai atnaujinti naudotoją, teises ir administravimo skilties matomumą. |

### Registracija: RegisterAsync

1. ValidateUsername pašalina kraštinius tarpus ir tikrina 3–32 raides, skaitmenis arba `_ . -` ženklus. Reguliarioji išraiška palaiko ir Unicode raides bei skaitmenis.
2. ValidatePassword tikrina 12–128 simbolių ilgį ir atmeta vien tarpus. Slaptažodžio tarpai netrumpinami – jie yra reikšmingi.
3. Patikrinama, ar slaptažodis sutampa su jo pakartojimu.
4. PasswordHasher.Hash paleidžiamas per Task.Run, kad PBKDF2 skaičiavimas neužimtų WPF sąsajos gijos.
5. Sukuriamas User su nauju Guid ir **User** role, tada kviečiamas store.AddAsync.

Vardo unikalumą UserStore tikrina nepaisydamas raidžių dydžio, su failo užraktu. Ši klasė nekuria Admin vien dėl to, kad paskyra pirmoji. Po registracijos CurrentUser nesukuriamas – reikia atskirai prisijungti.

### Prisijungimas: LoginAsync

1. Pirmiausia kviečiamas Logout, todėl ankstesnė sesija panaikinama net jei naujas bandymas nepavyks.
2. Validuojamas vardas ir slaptažodis.
3. Iš UserStore gaunamas naudotojų sąrašas; vardas lyginamas su OrdinalIgnoreCase.
4. Jei paskyros nėra arba PasswordHasher.Verify grąžina false, pateikiamas bendras neteisingo vardo arba slaptažodžio pranešimas. PBKDF2 patikra taip pat vykdoma per Task.Run.
5. Sėkmės atveju sukuriama UserSession, apskaičiuojamas CanSetupAdministrator ir išsiunčiamas SessionChanged.

### Atsijungimas ir teisių atnaujinimas

Logout nustato CurrentUser=null, CanSetupAdministrator=false ir išsiunčia įvykį. Sąsaja tada paslepia kelionių bei Admin turinį ir išvalo susijusius pasirinkimus. Failo ištrinti nereikia – paskyra lieka kitam prisijungimui.

RefreshSessionAsync iš naujo įkelia naudotojus ir perduoda juos UpdateSession. Pagal dabartinį ID atnaujinamas vardas bei rolė; jei paskyra neberandama, sesija panaikinama. MainWindow tokį atnaujinimą kviečia aktyvavus langą. Tai nėra nuolatinis failo stebėjimas.

### Pirmasis Admin: SetupAdministratorAsync

Operacija atliekama per store.UpdateAsync, kurio užraktas apima skaitymą, patikrą ir įrašymą:

1. Atnaujinama sesija iš aktualių duomenų.
2. Reikalaujama prisijungusios paskyros.
3. Tikrinama, ar dar nėra nė vieno Admin.
4. Dabartinės paskyros rolė pakeičiama į Admin naudojant record išraišką `with`.
5. Po įrašymo sesija dar kartą atnaujinama.

Patvirtinimo dialogą prieš šį metodą rodo MainWindow. Servisas vis tiek tikrina sąlygas, todėl vien mygtuko matomumu nepasitikima. Kol nėra Admin, sąranką gali atlikti bet kuri prisijungusi vietinė paskyra; tai ne išorinis jos savininko tapatybės patvirtinimas.

### Administravimas: GetUsersAsync ir ChangeRoleAsync

GetUsersAsync įkelia paskyras, iškviečia RequireAdministrator ir grąžina pagal vardą surikiuotus UserSession objektus. Sąsajai neperduodami salt ir slaptažodžių maišos.

ChangeRoleAsync su failo užraktu:

- tikrina aktualias Admin teises per RequireAdministrator;
- atmeta neapibrėžtą rolę ir neegzistuojantį naudotoją;
- neleidžia paskutinio Admin paversti User;
- pakeičia paskyrą ir po įrašymo atnaujina vykdančio naudotojo sesiją.

RequireAdministrator pirmiausia atnaujina sesiją iš jam perduoto naujai perskaityto sąrašo, paskui tikrina rolę. Todėl sena Admin reikšmė atmintyje nesuteikia teisių, jei failas jau pakeistas kito administratoriaus.

**Ribos.** Tai vietinė autentifikacija ir autorizacija. Asmuo, galintis redaguoti programą ar users.json, gali apeiti šias patikras. User/Admin nėra REST Countries ar OpenWeather paskyros teisės.

**Sakinys gynimui:** „AuthenticationService sujungia įvesties validaciją, PBKDF2 patikrą ir vietinę paskyrų saugyklą, laiko sesiją atmintyje ir administravimo operacijose tikrina aktualią Admin rolę.“

## 4. CountryService.cs

Failas: [TravelAssistant/Services/CountryService.cs](TravelAssistant/Services/CountryService.cs).

### Paskirtis ir priklausomybės

Klasė paverčia naudotojo paiešką REST Countries v5 užklausa, o atsakymą – patogiais Country modeliais. Ji naudoja RestApiClient su ApiRequestOptions.Countries: 24 val. TTL, 1 sek. minimalus intervalas ir 15 sek. tinklo timeout.

`getApiKey` yra Func<string?> – funkcija, grąžinanti rakto tekstą arba null. Įprastai ji skaito RESTCOUNTRIES_API_KEY, o testuose galima perduoti kitą funkciją. Rakto reikšmė nėra įrašyta į klasės kodą.

### SearchAsync eiga

1. Pašalinami paieškos kraštiniai tarpai.
2. Tikrinamas 2–80 simbolių ilgis, bent viena raidė ir valdymo simbolių nebuvimas. Pranešime siūlomi angliški pavyzdžiai, tačiau pats tikrinimas nėra vien ASCII angliškų raidžių filtras.
3. Gaunamas raktas; jei jo nėra, grąžinamas konfigūravimo paaiškinimas be tinklo užklausos.
4. Sukuriamas kelias su koduotu q:

```text
countries/v5/names.common?q=land&limit=100&offset=0&response_fields=names,codes,capitals,region,population,currencies
```

5. RestApiClient.GetJsonAsync<CountryResponse> gauna atsakymą, perduodant raktą kaip Bearer ir ValidateResponse kaip papildomą tikrinimą.
6. data.objects įrašai paverčiami Country, Capital ir Currency modeliais, surikiuojami ir grąžinami su papildomų rezultatų bei demonstracijos požymiais.

Paieška apribota `names.common`, t. y. sąraše rodomu pavadinimu. Ji neieško visuose vietiniuose ar alternatyviuose pavadinimuose. Tai paaiškina, kodėl ankstesnis platesnis `/name` endpointas galėjo rasti Germany pagal vietinį pavadinimą, o dabartiniam „land“ tikimasi sutapimo rodomame pavadinime.

### ValidateResponse ir HTTP 200

HTTP sėkmė savaime dar nereiškia tinkamų šalies duomenų. Metodas atmeta:

- success=false arba ne tuščią errors lauką;
- trūkstamą data.objects sąrašą;
- null šalies objektą arba trūkstamą names.common.

Tuščias objects masyvas nėra klaida – šalių tiesiog nerasta. Šalies kodo nebuvimas taip pat neatmeta viso atsakymo. Tikrinimas vyksta prieš talpyklą, kad API klaidos apvalkalas su HTTP 200 nebūtų laikomas sėkmingu rezultatu.

### Duomenų paruošimas

| Pagalbinis veiksmas | Rezultatas |
|---|---|
| NormalizeCountryCode | Pašalina kraštinius tarpus, pakeičia raides į didžiąsias; jei nėra tiksliai dviejų A–Z raidžių, grąžina null. |
| EmptyToNull | Trūkstamą, tuščią ar vien tarpų tekstą paverčia null. |
| GetCoordinates | Tikrina platumą nuo −90 iki 90 ir ilgumą nuo −180 iki 180; netinkami ar trūkstami duomenys tampa null. |
| Sostinių atranka | Atmeta įrašus be pavadinimo, pagrindines sostines surikiuoja pirmiau. Išsaugomos visos tinkamos sostinės. |
| Valiutų atranka | Palieka trijų didžiųjų raidžių kodus ir pašalina pasikartojimus pagal kodą. |
| Population | Neneigiamas žinomas skaičius paliekamas; kitu atveju null. |

Array.AsReadOnly grąžina sąrašus, kurių elementų per tą sąrašo sąsają negalima pakeisti ar papildyti. Taip rezultatai patogiau perduodami kelioms skiltims.

HasMore nustatomas, jei meta.more yra true arba bendras kiekis didesnis už grąžintų šalių skaičių. Programa automatiškai neatsisiunčia kitų puslapių – prašo patikslinti paiešką. IsDemo nurodo data._demo buvimą, kad demonstracinis atsakymas nebūtų pristatomas kaip tikra naudotojo paieška.

### Kas yra vidiniai DTO

CountryResponse, CountryData, CountryDto ir kiti vidiniai record tipai atkartoja JSON struktūrą. JsonPropertyName susieja `_demo` ar `alpha_2` su aiškesniais C# narių pavadinimais. DTO reikalingi deserializacijai, o Country modelis – pačiai programai. Dėl šio atskyrimo sąsajai nereikia žinoti data.objects apvalkalo.

**Sakinys gynimui:** „CountryService tikrina paiešką, siunčia REST Countries užklausą pagal rodomą pavadinimą, patikrina JSON ir paruošia šalies modelį su sostinėmis, valiutomis bei koordinatėmis kitai API integracijai.“

## 5. WeatherService.cs

Failas: [TravelAssistant/Services/WeatherService.cs](TravelAssistant/Services/WeatherService.cs).

### Paskirtis

Klasė gauna pasirinktos sostinės orus iš OpenWeather. Ji priima jau pasirinktus Country ir Capital objektus, todėl naudotojui nereikia dar kartą įvesti miesto. Naudojamas vienas RestApiClient su 10 min. TTL, 1 sek. intervalu ir 15 sek. tinklo timeout.

`getApiKey` įprastai skaito OPENWEATHER_API_KEY. Tai kitas raktas nei REST Countries, nepriklausantis nuo vietinės User/Admin rolės.

### GetWeatherAsync eiga

1. Tikrina, ar pateikta sostinė yra pasirinktos šalies sostinių sąraše ir turi pavadinimą.
2. Gauna ir apkarpo rakto kraštinius tarpus. Jei rakto nėra, pateikia konfigūravimo paaiškinimą. Raktas koduojamas Uri.EscapeDataString.
3. Jeigu Capital.Coordinates jau žinomos, naudoja jas. Šalies centro koordinatės neimamos.
4. Jeigu koordinačių nėra, bando geokodavimą, aprašytą toliau.
5. Tikrina koordinates per IsValid: jos turi būti baigtiniai skaičiai ir tilpti geografinėse ribose.
6. Koordinates paverčia tekstu su InvariantCulture, kad lietuviškas dešimtainis kablelis nepakeistų URL formato.
7. Siunčia užklausą su ValidateWeather:

```text
data/2.5/weather?lat=54.68&lon=25.28&units=metric&lang=lt&appid=<OPENWEATHER_API_KEY>
```

8. Iš patikrinto WeatherDto sukuria Weather: pasirinktą sostinės pavadinimą, API vietovę, temperatūrą, aprašymą, drėgmę, vėją ir stebėjimo laiką.

units=metric prašo temperatūros °C ir vėjo m/s; lang=lt – lietuviško orų aprašymo. OpenWeather raktas perduodamas appid parametru, o ne CountryService naudojama Bearer antrašte. Abu variantai eina per HTTPS; pilnas URL su appid sąsajoje nerodomas.

### Geokodavimo atvejis

Geokodavimas – miesto pavadinimo pavertimas koordinatėmis. Šis papildomas žingsnis vyksta tik kai jų nepateikė šalių API.

1. Reikalaujamas tinkamas dviejų raidžių šalies kodas. Be kodo ir koordinačių saugiai vietos nustatyti nebandoma.
2. Sudaroma koduota miesto ir šalies užklausa, pavyzdžiui:

```text
geo/1.0/direct?q=Vilnius%2CLT&limit=5&appid=<OPENWEATHER_API_KEY>
```

3. ValidateLocations patikrina, ar įrašai turi tinkamas koordinates ir šalies reikšmę.
4. Paliekami tik tos pačios šalies rezultatai, nepaisant kodo raidžių dydžio.
5. Kai tinkamų vietų nėra, grąžinamas nerastos vietos paaiškinimas; jei yra daugiau nei viena – nevienareikšmės vietos paaiškinimas. Atsitiktinė vieta nepasirenkama.
6. Vienintelės tinkamos vietos koordinatės naudojamos orų užklausai.

Geokodavimas ir orai dalijasi tuo pačiu API klientu bei jo ribojimu. waitForRateLimit=true leidžia prieš antrą siuntimą palaukti reikiamo intervalo asinchroniškai. Tai nėra nesėkmingo HTTP atsakymo automatinis kartojimas.

### ValidateWeather tikrinimas

| Laukas | Ką tikrina kodas |
|---|---|
| cod | Tekstinė reikšmė turi atitikti 200. Tikras HTTP statusas jau tikrintas RestApiClient. |
| main.temp | Reikšmė turi egzistuoti ir būti baigtinis skaičius. |
| main.humidity | Privalomas sveikas skaičius nuo 0 iki 100. |
| wind.speed | Privalomas baigtinis ir neneigiamas skaičius. |
| weather[0].description | Turi egzistuoti bent vienas elementas ir netuščias aprašymas. |
| dt | Privalomos neneigiamos Unix sekundės, telpančios į DateTimeOffset diapazoną. |

Toks tikrinimas neleidžia trūkstamos temperatūros ar drėgmės tyliai parodyti kaip nulio. Netinkamas atsakymas į talpyklą nepatenka.

DateTimeOffset.FromUnixTimeSeconds paverčia dt į laiką UTC. Tai API orų stebėjimo laikas, o ne momentas, kai naudotojas paspaudė mygtuką. response.Name saugomas atskirai kaip ApiLocation: API gali pavadinti artimiausią vietovę, pavyzdžiui, Užupį, nors užklausa siunčiama Vilniaus sostinės koordinatėms.

WeatherDto ir GeocodingDto aprašo JSON, o Weather yra sąsajai skirtas modelis. Klasė pati nerodo langų ir neatnaujina mygtukų – tai daro WeatherView.

**Sakinys gynimui:** „WeatherService panaudoja pasirinktos šalies sostinę, prireikus nustato jos koordinates ir gauna OpenWeather orus metriniais vienetais; duomenis patikrina bei paruošia sąsajai su stebėjimo laiku.“

## Bendra eiga, kurią verta įsiminti

**Registracija:** AuthenticationService → įvesties tikrinimas → PasswordHasher.Hash → UserStore → vietinis JSON.

**Prisijungimas:** AuthenticationService → UserStore → PasswordHasher.Verify → UserSession atmintyje → SessionChanged.

**Šalis ir orai:** naudotojo paieška → CountryService → RestApiClient → Country → pasirinkta Capital → WeatherService → prireikus geokodavimas → RestApiClient → Weather → WPF rodymas.

RestApiClient ir servisai priima atšaukimo token, bet patys nesprendžia, kuris naudotojo pasirinkimas ekrane naujausias. Views tam naudoja LatestRequest: atšaukia seną darbą ir tikrina versiją prieš rodydamos rezultatą. Tai atskira nuo HTTP timeout apsauga.

Visų šių klasių logika vykdoma klientinėje programoje. Klientinis Rate Limiting nėra DDoS apsauga; vietinės rolės nėra serverinė autorizacija; aplinkos kintamieji nepaslepia API rakto nuo kompiuterį kontroliuojančio asmens. Šie apribojimai išlieka ir teisingai veikiant kiekvienai klasei.
