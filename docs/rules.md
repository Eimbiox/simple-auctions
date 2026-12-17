# Auktionsregler

Vi använder **engelsk auktion**: man budar öppet, och det högsta budet vinner när tiden går ut.
Vi säljer **begagnad elektronik**.

## Användare
- Man registrerar sig med e-post och lösenord.
- E-posten fungerar som användarnamn. Det finns inget separat användarnamn.
- E-posten måste vara unik och giltig, högst 254 tecken. Den sparas med små bokstäver och utan mellanslag före och efter.
- Lösenord: minst 8 och högst 128 tecken.
- Registrering: `POST /api/users`. Ogiltig e-post eller ogiltigt lösenord ger 400. En e-post som redan finns ger 409. Lyckad registrering ger 201.
- Man loggar in med e-post och lösenord på `POST /api/auth/login`. Tom e-post eller tomt lösenord ger 400. Fel e-post eller fel lösenord ger 401.
- `GET /api/auth/login` visar vem som är inloggad. Ej inloggad 401.
- Man kan bara se sin egen användare: `GET /api/users/{id}` ger 401 om man inte är inloggad och 403 för någon annans id.
- `DELETE /api/auth/login` loggar ut både användare och admin och ger 204.
- Sessionen upphör efter 30 minuter utan aktivitet.
- E-post visas aldrig för andra användare.

## Roller
- Det finns två roller: användare och admin.
- Admin är en egen typ av konto och lagras i tabellen admins. Admin-konton skapas av oss i seed-skriptet. Det går inte att bli admin via API:et.
- Admin loggar in på en egen endpoint, `POST /api/admin/login`, med e-post och lösenord. Användare loggar in på `POST /api/auth/login`.
- Vid lyckad inloggning sparas `AdminId` i sessionen för admin och `UserId` för användare. Endpoints som kräver admin kontrollerar `AdminId`.
- Admin-login svarar `401` både när e-posten inte finns och när lösenordet är fel, så att det inte går att ta reda på vilka admin-konton som finns. Tom e-post eller tomt lösenord ger `400`.

## Auktioner
- Alla inloggade användare får skapa auktioner.
- En auktion måste ha namn, beskrivning, startpris, kategori och längd. Namnet får vara 1–200 tecken.
- Skapa: `POST /api/auctions`. Ej inloggad 401, ogiltiga fält 400, skapad 201. Säljaren tas från sessionen.
- Startpriset väljs av säljaren och måste vara minst 1 kr.
- Längden väljs av säljaren och måste vara 1–7 dagar.
- En ny auktion är **ej startad**. Den startar när säljaren trycker start.
  Då sätts starttiden till "nu" och sluttiden till starttid + längd. Alla tider lagras och skickas i UTC.
- Bara säljaren kan starta sin auktion, och den kan bara startas en gång.
- En avbruten auktion kan inte startas.
- Starta: `POST /api/auctions/{id}/start`. Ej inloggad 401, inte säljaren 403,
  finns inte 404, redan startad eller avbruten 400, startad 200.
- Kategorier: Mobiler, Datorer, Ljud, Spel, Kameror, Övrigt. Kategorin måste stämma exakt (stor bokstav först), annars 400.
- Egna auktioner: `GET /api/users/me/auctions` visar den inloggades auktioner, även ej startade, avslutade och avbrutna.
  Säljaren tas från sessionen, så man kan bara se sina egna. Ej inloggad 401, annars 200 (tom lista om man inte har några).
  Varje auktion visar sin status (NotStarted, Ongoing, Ended eller Cancelled). En pågående auktion visar högsta budet.
  En avslutad auktion visar slutpriset och vinnarens id. Ej startade och avbrutna auktioner visar inget bud och ingen vinnare.
- Auktioner man har budat på: `GET /api/users/me/bids` visar alla auktioner där den inloggade har lagt minst ett bud, även avslutade och avbrutna.
  Köparen tas från sessionen. Ej inloggad 401, annars 200 (tom lista om man inte har budat). Varje auktion finns med en gång, även om man har budat flera gånger.
  Status och högsta bud visas på samma sätt som för egna auktioner. Vinnarens id visas bara om man själv har vunnit, annars `null`.
  Egna auktioner räknas inte, eftersom man inte får buda på dem.

## Lista auktioner
- `GET /api/auctions` är öppen för alla, även utloggade.
- Listan visar bara pågående och avslutade auktioner. Ej startade och avbrutna visas aldrig här.
- Filter (frivilliga, går att kombinera):
  - `status`: `ongoing` (standard) eller `ended`.
  - `category`: en av kategorierna, exakt som vid skapande.
- Sortering med `sort`:
  - `ending` (standard): den som slutar först överst.
  - `price`: lägst aktuellt pris först.
  - `bids`: flest bud först.
- Ogiltigt värde på `status`, `category` eller `sort` ger 400.
- Varje auktion i listan visar id, namn, kategori, aktuellt pris (högsta bud, annars startpris), antal bud, sluttid och status. Vinnaren visas inte.

