# Sostinės orai – 6 etapas

## Konfigūravimas ir naudojimas

Naudojamas atskiras OpenWeather raktas. Rider pasirinkite **Run → Edit Configurations → TravelAssistant → Environment variables** ir pridėkite `OPENWEATHER_API_KEY` su savo reikšme. Esamą `RESTCOUNTRIES_API_KEY` palikite – jo reikia šalių paieškai. Rakto nerašykite į C# ar .csproj failus, o paleidimo konfigūracijos su paslaptimis nepublikuokite. Iš naujo paleiskite programą.

Prisijunkite, skiltyje **Šalys** suraskite šalį ir pasirinkite ją iš sąrašo. Atverkite **Orai**, pasirinkite sostinę (jeigu yra kelios) ir spauskite **Rodyti orus**. Rodoma temperatūra °C, orų aprašymas, drėgmė %, vėjo greitis m/s, API duomenų laikas UTC ir API grąžintos vietovės pavadinimas. Duomenų laikas yra orų stebėjimo laikas, o ne mygtuko paspaudimo laikas. API vietovės pavadinimas gali skirtis nuo pasirinktos sostinės dėl artimiausio taško duomenų.

Be šalies ar sostinės duomenų mygtukas neveikia. Jei rakto nėra, pateikiamas konfigūravimo paaiškinimas. 401 rodo nepateiktą, netinkamą arba dar neveikiantį raktą; 403 – neprieinamą prieigą, 429 – viršytą limitą. Programa pati neprenumeruoja papildomų paslaugų ir mokėjimų neatlieka.

## Užklausos ir saugumas

Oficialūs šaltiniai: [Current Weather](https://openweathermap.org/api/current), [Geocoding](https://openweathermap.org/api/geocoding-api), [planai](https://openweathermap.org/price), tikrinti 2026-12-17. Current Weather palaiko `units=metric` ir `lang=lt`. Viešame plane nurodyta 60 užklausų/min. ir 1 000 000/mėn.; konkretaus rakto prieigą reikia patikrinti jo paskyroje.

```text
GET https://api.openweathermap.org/data/2.5/weather?lat=54.68&lon=25.28&units=metric&lang=lt&appid=<raktas iš aplinkos>
```

Koordinatės imamos iš pasirinktos sostinės. Jei jų nėra, naudojamas geokodavimas:

```text
GET https://api.openweathermap.org/geo/1.0/direct?q=Vilnius%2CLT&limit=5&appid=<raktas iš aplinkos>
```

Geokodavimo rezultatas priimamas tik jei sutampa šalies kodas ir lieka viena tinkama vietovė. Jei vietų nerasta arba kelios vietos lieka nevienareikšmės, pateikiamas paaiškinimas, o atsitiktinė vieta nepasirenkama. Jei šalies kodo nėra, bet sostinė turi koordinates, orai vis tiek gaunami pagal jas. Jei nėra nei kodo, nei koordinačių, geokodavimas nevykdomas ir rodoma aiški priežastis. Šalies centro koordinatės nenaudojamos. Koordinatės tikrinamos pagal geografines ribas ir siunčiamos nepriklausomai nuo Windows skaičių formato.

Vienas WeatherService ir RestApiClient išlaikomi per pagrindinio lango gyvavimą. Geokodavimas ir orai dalijasi dažnio ribojimu. Naudojama 10 min. atminties talpykla, 1 sek. intervalas ir 15 sek. tinklo timeout. Jei reikia palaukti intervalo ar ankstesnio Retry-After pabaigos, laukiama asinchroniškai su galimybe atšaukti. Nesėkminga HTTP užklausa automatiškai nekartojama. Aplikacija mėnesinės kvotos neskaičiuoja.

OpenWeather reikalauja appid užklausos parametro, todėl URL jo reikšmė yra tik vykdomos užklausos metu. Klaidos pranešime ar žurnaluose pilno URL nėra; talpyklos indeksas yra maiša. Aplinkos kintamasis apsaugo nuo rakto įrašymo į repozitoriją, tačiau nepaslepia jo nuo kompiuterį kontroliuojančio asmens. Klientinis ribojimas nėra DDoS apsauga.

WeatherService tikrina orų atsakymo kodą, būtinus laukus, drėgmės ribas, vėjo reikšmę ir laiko konvertavimo galimybę prieš talpyklą. Trūkstamos reikšmės nevirsta klaidingais nuliais. Sąsaja per LatestRequest atšaukia užklausą pakeitus šalį ar sostinę, atsijungus arba perjungus skiltį; pasenę rezultatai neberodomi. Užbaigti rezultatai perjungus skiltį išlieka, kol nepasikeičia pasirinkimas ar sesija.

## Patikros

```powershell
& "$env:USERPROFILE\.dotnet\dotnet.exe" build .\TravelAssistant.sln
& "$env:USERPROFILE\.dotnet\dotnet.exe" run --project .\Tests\WeatherChecks\WeatherChecks.csproj
```

47 patikros naudoja kontroliuojamus HTTP atsakymus ir nematomą WPF langą; tikri API raktai ir naudotojų failai nenaudojami. Tikrinami duomenys ir vienetai, koordinatės, geokodavimo šalies atitikimas, nevienareikšmiškumas, talpykla, klaidos, intervalo laukimas, atšaukimas ir grafiniai valdikliai. Patikrinta ir tai, kad be šalies kodo galima naudoti žinomas sostinės koordinates, o be kodo ir koordinačių geokodavimas nevykdomas.

Papildomai, nustačius raktą **terminalo proceso aplinkoje**, galima paleisti tikrą užklausą Vilniaus koordinatėms:

```powershell
& "$env:USERPROFILE\.dotnet\dotnet.exe" run --project .\Tests\WeatherChecks\WeatherChecks.csproj -- --live
```

Tik Rider programos paleidimo konfigūracijoje nustatytas kintamasis automatiškai neperduodamas Rider terminalui. Po 6 etapo naudotojo prašymu raktas patikrintas iš vietinės Rider konfigūracijos – gautas HTTP 200 Vilniaus koordinatėms. 8 etape dar kartą sėkmingai patikrinta tikra trijų API grandinė per servisus. Rakto reikšmė nerodyta ir nekeista. Visa WPF eiga tikrinta su kontroliuojamais atsakymais, langų atvaizdai vizualiai peržiūrėti; rankinė žmogaus sąveika Rider ir skirtingi DPI nepatikrinti.
