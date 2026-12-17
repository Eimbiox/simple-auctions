# Testmanus – bud

Ansvarig: Ibuzor

Manusen kommer från den utforskande testningen av bud (se `docs/utforskande-ibuzor.md`). De är automatiserade i Postman-samlingen `Simple Auctions: bids` (`tests/postman/bids.postman_collection.json`) och körs med Newman. Varje rad nedan motsvarar ett anrop i samlingen. Reglerna står i `docs/rules.md`.

## Innehåll
1. [Förberedelser](#forberedelser)
2. [Giltigt bud och högstbjudande](#giltigt-bud) – köpare
3. [Eget bud och obehörig](#eget-bud) – säljare och utloggad
4. [Beloppsregler](#beloppsregler) – köpare
5. [Auktionens status](#status) – köpare
6. [Samtidiga bud](#samtidiga-bud) – integrationstest
7. [Tester på andra nivåer](#nivaer)

## Gemensamma förutsättningar
- API:et körs enligt README på `http://localhost:5000`, mot testdatabasen från `Database/test-script.sql`.
- Anropen skickas i Postman (eller Newman). Body är JSON.
- Samlingen använder två adresser för två separata inloggningar: `localhost` är säljaren och `127.0.0.1` är köparen. Det ger varje roll en egen cookie, så de kan vara inloggade samtidigt.
- Samlingen är gjord för en färsk databas. Kör den om mot en databas där användarna redan finns går också bra (409 godtas vid registrering), men budhistoriken från en tidigare körning kan då påverka B01 och B02. Använd därför en ny auktion för varje körning (samlingen skapar en själv).

<a id="forberedelser"></a>

## 1. Förberedelser (körs först i samlingen)

| ID | Steg | Anrop | Förväntat |
|---|---|---|---|
| S-01 | Skapa säljare | `POST /api/users` på `localhost`, `seller@example.test` / `DemoPassword123!` | 201 eller 409 (finns redan) |
| S-02 | Skapa köpare | `POST /api/users` på `127.0.0.1`, `buyer@example.test` / `DemoPassword123!` | 201 eller 409 |
| S-03 | Logga in säljaren | `POST /api/auth/login` på `localhost` | 200 |
| S-04 | Logga in köparen | `POST /api/auth/login` på `127.0.0.1` | 200 |
| S-05 | Skapa auktion som säljaren | `POST /api/auctions`: namn "Testauktion", startpris 100, kategori "Övrigt", 7 dagar. Anteckna `id` som `auctionId`. | 201 |
| S-06 | Starta auktionen som säljaren | `POST /api/auctions/{auctionId}/start` | 200, `startTime` och `endTime` är satta |

<a id="giltigt-bud"></a>

## 2. Giltigt bud och högstbjudande (`POST /api/auctions/{id}/bids`)

Förutsättning: S-01 till S-06 är gjorda. Köparen är inloggad.

| ID | Testfall | Testdata (body) | Förväntat | Faktiskt |
|---|---|---|---|---|
| B01 | Giltigt första bud på startpris 100 | `{"amount": 120.00}` | 201 | 201 ✅ |
| B02 | Samma köpare budar igen medan hen leder (fynd 1) | `{"amount": 140.00}` | 409, meddelandet innehåller "already have the highest bid" | 409 ✅ |

<a id="eget-bud"></a>

## 3. Eget bud och obehörig

| ID | Testfall | Steg | Förväntat | Faktiskt |
|---|---|---|---|---|
| B03 | Säljaren budar på sin egen auktion (fynd 2) | Som säljaren (`localhost`): `{"amount": 140.00}` | 403 | 403 ✅ |
| B09 | Utloggad köpare budar (fall 3) | `DELETE /api/auth/login` på `127.0.0.1`, sedan `{"amount": 200}` | 401 (utloggningen ger 204) | 401 ✅ |

<a id="beloppsregler"></a>

## 4. Beloppsregler (köparen inloggad, auktionen pågår)

| ID | Testfall | Testdata (body) | Förväntat | Faktiskt |
|---|---|---|---|---|
| B04 | Tre decimaler | `{"amount": 120.005}` | 400 | 400 ✅ |
| B05 | Över maxbeloppet 1 000 000 (gränsvärde, fynd 3) | `{"amount": 1000000.01}` | 400 | 400 ✅ |
| B07a | Belopp noll (fynd 5) | `{"amount": 0}` | 400 | 400 ✅ |
| B07b | Negativt belopp (fynd 5) | `{"amount": -5}` | 400 | 400 ✅ |
| B08 | Saknat `amount` (fynd 6) | `{}` | 400, meddelandet är exakt "Amount is required." | 400 ✅ |

<a id="status"></a>

## 5. Auktionens status

| ID | Testfall | Steg | Förväntat | Faktiskt |
|---|---|---|---|---|
| B06 | Auktionen finns inte | `POST /api/auctions/99999/bids`, `{"amount": 120.00}` | 404 | 404 ✅ |
| B10 | Auktionen är inte startad (fynd 4) | Som säljaren: skapa en andra auktion och starta den inte. Anteckna `id` som `unstartedAuctionId`. Som köparen: `{"amount": 120.00}` på den. | 400, meddelandet innehåller "not ongoing" | 400 ✅ |
| H03 | Budhistorik på ej startad auktion, köparen | Som köparen: `GET /api/auctions/{unstartedAuctionId}/bids` | 404 (köparen får inte se auktionen) | 404 ✅ (200 före åtgärden) |
| H04 | Budhistorik på ej startad auktion, säljaren | Som säljaren: `GET /api/auctions/{unstartedAuctionId}/bids` | 200 och en tom lista | 200 ✅ |
| H05 | Budhistorik på ej startad auktion, utloggad | Efter "Log out Buyer" och B09: `GET /api/auctions/{unstartedAuctionId}/bids` på `127.0.0.1` | 404 | 404 ✅ (200 före åtgärden) |

B10 ger 400 och inte 404, fast köparen inte får se auktionen. Det är ett beslut, se `docs/rules.md` under Bud.

<a id="samtidiga-bud"></a>

## 6. Samtidiga bud (fynd 7)

Samtidighet går inte att testa pålitligt med ett enda Postman-anrop i taget, så den testas som ett integrationstest mot den riktiga testdatabasen:

| ID | Testfall | Förväntat | Faktiskt |
|---|---|---|---|
| C-01 | 30 köpare lägger samma bud samtidigt, fem omgångar (`CreateAsync_SavesOnlyOneBid_WhenManyBuyersBidSimultaneously`) | Exakt ett bud sparas per omgång. Övriga får `TooLow`. | Grönt ✅ (rött före åtgärden) |

Kvarvarande risk: testet bygger på timing och bevisar inte att en race aldrig kan inträffa. Det kräver många budgivare och flera omgångar för att vara rött utan radlåset. Låset (`SELECT ... FOR UPDATE` på auktionsraden i en transaktion) är det som förhindrar problemet.

<a id="nivaer"></a>

## 7. Tester på andra nivåer

Alla fynd har ett rött test först (TDD). Fullständig lista per fynd finns i `docs/utforskande-ibuzor.md`, avsnittet "Tester per fynd". Kort:

| Nivå | Var | Täcker |
|---|---|---|
| Enhet | `tests/SimpleAuctions.UnitTests/Bids` (`BidTests`, `BidCheckTests`) | Beloppsregler (`Validate`) och budreglerna (`Check`): eget bud, ej pågående, startpris, +20 kr, högstbjudande. Klockan skickas in, så gränsvärden vid sluttid går att testa. |
| Integration | `tests/SimpleAuctions.IntegrationTests/Bids` | `BidRepository` mot riktig MySQL: sparar eller sparar inte, radlås vid samtidiga bud. |
| API | `tests/postman/bids.postman_collection.json` (Newman) | Statuskoder och felmeddelanden enligt tabellerna ovan. |

## Sammanfattning av körning
Newman 2026-12-08: 19 requests, 23 assertions, 0 failed. Newman 2026-12-17 med H03–H05: 24 requests, 33 assertions, 0 failed (2 röda före åtgärden). Samma samling körs i CI i Newman-jobbet.