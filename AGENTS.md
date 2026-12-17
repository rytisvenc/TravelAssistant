# TravelAssistant – projekto reikalavimai ir darbo taisyklės

## Tikslas ir apimtis

- Universitetinis inžinerinis projektas: klientinė kelionių informacijos aplikacija, naudojanti REST API technologijas; siekiamas maksimalus 8 balų įvertinimas pagal pasirinktą apimtį. Be vertinimo rubrikos įvertinimas negarantuojamas.
- Projekto pavadinimas: TravelAssistant.
- Naudotojas pasirenka arba suranda šalį, peržiūri jos informaciją, sostinės orus ir konvertuoja valiutas.
- Kuriama tik klientinė Windows aplikacija. Nekurti nuosavo backend, REST API serverio ar duomenų bazės serverio.
- Integruoti bent tris skirtingus egzistuojančius REST API: REST Countries (https://restcountries.com/), OpenWeather (https://openweathermap.org/api) ir Frankfurter (https://frankfurter.dev/).
- Projektas turi būti nesudėtingas, suprantamas ir lengvai paaiškinamas gynimo metu.

## Technologijos ir struktūra

- JetBrains Rider, C#, WPF Application, XAML.
- Naudoti .NET 10 ir net10.0-windows pagal naujausią naudotojo sprendimą. SDK 10.0.405 rastas C:\Users\Rytis\.dotnet; numatytasis PATH dotnet nurodo kitą diegimą, todėl tikrinimui naudoti pilną .NET 10 dotnet.exe kelią.
- HttpClient REST užklausoms; System.Text.Json JSON deserializacijai; async/await asinchroniniam darbui.
- Naudoti kuo mažiau išorinių bibliotekų; pirmenybė standartinėms .NET priemonėms.
- Nenaudoti ASP.NET Core, Docker, Entity Framework ar papildomo backend.
- Pagrindiniai katalogai aplikacijos projekte: Models/, Services/, Security/, Views/.
- Vietiniams naudotojams numatyti JSON failą naudotojo LocalApplicationData kataloge; tai nėra duomenų bazės serveris. Nesaugoti naudotojų duomenų repozitorijoje.
- Neperkrauti architektūros: paprastos atsakomybes atskiriančios klasės, nedidelė WPF sąsaja, jokių nereikalingų sistemų ar karkasų.

## Funkcionalumas

- Vietinė naudotojo registracija, prisijungimas ir atsijungimas.
- Rolės Admin ir User; registracija pagal nutylėjimą sukuria User.
- User gali ieškoti šalies, peržiūrėti jos informaciją bei sostinės orus ir konvertuoti valiutas.
- Paprasta Admin funkcija: vietinių naudotojų sąrašas ir rolių valdymas. Patikrinti rolę ir operaciją vykdančioje klasėje, ne vien slepiant sąsajos mygtuką.
- Pirmojo administratoriaus sukūrimo tvarką aiškiai dokumentuoti; nenaudoti kode įrašytų prisijungimo duomenų ir neleisti įprastai registracijai pasirinkti Admin.
- Paprasta, tvarkinga grafinė sąsaja lietuvių kalba, su krovimo būsena ir suprantamais klaidų pranešimais.

## Privalomas saugumas ir patikimumas

- Tik HTTPS komunikacija; neišjungti TLS sertifikatų tikrinimo.
- Slaptažodžius įvesti per PasswordBox; jų nerodyti ir nerašyti į žurnalus.
- Slaptažodžius saugoti kaip PBKDF2 maišas su kiekvienam naudotojui atskiru kriptografiškai atsitiktiniu salt. Išsaugoti algoritmo parametrus (iteracijas, maišos algoritmą, versiją); palyginti pastoviu laiku. Parametrus pagrįsti prieš realizaciją.
- Vietinė autentifikacija ir autorizacija pagal roles; prisijungimo sesija atmintyje, atsijungiant išvaloma.
- API raktų nerašyti į kodą ar Git repozitoriją. Paprasčiausias numatytas būdas – aplinkos kintamieji; dokumentuoti konfigūravimą be tikrų raktų. Nerodyti URL su raktu klaidų pranešimuose ar žurnaluose.
- Klientinis užklausų dažnio ribojimas kiekvienam API; gerbti 429 ir Retry-After, vengti automatinio pakartojimo ciklų.
- API atsakymų talpykla su galiojimo laiku ir aiškiu užklausos raktu; slaptažodžių ir API raktų talpykloje nelaikyti.
- Validuoti naudotojo vardą, slaptažodį, paieškos tekstą, valiutų kodus ir sumą. URL parametrus koduoti, sumoms naudoti decimal ir apgalvotą kultūros tvarkymą.
- Apdoroti HTTP statusus ir klaidas, įskaitant 400, 401, 403, 404, 429 ir 5xx, ryšio nebuvimą, netinkamą JSON ir trūkstamus laukus.
- Nustatyti užklausų timeout, naudoti atšaukimą; neužblokuoti WPF sąsajos sinchroniniu laukimu (.Result / .Wait()).
- Pakartotinai naudoti HttpClient; apsaugoti nuo pasikartojančių lygiagrečių užklausų ir pasenusio atsakymo rodymo pakeitus šalį.
- Aiškiai dokumentuoti: vietinė autentifikacija ir autorizacija nėra lygiavertės serveriniam prieigos valdymui. Vietinius failus ar programą kontroliuojantis asmuo gali pakeisti roles arba apeiti patikras.
- Aiškiai dokumentuoti: klientinis Rate Limiting nėra visavertė DDoS apsauga; jis veikia tik šioje aplikacijoje.
- Aiškiai dokumentuoti: vien klientinėje aplikacijoje API raktas negali būti visiškai paslėptas nuo kompiuterį kontroliuojančio asmens. Aplinkos kintamasis saugo nuo atsitiktinio rakto įkėlimo į kodą, tačiau nėra serverinė paslapties apsauga.

## Programavimo ir darbo eiga

- Atsakymai, paaiškinimai ir svarbiausių funkcijų komentarai – lietuviškai. Kintamųjų, klasių ir metodų pavadinimai – angliškai.
- Laikytis C# principų: aiškūs pavadinimai, nedidelės klasės ir metodai, atskirtos atsakomybės, nullable reikšmių apdorojimas, be perteklinio abstraktumo.
- Prieš kiekvieno API integraciją patikrinti aktualią oficialią dokumentaciją: versiją, URL, autentifikaciją, laukus, kvotas ir atsakymus. Neprisiimti, kad seni pavyzdžiai tebėra galiojantys.
- Šalis gali neturėti sostinės, turėti kelias sostines ar valiutas; valiuta gali būti nepalaikoma kursų tiekėjo. Šias būsenas rodyti suprantamai.
- Projektą realizuoti etapais pagal PROJECT_PLAN.md. Po kiekvieno užbaigto etapo atnaujinti kontrolinį sąrašą, patikrinti kompiliavimą, įrašyti rezultatą ir trumpai paaiškinti realizuotą dalį bei jos patikrą.
- Vykdyti etapui tinkamus funkcinius patikrinimus; saugumo ir skaičiavimo logikai taikyti prasmingas patikras, nekurti perteklinių testų vien dėl kiekio.
- Naudotojas patvirtino 8 etapą ir leido realizuoti 9 etapą. 9 etapo dokumentacija parengta; tolesnius pakeitimus vykdyti pagal naujus naudotojo prašymus. Išsaugoti plane nurodytus patikrų apribojimus ir nevadinti automatinių patikrų neatlikta rankine žmogaus peržiūra.

## Pasiruošimas gynimui

Dokumentuoti ir mokėti paaiškinti REST architektūrą, client-server architecture, statelessness, cacheability, layered system, uniform interface, HTTP metodus, URL sandarą, resursus ir jų reprezentacijas, JSON, HTTP statusų kodus, autentifikaciją ir autorizaciją. Susieti teoriją su realiomis aplikacijos GET užklausomis; paaiškinti POST, PUT, PATCH ir DELETE teoriškai, nekuriant savo serverio vien šiems metodams parodyti. Atskirti vietinę prisijungimo sesiją nuo išorinių API užklausų statelessness ir aplikacijos talpyklą nuo HTTP talpyklos taisyklių.
