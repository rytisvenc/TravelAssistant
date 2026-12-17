# TravelAssistant – pasiruošimas gynimui

## Trumpas pristatymas

„TravelAssistant – C# ir WPF klientinė kelionių informacijos programa. Ji sujungia tris esamus REST API: REST Countries šalims, OpenWeather sostinės orams ir Frankfurter valiutų kursams. Savo serverio nekūriau. Naudotojų paskyros saugomos vietiniame JSON faile, slaptažodžiai – PBKDF2 maišomis. Projektas parodo asinchronines HTTPS užklausas, JSON apdorojimą, talpyklą, dažnio ribojimą, validaciją ir aiškius klaidų pranešimus.“

## Architektūra, kurią galima parodyti kode

```mermaid
flowchart LR
    Person[Naudotojas] --> Views[WPF Views ir MainWindow]
    Views --> Auth[AuthenticationService]
    Auth --> Security[PasswordHasher]
    Auth --> Local[UserStore ir vietinis JSON]
    Views --> Countries[CountryService]
    Views --> Weather[WeatherService]
    Views --> Currency[CurrencyService]
    Countries --> Rest[RestApiClient ir HttpClient]
    Weather --> Rest
    Currency --> Rest
    Rest --> RC[REST Countries serveris]
    Rest --> OW[OpenWeather serveris]
    Rest --> FF[Frankfurter serveris]
```

MainWindow perduoda pasirinktą Country kitoms skiltims. Servisai slepia API schemas nuo sąsajos, o bendras klientas vykdo HTTP, talpyklą ir ribojimą. Models aprašo duomenis; Views naudoja paprastus WPF įvykius. DTO atkartoja išorinį JSON ir paverčiami programos modeliais. Vietinis JSON failas nėra backend ar duomenų bazės serveris. Daugiau sluoksnių bei išorinių karkasų šiai apimčiai nereikėjo.

## REST principai

