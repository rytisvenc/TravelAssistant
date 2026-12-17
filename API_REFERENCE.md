# TravelAssistant API užklausos ir atsakymai

Aprašyta dabartinė realizacija, sutikrinta su kodu 2026-12-17. Visi pavyzdžiai be tikrų raktų; JSON reikšmės iliustracinės, sutrumpintos iki programai reikalingų laukų ir nėra dabartinių duomenų pažadas. Aplikacija siunčia tik GET, be užklausos kūno, ir nurodo `Accept: application/json`.

## REST Countries v5

Servisas: [CountryService.cs](TravelAssistant/Services/CountryService.cs). Oficiali [Countries dokumentacija](https://restcountries.com/docs/countries).

```http
GET /countries/v5/names.common?q=Lithuania&limit=100&offset=0&response_fields=names,codes,capitals,region,population,currencies HTTP/1.1
Host: api.restcountries.com
Accept: application/json
Authorization: Bearer <RESTCOUNTRIES_API_KEY>
```

| Parametras | Paskirtis programoje |
|---|---|
| `q` | Rodomo pavadinimo dalis; įvestis koduojama Uri.EscapeDataString. |
| `limit=100`, `offset=0` | Pirmas iki 100 rezultatų puslapis; esant daugiau rezultatų prašoma patikslinti paiešką. |
| `response_fields` | Prašomi modeliams reikalingi šakniniai laukai. |

```json
{
  "data": {
    "objects": [{
      "names": { "common": "Lithuania", "official": "Republic of Lithuania" },
      "codes": { "alpha_2": "LT" },
      "region": "Europe",
      "population": 2890000,
      "capitals": [{
        "name": "Vilnius",
        "attributes": { "primary": true },
        "coordinates": { "lat": 54.68, "lng": 25.28 }
      }],
      "currencies": [{ "code": "EUR", "name": "Euro" }]
    }],
    "meta": { "total": 1, "more": false }
  }
}
```

DTO → Country: pavadinimas, pasirinktinis dviejų raidžių kodas, regionas, populiacija, sostinių ir valiutų sąrašai. Trūkstamas kodas tampa null, ne viso atsakymo klaida. Sostinės koordinatės išsaugomos orams. Tuščias `objects` yra nerasta šalis; 404 laikomas API klaida. `success:false`, netuščias `errors`, trūkstamas sąrašas ar pavadinimas atmetami prieš talpyklą. `_demo` žymi demonstracinį pavyzdį; jis gali neatitikti q ir sąsajoje taip pažymimas.

Ankstesnis `/name` endpointas apėmė ir alternatyvius bei vietinius pavadinimus. Dabar naudojamas `/names.common`, kad paieška atitiktų sąraše rodomą pavadinimą. v3.1 nenaudojama.

## OpenWeather Current Weather 2.5 ir Direct Geocoding 1.0

Servisas: [WeatherService.cs](TravelAssistant/Services/WeatherService.cs). Oficialios [orų](https://openweathermap.org/api/current) ir [geokodavimo](https://openweathermap.org/api/geocoding-api) instrukcijos.

```http
GET /data/2.5/weather?lat=54.68&lon=25.28&units=metric&lang=lt&appid=<OPENWEATHER_API_KEY> HTTP/1.1
Host: api.openweathermap.org
Accept: application/json
```

`lat` ir `lon` yra pasirinktos sostinės koordinatės, formatuojamos su InvariantCulture. `units=metric` reiškia °C ir m/s; `lang=lt` prašo lietuviško aprašymo. OpenWeather raktas perduodamas dokumentuotu appid parametru per HTTPS; pilnas URL sąsajai ar žurnalams neperduodamas.

```json
{
  "cod": 200,
  "name": "Vilnius",
  "main": { "temp": 2.5, "humidity": 87 },
  "weather": [{ "description": "debesuota" }],
  "wind": { "speed": 3.4 },
  "dt": 1797508800
}
```

DTO → Weather: temperatūra, drėgmė, vėjas, aprašymas, API vietovė ir stebėjimo laikas. `dt` konvertuojamas iš Unix sekundžių į UTC; tai nėra gavimo ar ekrano atnaujinimo laikas. Netinkami privalomi laukai atmetami prieš talpyklą.

Kai sostinės koordinačių nėra:

```text
GET https://api.openweathermap.org/geo/1.0/direct?q=Vilnius%2CLT&limit=5&appid=<OPENWEATHER_API_KEY>
```

```json
[{ "lat": 54.68, "lon": 25.28, "country": "LT" }]
```

Programoje priimama tik viena tinkamų koordinačių vietovė su pasirinktos šalies kodu. Tuščias ar nevienareikšmis rezultatas paaiškinamas. Be šalies kodo geokodavimas nevykdomas; jei koordinatės jau žinomos, kodas orų užklausai nereikalingas. Šalies centro koordinatės nenaudojamos.

## Frankfurter v2

Servisas: [CurrencyService.cs](TravelAssistant/Services/CurrencyService.cs). Oficiali [Frankfurter dokumentacija](https://frankfurter.dev/). Viešam API rakto nereikia.

```text
GET https://api.frankfurter.dev/v2/currencies
```

```json
[
  { "iso_code": "EUR", "name": "Euro", "type": "currency" },
  { "iso_code": "USD", "name": "US Dollar", "type": "currency" }
]
```

Programoje paliekami tik `type=currency` įrašai su trijų raidžių kodu. Kriptovaliutos ir metalai neįtraukiami. Valiutų sąrašą reikia įkelti prieš konvertavimą; jis tikrinamas ir paslaugos metode.

```text
GET https://api.frankfurter.dev/v2/rate/EUR/USD
```

```json
{ "date": "2026-12-17", "base": "EUR", "quote": "USD", "rate": 1.071 }
```

DTO → ExchangeRate: prašytą porą atitinkantys kodai, teigiamas decimal kursas ir DateOnly data. Skaičiuojama vietoje: `100m * 1.071m = 107.10m`. Skirtingų valiutų rezultatas apvalinamas iki 2 skaitmenų AwayFromZero. Tai demonstracinė programos taisyklė, ne bankinė visų valiutų mažiausių vienetų apskaita. Vienodoms valiutoms kursas 1 ir data null; kurso užklausa nevykdoma ir suma neapvalinama. Kursai referenciniai.

## Talpykla, ribojimas ir užklausos gyvavimas

Nuostatos: [ApiRequestOptions.cs](TravelAssistant/Services/ApiRequestOptions.cs). Bendras vykdymas: [RestApiClient.cs](TravelAssistant/Services/RestApiClient.cs).

| API klientas | TTL | Minimalus siuntimo intervalas | Tinklo timeout |
|---|---|---|---|
| REST Countries | 24 val. | 1 sek. | 15 sek. |
| OpenWeather, įskaitant geokodavimą | 10 min. | 1 sek. | 15 sek. |
| Frankfurter, įskaitant valiutų sąrašą | 1 val. | 1 sek. | 15 sek. |

Tai aplikacijos nuostatos, o ne tiekėjų kvotų garantija. Mėnesinių kvotų klientas neskaičiuoja. Kiekvienas servisas išlaiko vieną API klientą; HttpClient bendras ir pakartotinai naudojamas. SemaphoreSlim riboja vienalaikį darbą vienam klientui. Vienodos lygiagrečios užklausos gali panaudoti pirmos užbaigtos užklausos talpyklą.

Talpykla atmintyje, iki 100 įrašų vienam API klientui. Raktas – URL, tipo ir Bearer reikšmės SHA256 maiša; indekse nėra atviro rakto. `no-store` ir `no-cache` atsakymai nekaupiami, `max-age` ir `Age` gali sutrumpinti TTL. Sąlyginės ETag užklausos neįgyvendintos. [HTTP talpyklos standartas](https://www.rfc-editor.org/rfc/rfc9111.html) yra platesnis už šią aplikacijos realizaciją.

Šalys viršijus intervalą gauna vietinę klaidą. Orų ir valiutų servisai prieš siuntimą gali asinchroniškai palaukti (`waitForRateLimit=true`). Toks laukimas atšaukiamas, bet neįskaičiuojamas į tinklo timeout. Timeout apima ir atsakymo kūno skaitymą. Jau nesėkmingai įvykdyta HTTP užklausa automatiškai nekartojama.

LatestRequest atšaukia seną darbą ir tikrina užklausos versiją prieš rodant rezultatą. Taip ankstesnės šalies atsakymas nekeičia naujo pasirinkimo. `.Result` ir `.Wait()` WPF sąsajoje nenaudojami.

## Statusai ir klaidos aplikacijoje

| Statusas / būsena | TravelAssistant elgesys |
|---|---|
| 200 | Tikrina JSON ir konkretaus API laukus; vien statuso sėkmei nepakanka. |
| 400 | Parametrų klaidos pranešimas. |
| 401 | Rakto ar API autentifikacijos pranešimas. |
| 403 | API prieigos pranešimas. Vietinė User/Admin rolė jo nepanaikina. |
| 404 | Bendras nerastų API duomenų pranešimas; Frankfurter – neprieinama valiutų pora. |
| 422 | Frankfurter poros užklausa negali būti įvykdyta; siūloma kita valiuta. |
| 429 | RateLimit kategorija, gerbiama Retry-After; ji gali būti sekundėmis arba HTTP data. |
| 503 | Serverio klaida; taip pat gerbiama Retry-After. |
| Kiti 5xx | Serverio klaida be automatinio kartojimo. |
| 3xx | Klaida, nes automatiniai peradresavimai išjungti. |
| Ryšio / kūno skaitymo klaida | Saugi Network išimtis be originalaus URL. |
| Netinkamas JSON / laukai | InvalidJson, nekaupiama talpykloje. |
| Pasibaigęs timeout | Timeout kategorija. |
| Naudotojo atšaukimas | OperationCanceledException; pasenęs rezultatas ignoruojamas. |

429 ir 503 be Retry-After naudoja 30 sek. laukimą prieš galimą kitą tinklo užklausą. Talpyklos skaitymas tinklo kvotos nenaudoja. DisplayMessage gali parodyti vietinį bandymo laiką, bet nerodo rakto, API klaidos kūno ar pilno URL.

Tikros užklausos į visus tris API sėkmingai patikrintos 8 etape per servisus; visa grafinė eiga patikrinta su valdomais atsakymais. Įrodymai ir konkretūs apribojimai – [PROJECT_PLAN.md](PROJECT_PLAN.md).
