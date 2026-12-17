# Šalies paieška – 5 etapas

## Konfigūravimas

REST Countries v5 reikalingas asmeninis API raktas. Jį gauti tiekėjo [registracijos puslapyje](https://restcountries.com/sign-up). Rider projekto paleidimo konfigūracijos aplinkos kintamuosiuose pridėti `RESTCOUNTRIES_API_KEY` su savo reikšme. Konfigūracijos su tikru raktu neįkelti į Git. Jei kintamasis nustatomas Windows naudotojo aplinkoje, iš naujo paleisti Rider ir programą. Tikro rakto nesiųsti pokalbyje ir nerašyti į projekto failus.

Kai kintamojo nėra, paspaudus Ieškoti rodomas konfigūravimo paaiškinimas. Programa pati nenustato rakto ir nepersijungia į demonstraciją.

Po prisijungimo atverti **Šalys**, įvesti, pavyzdžiui, `Lithuania`, `Canada` arba `land`, spausti **Ieškoti** arba Enter. Pasirinkus rezultatą rodomi pavadinimai, šalies kodas, regionas, gyventojų skaičius, sostinės, jų koordinatės ir valiutos. Ieškoma tik sąraše rodomame `names.common` pavadinime pagal jo dalį, nepaisant raidžių dydžio. Alternatyvūs, vietiniai ir oficialūs pavadinimai paieškoje nedalyvauja; lietuviškų vertimų paieška negarantuojama. Galima gauti kelis rezultatus. Jei jų daugiau nei 100, reikia patikslinti pavadinimą; automatinio visų puslapių atsisiuntimo nėra.

## API ir programos eiga

Oficialūs šaltiniai, tikrinti 2026-12-17: [Countries API](https://restcountries.com/docs/countries) ir [bendros prieigos taisyklės](https://restcountries.com/docs). v3.1 endpointo tiesioginė patikra pateikė nebepalaikomos versijos klaidą. Pasirinktas v5 pavadinimų endpointas:

```text
GET https://api.restcountries.com/countries/v5/names.common?q=Lithuania&limit=100&offset=0&response_fields=names,codes,capitals,region,population,currencies
Authorization: Bearer <raktas iš aplinkos kintamojo>
```

Raktas nesiunčiamas URL. `q` koduojamas Uri.EscapeDataString, tad naudotojo įvestas `&` negali pridėti kito parametro. Įvestis ribojama iki 2–80 simbolių, turi turėti raidę ir neturėti valdymo simbolių.

CountryService atvaizduoja išorinį `data.objects` JSON apvalkalą į Country modelius. `data.meta` naudojamas papildomų rezultatų požymiui. Tuščias objects reiškia nerastą šalį. Trūkstamas šalies pavadinimas yra atsakymo klaida. Nežinomas ar netinkamas dviejų raidžių kodas saugomas kaip null ir rodomas „Duomenų nėra“ – vienas nepilnas teritorijos įrašas neatmeta viso sąrašo. Tinkami kodai normalizuojami į didžiąsias raides. Sostinės, valiutos, populiacijos ir regiono duomenų nebuvimas paieškos nenutraukia. HTTP 200 su klaidos apvalkalu atmetamas prieš talpyklą. 404 lieka API klaida, nes šioje versijoje tai gali reikšti netinkamą endpointą, o ne tuščią paiešką.

Sostinės turi atskirus pavadinimus ir koordinates; pagrindinė rodoma pirmoji. Jei koordinačių nėra ar jos netelpa geografinėse ribose, saugoma null. Šalies centro koordinatės sostinei nepakeičia. Pasirinkta šalis perduodama WeatherService naudojančiai orų skilčiai ir valiutų skilčiai.

Naudojamas bendras RestApiClient: 24 val. talpykla, 1 sek. intervalas, 15 sek. timeout. Dokumentuojamas tiekėjo srauto limitas – 20 užklausų per 10 sek., Free plano mėnesinė kvota – 1000; talpykla leidžiama iki 3 dienų. Aplikacija mėnesinės kvotos neskaičiuoja, o 403 / 429 rodo kaip API klaidas. Vienas CountryService išlaikomas per visą pagrindinio lango gyvavimą.

CountriesView per LatestRequest atšaukia darbą pakeitus įvestį, paspaudus Atšaukti arba perjungus skiltį. Kiekvienas rezultatas tikrinamas pagal užklausos versiją. Paieškos mygtukas vykdymo metu išjungiamas. Atsijungiant išvaloma paieška ir pasirinkta šalis. Perjungus skiltį jau užbaigtas pasirinkimas lieka, kad vėliau galėtų būti panaudotas orams ir valiutoms.

## Patikros ir demonstracijos ribos

```powershell
& "$env:USERPROFILE\.dotnet\dotnet.exe" build .\TravelAssistant.sln
& "$env:USERPROFILE\.dotnet\dotnet.exe" run --project .\Tests\CountryChecks\CountryChecks.csproj
```

45 automatinės patikros nesiunčia tinklo užklausų ir nekeičia naudotojų failų. Tikrinami JSON, URL kodavimas, talpykla, klaidos, nepilni duomenys, mišrus rezultatų sąrašas be kai kurių kodų, paieškos apribojimas names.common lauku ir WPF valdikliai. WPF scenarijus paleidžia nematomą testinį langą ir tikrina paiešką, pasirinkimą bei atšaukimą. Tai neatstoja rankinės išdėstymo peržiūros.

Papildomai, jau turint nustatytą RESTCOUNTRIES_API_KEY, galima vykdyti tikrą užklausą:

```powershell
& "$env:USERPROFILE\.dotnet\dotnet.exe" run --project .\Tests\CountryChecks\CountryChecks.csproj -- --live
```

5 etape API pasiektas su tiekėjo viešu demonstraciniu raktu; gautas Canada / Ottawa pavyzdys ir patikrinta C# deserializacija. Demonstracija pateikia pavyzdį nepriklausomai nuo q. `data._demo` atpažįstamas ir sąsajoje aiškiai pažymimas. Viešas demonstracinis raktas į kodą neįrašytas. 8 etape naudotojo sukonfigūruotu asmeniniu raktu per CountryService sėkmingai gautas tikras Lithuania rezultatas, kuris panaudotas orų bei valiutų užklausoms. Išsamūs patikrų rezultatai – PROJECT_PLAN.md.