## Visa en auktion
- `GET /api/auctions/{id}` är öppen för alla, men ej startade och avbrutna auktioner visas bara för säljaren och admin (se [Status](#status)).
  Auktionen finns inte, eller man får inte se den: 404.
- Svaret visar auktionens fält, om den är avslutad (`ended`), aktuellt pris (`currentPrice`, högsta budet eller `null` utan bud),
  vinnare (`winnerId`, se [Status](#status)) och budhistoriken (`bids`).
- `GET /api/auctions/{id}/bids` visar bara budhistoriken.
- Budhistoriken sorteras med högsta budet först. Varje bud visar `amount`, `time` och `isMine` (om budet är den inloggades eget).
- Säljaren och admin ser pris och bud även på en avbruten auktion, men ingen vinnare.

## Status
| Status     | När                             | Vem ser den        |
|------------|---------------------------------|--------------------|
| Ej startad | Skapad men inte startad         | Säljaren och admin |
| Pågående   | Starttid ≤ nu < sluttid         | Alla               |
| Avslutad   | Nu ≥ sluttid                    | Alla               |
| Avbruten   | En admin har avbrutit auktionen | Säljaren och admin |

- `GET /api/auctions/{id}` ger 404 för den som inte får se auktionen. 403 skulle avslöja att den finns.
- `winnerId` i samma svar är `null` för alla utom säljaren och admin, och alltid `null` om auktionen inte är avslutad.

## Bud
- Lägg bud: `POST /api/auctions/{id}/bids` med `{ "amount": 120 }`. Lyckat bud ger 201. Auktionen finns inte: 404.
- Man måste vara inloggad för att buda.
- Man kan bara buda på pågående auktioner.
- Bud på en ej startad eller avbruten auktion ger 400 ("The auction is not ongoing."), även för den som inte får se auktionen.
  Bud-endpointen döljer alltså inte att auktionen finns, till skillnad från `GET /api/auctions/{id}` som ger 404. Det är ett medvetet beslut.
- Bud som kommer in exakt på sluttiden eller senare nekas.
- Beloppet måste anges. Saknas det ger det 400, det tolkas inte som 0.
- Beloppet måste vara större än 0, får ha högst två decimaler och vara högst 1 000 000 kr.
- Första budet måste vara minst lika stort som startpriset.
- Varje nytt bud måste vara minst **20 kr** högre än det högsta budet
  (högsta bud 100 kr → nästa bud minst 120 kr).
- Man kan inte buda om man redan har det högsta budet.
- Man kan inte buda på sin egen auktion.
- Budhistoriken visar bara belopp och tid. Budgivarna är anonyma, även efter avslut.
- Man kan se vilka av buden som är ens egna.
- Om ett bud bryter mot flera regler kontrolleras de i den här ordningen, och det första felet returneras:
  ogiltigt belopp (400), egen auktion (403), auktionen pågår inte (400), redan högsta budet (409), för lågt bud (400).

## Samtidiga bud
- Bud på samma auktion behandlas ett i taget. Om två bud kommer samtidigt
  kontrolleras det andra mot det första, så två lika stora bud kan inte uppstå.
- Skulle två bud ändå vara lika stora vinner det som sparades först.

## Vinnare
- Det högsta budet när tiden har gått ut vinner, och vinnaren betalar sitt eget bud.
- Om det bara finns ett bud vinner det budet.
- Om auktionen saknar bud finns det ingen vinnare.
- När auktionen är avslutad ser alla att den är avslutad och slutpriset.
- Vem som vann visas bara för säljaren (och admin).
- Vinnaren ser själv att hen har vunnit, i listan över auktioner hen har budat på.
- En avbruten auktion har ingen vinnare.

## Admin
- Admin ser alla auktioner i alla statusar.
- Admin kan avbryta en auktion som är ej startad eller pågående.
  En avslutad auktion kan inte avbrytas.
- Avbryt: `POST /api/admin/auctions/{id}/cancel`. Ej inloggad 401, inloggad som vanlig användare 403,
  finns inte 404, redan avbruten eller avslutad 400, avbruten 200.
- Buden på en avbruten auktion sparas men ger ingen vinnare.

## Statuskoder
| Situation                                                                         | Kod |
|-----------------------------------------------------------------------------------|-----|
| Inte inloggad                                                                     | 401 |
| Inloggad men saknar behörighet (inte admin, inte säljaren, bud på egen auktion)   | 403 |
| Data bryter mot en regel (för lågt bud, avslutad auktion, ogiltig längd)          | 400 |
| Auktionen eller användaren finns inte                                             | 404 |
| E-posten finns redan                                                              | 409 |
| Köparen har redan högsta budet och försöker buda igen                             | 409 |

## Avvikelser i nuvarande kod
Reglerna ovan beskriver hur det ska fungera. På `Dev` följer koden ännu inte reglerna i de här fallen:
- `GET /api/auctions/{id}/bids` visar budhistoriken även för ej startade och avbrutna auktioner, för alla.
  Enligt statustabellen ska bara säljaren och admin se dem. (`GET /api/auctions/{id}` följer regeln sedan PR #37.)
- Det finns ingen endpoint där admin ser alla auktioner i alla statusar.

## Möjliga förbättringar
- Planerat startdatum, så att säljaren kan välja när auktionen ska starta.
- Säljaren kan själv avbryta sin auktion, till exempel bara innan den har startat, så att budgivare inte drabbas.
