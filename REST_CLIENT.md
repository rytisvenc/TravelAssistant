# Bendras REST klientas – 4 etapas

RestApiClient skirtas viešiems kelionių duomenims gauti GET užklausomis. Jis sukurtas 4 etape; naudojamas CountryService, WeatherService ir CurrencyService.

## Užklausos eiga

1. Tikrinamas HTTPS adresas ir jo priklausymas sukonfigūruotam serveriui.
2. Apskaičiuojamas talpyklos raktas iš URL, atsakymo tipo ir autorizacijos. Rakte laikoma SHA256 maiša, o ne URL su API raktu.
3. SemaphoreSlim užtikrina vienos užklausos vykdymą tam API klientui. Laukimas atšaukiamas naudotojo CancellationToken; tinklo timeout skaičiuojamas tik pradėjus siuntimą.
4. Galiojantis talpyklos įrašas grąžinamas be tinklo užklausos. Jei jo nėra, tikrinamas minimalus intervalas ir ankstesnis Retry-After laukimas. Pagal pasirinktą režimą grąžinama vietinė klaida arba asinchroniškai palaukiama prieš siuntimą, neužblokuojant sąsajos.
5. Užklausa siunčiama bendru HttpClient; timeout ir naudotojo atšaukimas apima tiek antraštes, tiek JSON kūno skaitymą.
6. Sėkmingas JSON deserializuojamas. Tik tinkamas, ne null atsakymas dedamas į atminties talpyklą, jei tai leidžia HTTP talpyklos antraštės. Klaidos nekaupiamos.

Kiekvienam API servisui kurti ir pakartotinai naudoti **vieną RestApiClient egzempliorių** su jo baziniu adresu ir ApiRequestOptions. Naujas klientas kiekvienam veiksmui prarastų ankstesnį ribojimą ir talpyklą. HttpClient yra bendras visiems klientams; jo gyvavimo trukmės sprendimas atitinka [Microsoft HttpClient gaires](https://learn.microsoft.com/en-us/dotnet/fundamentals/networking/http/httpclient-guidelines).

ApiRequestOptions.Countries, Weather ir Currency pateikia atitinkamai 24 val., 10 min. ir 1 val. talpyklos TTL. Visų pradinis intervalas – 1 sek., užklausos timeout – 15 sek. Tai aplikacijos nuostatos, o ne tiekėjų garantuojamos kvotos; prieš integruojant jas reikia suderinti su realiu API planu. Nuostatos perduodamos klientui, todėl jas galima keisti nekeičiant bendros vykdymo logikos.

## Klaidos ir saugumas

ApiException pateikia Kind, saugų lietuvišką Message, HTTP StatusCode ir RetryAt, kai tai taikoma. Apdorojami 400, 401, 403, 404, 429, 5xx ir kiti nesėkmingi statusai. 429 ir 503 atveju gerbiama Retry-After antraštė; jai nesant taikomas 30 sek. laukimas. Pasibaigus laukimui naudotojas gali bandyti dar kartą; klientas pats užklausos nekartoja. Automatiniai peradresavimai išjungti; 3xx laikomas nesėkmingu atsakymu.

Naudotojo atšaukimas išlieka OperationCanceledException; jo sąsajoje paprastai nereikia rodyti kaip klaidos. ApiException.Timeout reiškia viršytą užklausos laiką. Ryšio ir JSON klaidos turi atskiras kategorijas. HTTP klaidos kūnas, pilnas URL ir originalios tinklo išimtys sąsajai neperduodami, nes juose gali būti API raktas.

6 etape pridėtas pasirenkamas `waitForRateLimit=true`. WeatherService jį naudoja, kad geokodavimas ir orai galėtų sekti vienas po kito laikydamiesi bendro limito. Užklausa prieš siuntimą asinchroniškai palaukia vietinio intervalo ar ankstesnio Retry-After pabaigos. Tai nėra HTTP atsakymo automatinis kartojimas; jau gavus HTTP klaidą ji grąžinama naudotojui. Laukimas atšaukiamas CancellationToken ir neįskaičiuojamas į tinklo timeout. Kiti klientai pagal nutylėjimą ir toliau gauna vietinę ribojimo klaidą iškart.

Talpykla skirta viešiems šalių, orų ir kursų duomenims. Nenaudoti jos prisijungimo duomenims, slaptažodžiams ar API rakto saugojimui. Rezultatų objektai grąžinami iš talpyklos pakartotinai, todėl būsimuose modeliuose naudoti nekintamus duomenis arba jų nemodifikuoti. Iki 100 įrašų ribojimas nėra bendro baitų kiekio limitas. Tai paprasta aplikacijos talpykla, ne visavertė HTTP tarpinė talpykla: no-store ir no-cache nekaupiami, max-age ir Age trumpina TTL, ETag ir sąlyginės užklausos šiame projekte nerealizuotos.

Trūkstamų JSON laukų privalomumą reikia nurodyti DTO `required` nariais arba patikrinti konkrečiame servise. GetJsonAsync priima pasirenkamą `validate` funkciją, kuri tikrina atsakymą prieš įrašant į talpyklą ir prieš grąžinant jos įrašą. CountryService taip atmeta ir HTTP 200 atsakymus su klaidos apvalkalu. Bendras klientas negali žinoti, ar konkreti šalis turi turėti sostinę. Jo JSON klaidų patikrose naudojamas modelis su required lauku.

Klientinis ribojimas galioja tik vienam API kliento egzemplioriui viename programos procese. Kitos programos kopijos turi savo būseną. Tai nėra visavertė DDoS apsauga. API raktai skaitomi iš aplinkos kintamųjų; vien klientinė aplikacija negali visiškai paslėpti rakto nuo kompiuterį kontroliuojančio asmens.

## Krovimo būsena ir atšaukimas

LatestRequest naudoti iš WPF sąsajos gijos. Begin atšaukia ankstesnę užklausą ir grąžina jos naują versiją bei token. Token perduoti GetJsonAsync. Prieš rodant rezultatą ar klaidą patikrinti IsCurrent(version). Finally bloke kviesti Complete(version): pasenusios užklausos pabaiga naujo krovimo neišjungia. IsBusy naudoti krovimo tekstui ir veiksmų prieinamumui atnaujinti. Atsijungiant ar uždarant skiltį kviesti Cancel arba Dispose.

5 etape LatestRequest prijungtas prie CountriesView: krovimo būsenos, paieškos atšaukimo ir atsakymo aktualumo tikrinimo. Perjungus skiltį aktyvi paieška atšaukiama; atsijungiant papildomai išvalomas pasirinkimas.

## Patikros

```powershell
& "$env:USERPROFILE\.dotnet\dotnet.exe" build .\TravelAssistant.sln
& "$env:USERPROFILE\.dotnet\dotnet.exe" run --project .\Tests\RestApiChecks\RestApiChecks.csproj
```

67 patikros naudoja kontroliuojamą HttpMessageHandler, testinį example.test adresą ir valdomą laiką. Tikras serveris nepaleidžiamas, tikros tinklo užklausos nesiunčiamos ir API raktų nereikia. Patikrinami talpyklos raktai bei TTL, lygiagrečių užklausų apdorojimas, limitų atskyrimas, HTTP klaidos, Retry-After, ryšio klaidos, timeout (įskaitant kūno skaitymą), atšaukimas, JSON klaidos ir pasenusio atsakymo atmetimo būsena.
