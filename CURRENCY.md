# Valiutų konvertavimas – 7 etapas

## Naudojimas

Prisijungę atverkite **Valiutos**. Pirmą kartą automatiškai įkeliamas Frankfurter palaikomų valiutų sąrašas. API rakto nereikia. Jei sąrašo gauti nepavyksta, naudokite **Įkelti valiutų sąrašą** pakartotiniam bandymui.

Pasirinkite **Iš valiutos**, **Į valiutą**, įveskite sumą ir spauskite **Konvertuoti**. Mygtukas **Apkeisti valiutas** sukeičia abu pasirinkimus, pvz., EUR → CAD tampa CAD → EUR, o įvestą sumą palieka nepakeistą. Ankstesnis rezultatas išvalomas ir vykstantis konvertavimas atšaukiamas; naujam rezultatui spauskite Konvertuoti. Mygtukas prieinamas tik pasirinkus abi valiutas ir neįkeliant sąrašo. Valiutos rodomos su kodu ir tiekėjo pateiktu pavadinimu. Leidžiama suma nuo 0 iki 1 000 000 000 000, iki 6 skaitmenų po kablelio arba taško. Tūkstančių skirtukai neleidžiami: rašykite `1000,50` arba `1000.50`, o ne `1 000,50`. Vienas skirtukas visada suprantamas kaip dešimtainis, nepriklausomai nuo Windows kultūros.

Pasirinkus šalį skiltyje **Šalys**, automatiškai parenkama viena iš Frankfurter palaikomų jos valiutų. Jei yra kelios, kitą galite pasirinkti rankiniu būdu. Nepalaikomos šalies valiutos aiškiai nurodomos; jei nepalaikoma nė viena, „Į valiutą“ paliekama nepasirinkta. Galite pasirinkti kitą iš sąrašo. Konvertuoti galima ir nepasirinkus šalies.

## API ir skaičiavimas

Integruotas [Frankfurter v2](https://frankfurter.dev/), dokumentacija tikrinta 2026-12-17:

```text
GET https://api.frankfurter.dev/v2/currencies
GET https://api.frankfurter.dev/v2/rate/EUR/USD
```

Viešas API nereikalauja rakto. Jo sąraše yra ir kitų aktyvų, todėl aplikacija palieka tik `type=currency` su trijų raidžių `iso_code`; metalai ir kriptovaliutos neįtraukiami. Sąrašo ir kurso DTO atskirti nuo programos modelių. Kursas turi atitikti prašytą porą, būti teigiamas ir turėti datą; netinkamas atsakymas į talpyklą nepatenka. Valiutos buvimas sąraše negarantuoja kiekvienos poros kurso prieinamumo – 404 / 422 atveju galima rinktis kitą valiutą.

Frankfurter neturi atskiro konvertavimo endpointo. Skaičiuoja CurrencyService:

```text
rezultatas = suma × kursas
```

Naudojamas decimal; galutinis skirtingų valiutų rezultatas apvalinamas iki dviejų skaitmenų su MidpointRounding.AwayFromZero. Pavyzdžiui, su testiniu 1.071 kursu 100 EUR tampa 107.10 USD. Tai programos rodymo taisyklė visoms valiutoms, o ne kiekvienos valiutos mažiausio piniginio vieneto apskaita. Perpildymas apdorojamas aiškiu pranešimu.

Vienodų valiutų atveju grąžinama visiškai ta pati suma, jos neapvalinant, su kursu 1. Kurso data nenurodoma ir kurso HTTP užklausa nesiunčiama. Palaikomų valiutų sąrašas prieš tai jau turi būti įkeltas.

Kurso data imama iš API `date` lauko, o ne programos laikrodžio. Frankfurter teikia referencinius kursus, kurie gali skirtis nuo banko ar keityklos pasiūlymo. Sąsajoje rodomas šis apribojimas ir šaltinis. Viešam API nėra dienos ar mėnesio kvotos, tačiau taikomas apsaugos nuo piktnaudžiavimo dažnio ribojimas; konkretaus skaitinio intervalo tiekėjas nenurodo.

## Patikimumas

Vienas CurrencyService pagrindiniame lange naudoja vieną RestApiClient: 1 val. atminties talpykla, 1 sek. klientinis intervalas, 15 sek. tinklo timeout. Valiutų sąrašas ir porų kursai kaupiami atskirais užklausos raktais. Keičiant tik sumą to paties kurso nereikia iš naujo gauti iš serverio. API pateiktos talpyklos antraštės gali sutrumpinti galiojimą.

Per dažnas siuntimas gali laukti intervalo ar Retry-After pabaigos asinchroniškai. Laukimą ir siuntimą galima atšaukti. Pakeitus sumą, valiutą ar šalį pasenęs rezultatas neberodomas. Perjungus skiltį darbas atšaukiamas, o atsijungus papildomai išvaloma suma ir pasirinkimas. Vieši kursai gali likti atminties talpykloje. Klientinis ribojimas nėra DDoS apsauga.

## Patikros

```powershell
& "$env:USERPROFILE\.dotnet\dotnet.exe" build .\TravelAssistant.sln
& "$env:USERPROFILE\.dotnet\dotnet.exe" run --project .\Tests\CurrencyChecks\CurrencyChecks.csproj
& "$env:USERPROFILE\.dotnet\dotnet.exe" run --project .\Tests\CurrencyChecks\CurrencyChecks.csproj -- --live
```

59 patikros su kontroliuojamais atsakymais apima tikslius skaičiavimo pavyzdžius, apvalinimą, perpildymą, sumos formatus, vienodas bei nepalaikomas valiutas, duomenų ir HTTP klaidas, talpyklą bei WPF pasirinkimą ir atšaukimą. Testai tikrų naudotojų failų nekeičia. Papildoma `--live` patikra siunčia dvi tikras HTTPS užklausas per CurrencyService; ji sėkmingai atlikta be API rakto. 8 etapo ApplicationChecks taip pat patikrino apkeitimo mygtuką, atvirkštinės poros kursą, bendrą sąsają bei darbą be interneto. Langų atvaizdai peržiūrėti; rankinė žmogaus sąveika tiesiogiai Rider ir skirtingi DPI nepatikrinti.