REST yra architektūrinis stilius su apribojimais, o ne vien „HTTP + JSON“. Žemiau – trumpa [Fielding aprašyto REST](https://ics.uci.edu/~fielding/pubs/dissertation/rest_arch_style.htm) santrauka ir jos ryšys su projektu.

| Sąvoka | Esmė | Kaip paaiškinti šiame projekte |
|---|---|---|
| Client-server | Sąsaja atskirta nuo duomenų teikėjo. | WPF yra klientas, trys tiekėjai – serveriai. Jų duomenų bazės klientui nereikalingos. |
| Statelessness | Kiekviena užklausa turi turėti jai reikalingą informaciją. | Siunčiu koordinates ar poros kodus ir reikiamą raktą, nesiremdamas ankstesne API dialogo būsena. |
| Cacheability | Turi būti aiškios pakartotinio atsakymo naudojimo sąlygos. | Klientas naudoja TTL ir dalį HTTP talpyklos antraščių; galiojančiam įrašui tinklo nereikia. |
| Layered system | Sąveika gali vykti per tarpinius tinklo sluoksnius. | Klientui nereikia valdyti API tarpinio serverio ar CDN. Tai nėra vien katalogų Models / Services atskyrimas. |
| Uniform interface | Vienodai suprantamos sąveikos taisyklės. | Resursus identifikuoja URI; naudojami HTTP metodai, antraštės ir reprezentacijos. |
| Code on demand | Pasirinktinis kliento funkcijų išplėtimas serverio pateiktu kodu. | Šiame projekte nenaudojamas ir nėra būtinas. |

Uniform interface taip pat apima resursų identifikavimą, veiksmus per reprezentacijas, save aprašančius pranešimus ir hipermedijos valdomą navigaciją (HATEOAS). TravelAssistant endpointus žino iš dokumentacijos, per hipermedijos nuorodas nenaviguoja ir duomenų serveriuose nekeičia. Todėl gynime tiksliau sakyti „REST API naudojantis klientas“, o ne teigti įgyvendinus visą REST serverio architektūrą.

Vietinė prisijungimo sesija neprieštarauja tam, kad išorinių API užklausos yra savarankiškos: sesija priklauso WPF programai, o ne būsenos reikalaujančiam dialogui su tiekėju. Serveriai gali turėti paskyras, kvotas ir išsaugotus duomenis – stateless nereiškia „serveris nieko nesaugo“.

## URL, resursas ir reprezentacija

```text
https://api.frankfurter.dev/v2/rate/EUR/USD
https://api.restcountries.com/countries/v5/names.common?q=land&limit=100
```

| URL dalis | Pavyzdys | Reikšmė |
|---|---|---|
| Schema | `https` | Ryšio protokolo schema. |
| Hostas | `api.frankfurter.dev` | Serverio adresas. |
| Kelias | `/v2/rate/EUR/USD` | Versija ir adresuojamas kurso resursas. |
| Užklausos dalis | `q=land&limit=100` | Paieškos ir puslapio parametrai. |
| Fragmentas | `#...` | Kliento identifikavimo dalis; šiose API užklausose nenaudojama. |

URL yra URI rūšis; jų sandarą aprašo [RFC 3986](https://www.rfc-editor.org/rfc/rfc3986.html). Įvestą paieškos tekstą koduoju Uri.EscapeDataString, kad `&` ar `#` netaptų kita URL struktūros dalimi. Fragmentas nėra HTTP užklausos tikslinio resurso perdavimo serveriui dalis.

Resursas – adresuojamas informacijos objektas, pavyzdžiui, EUR/USD kursas ar šalies paieškos rezultatai. Reprezentacija – to objekto pateikimas, šiuo atveju JSON. C# modelis yra jau deserializuota reprezentacija, o WPF tekstas – jos atvaizdavimas.

```json
{ "date": "2026-12-17", "base": "EUR", "quote": "USD", "rate": 1.071 }
```

JSON turi objektus, masyvus, tekstines ir skaitines reikšmes, true/false bei null. Tekstas ir savybių vardai rašomi dvigubose kabutėse. Standartinis JSON neturi atskiro datos tipo: date čia yra tekstas, programoje konvertuojamas į DateOnly. System.Text.Json atlieka deserializaciją; skaitinė kurso reikšmė patenka į decimal. Pavyzdys iliustracinis, ne dabartinis kursas.

## HTTP metodai ir statusai

Pagal [HTTP semantiką](https://www.rfc-editor.org/rfc/rfc9110.html), metodas nurodo operacijos prasmę:

| Metodas | Prasmė | TravelAssistant |
|---|---|---|
| GET | Gauti reprezentaciją. | Naudojamas visuose API servisuose. |
| POST | Paprašyti resursui būdingo apdorojimo; dažnai sukurti naują objektą. | Nenaudojamas. |
| PUT | Sukurti arba pakeisti tikslinio resurso būseną pateikta reprezentacija. | Nenaudojamas. |
| PATCH | Dalinis pakeitimas. | Nenaudojamas; aprašytas [RFC 5789](https://www.rfc-editor.org/rfc/rfc5789.html). |
| DELETE | Pašalinti resurso susiejimą su URI. | Nenaudojamas. |
| HEAD | GET antraštės be atsakymo turinio. | Nenaudojamas. |

GET yra saugus pagal numatytą semantiką ir idempotentinis. PUT ir DELETE taip pat idempotentiniai: pakartojimo numatytas poveikis toks pats, nors statusas gali skirtis. POST ir PATCH savaime idempotentiškumo negarantuoja. Registracija šioje programoje nėra POST – tai vietinis C# metodo kvietimas ir JSON failo įrašymas.

Statusų grupės: 2xx sėkmė, 3xx peradresavimas, 4xx kliento užklausa ar prieiga, 5xx serverio klaida. 200 – OK; 400 – bloga užklausa; 401 – nėra tinkamų autentifikavimo duomenų; 403 – prieiga draudžiama; 404 – resursas nerastas; 422 – turinys negali būti apdorotas; 500 – serverio klaida; 503 – laikinai neprieinama. [429](https://www.rfc-editor.org/rfc/rfc6585.html#section-4) reiškia per daug užklausų.

Programos interpretacija priklauso ir nuo API: REST Countries nerastą paiešką pateikia tuščiu sąrašu, o Frankfurter 404 gali reikšti neprieinamą porą. HTTP 200 nepakanka, jei kūne yra klaida ar netinkami laukai. Timeout yra kliento įvykis; neišgalvojame jam serverio statuso. Išsamus aplikacijos elgesys pateiktas [API_REFERENCE.md](API_REFERENCE.md).

## Svarbiausios realizacijos, kurias verta parodyti

| Klausimas | Atsakymas ir vieta kode |
|---|---|
| Kaip sąsaja nelieka užblokuota? | HTTP ir failų operacijos laukiamos su await; PBKDF2 vykdomas per Task.Run. `.Result` ir `.Wait()` WPF kode nenaudojami. Žr. Services. |
| Kodėl vienas HttpClient? | Pakartotinai naudojami ryšiai; SocketsHttpHandler turi 5 min. ryšių gyvavimo trukmę. Žr. RestApiClient. |
| Kaip atskiriamas atšaukimas ir timeout? | Perduodamas naudotojo token ir atskiras timeout šaltinis; naudotojo atšaukimas neperrašomas į timeout. |
| Kaip atmetamas pasenęs atsakymas? | LatestRequest turi versiją ir atšaukimo token. Vien atšaukti nepakanka, jei atsakymas jau grįžo. |
| Kuo skiriasi talpykla ir ribojimas? | Talpykla pakartotinai panaudoja duomenis; ribojimas kontroliuoja naujų užklausų laiką. |
| Kodėl SHA256 talpyklos raktui, o PBKDF2 slaptažodžiui? | Talpyklai reikia identifikatoriaus; slaptažodžio atspėjimą reikia sąmoningai branginti. Talpyklos rakto maiša pati nepadaro visos programos atminties slapta. |
| Kodėl decimal? | Vengiama įprastų dvejetainių slankiojo kablelio paklaidų skaičiuojant pinigines sumas; apvalinimo taisyklė vis tiek būtina. |
| Kodėl galime nerodyti orų? | Gali nebūti sostinės ar koordinačių; neaiškaus geokodavimo nespėjame ir nekeičiame į šalies centrą. |

`no-cache` standartine prasme nereiškia „niekada nesaugoti“ – atsakymą prieš naudojant reikia patvirtinti. Šis klientas pasirenka paprastesnį elgesį ir tokių atsakymų nekaupia. `no-store` draudžia saugojimą. ETag ir sąlyginiai GET neįgyvendinti. Todėl aplikacijos talpykla nėra visas [RFC 9111](https://www.rfc-editor.org/rfc/rfc9111.html) HTTP talpyklos modelis.

## Autentifikacija, autorizacija ir ribotumai

Autentifikacija nustato, kas prisijungė; autorizacija – ką tas naudotojas gali atlikti. AuthenticationService tikrina slaptažodį ir kuria UserSession atmintyje. Admin operacijoms rolė perskaitoma iš aktualios saugyklos, ne vien slepiamas mygtukas.

PasswordHasher generuoja atskirą salt kiekvienai paskyrai, išveda PBKDF2-HMAC-SHA256 maišą su 600 000 iteracijų ir lygina ją pastoviu laiku. Tai maišos išvedimas, ne grįžtamasis slaptažodžio šifravimas. Salt nėra paslaptis; jis padeda išvengti vienodų maišų vienodiems slaptažodžiams ir iš anksto parengtų bendrų lentelių naudos. JSON saugo ir algoritmo parametrus. Išsamiau – [AUTHENTICATION.md](AUTHENTICATION.md).

Trys atskiri teisių lygiai:

1. TravelAssistant vietinė paskyra – User arba Admin.
2. Tiekėjo API raktas ir jo prieigos sąlygos – nepriklauso nuo vietinės rolės.
3. Windows naudotojo galimybė keisti programą ar vietinius failus – gali apeiti šio projekto klientines patikras.

Gynime būtina aiškiai įvardyti: vietinė autorizacija neprilygsta serverinei; klientinis Rate Limiting nėra DDoS apsauga; aplinkos kintamasis nepadaro rakto nepasiekiamo kompiuterio valdytojui. PBKDF2 apsunkina pavogtos maišos atspėjimą, bet neapsaugo nuo roles keičiančio JSON redagavimo. HTTPS saugo perdavimo kanalą, o ne vietinį failą.

## Demonstracija, apie 7–10 minučių

| Laikas | Veiksmas | Ką paaiškinti |
|---|---|---|
| 0–1 min. | Trumpai pristatyti tikslą ir tris API. | Tik klientas, jokio nuosavo backend. |
| 1–2 min. | Registracija ir prisijungimas arba jau paruošta vietinė paskyra. | PasswordBox, PBKDF2 ir atminties sesija; raktų ir slaptažodžių ekrane nerodyti. |
| 2–3 min. | Ieškoti Lithuania ir land, pasirinkti šalį. | GET, URL parametrai, JSON, common pavadinimo paieška. |
| 3–4 min. | Rodyti sostinės orus. | Šalies duomenys virsta kitos API koordinatėmis; vienetai ir stebėjimo UTC laikas. |
| 4–5 min. | Konvertuoti 100 EUR į USD ar CAD, apkeisti valiutas ir konvertuoti iš naujo. | decimal, kurso pora ir data; ne tas pats, kas apversti jau parodytą skaičių. |
| 5–6 min. | Pasirinkti vienodas valiutas ir įvesti netinkamą sumą. | Vietinis tapatybės atvejis ir validacija. |
| 6–8 min. | Admin paskyroje parodyti naudotojus ir suteikti kitai paskyrai Admin. | Autorizacija servise; įprastas User šios skilties nemato. |
| 8–9 min. | Parodyti paskutinio Admin apsaugą arba testų rezultatą. | Teisių taisyklė tikrinama su failo užraktu. |
| 9–10 min. | Pakartoti užklausą ir parodyti testais patvirtintą talpyklą / ribojimą. Atsijungti. | Cache ir naujo tinklo siuntimo skirtumas, klaidos ir apsaugos ribos. |

Jei reikia pirmojo Admin, naudoti atskirą sąrankos mygtuką tik kai Admin nėra. Jei jis jau yra, prisijungti prie paruoštos Admin paskyros; tikro naudotojų failo demonstracijai netrinti. Kad būtų galima parodyti savo teisių atsisakymą, turi likti kitas Admin. Demonstracijos metu nereikia savavališkai keisti tikro API rakto ar generuoti užklausų srauto 429 klaidai sukelti.

Prieš gynimą pasitikrinti abu raktus ir internetą, paruošti User bei Admin paskyras ir žinoti jų vietinius prisijungimus. Jokių tikrų prisijungimų į šį dokumentą nerašyti. Jei API laikinai neveikia, parodyti tvarkingą klaidą ir paleisti kontroliuojamas patikras pagal README. Tai testai su netikrais atsakymais, ne alternatyvus tikrų duomenų režimas.

## Reikalavimų atitikties patikra

| Reikalavimas | Kur parodyti |
|---|---|
| C#, WPF, XAML, .NET 10 | TravelAssistant.csproj, App.xaml, Views. |
| Tik klientas, trys API | CountryService, WeatherService, CurrencyService, API_REFERENCE. |
| Registracija ir prisijungimas | AuthenticationView, AuthenticationService, UserStore. |
| Admin ir User | AdministrationView ir RequireAdministrator patikra servise. |
| PBKDF2, salt, PasswordBox | PasswordHasher ir AuthenticationView.xaml. |
| HTTPS, išoriniai raktai | RestApiClient, servisų aplinkos kintamieji. |
| Talpykla, Rate Limiting, timeout | RestApiClient, ApiRequestOptions, RestApiChecks. |
| Validacija, HTTP ir JSON klaidos | Servisų validatoriai, ParseAmount, ApiException. |
| Atšaukimas ir responsyvi sąsaja | LatestRequest, async/await, ApplicationChecks. |
| Apribojimų dokumentacija | README saugumo lentelė, AUTHENTICATION ir REST_CLIENT. |

8 etape užfiksuotos 287 automatinės patikros ir 3 papildomos tikrų API patikros. Visa grafinė eiga tikrinta su kontroliuojamais atsakymais, o tikras API kelias – servisų lygiu. Rankinė žmogaus peržiūra Rider, skirtingi DPI ir konkrečių paskyrų kvotos nepatikrinti. Tai yra aiškūs patikros apribojimai, o ne garantija dėl galutinio balo. Galutinio kompiliavimo rezultatas ir 9 etapo užbaigimas – [PROJECT_PLAN.md](PROJECT_PLAN.md).
