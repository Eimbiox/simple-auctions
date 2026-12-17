# Testplan – Auktions-API

## 1. Vad vi verifierar och våra risker

Vi testar ett REST-API för engelska auktioner med begagnad elektronik mot reglerna i `docs/rules.md`. Testningen omfattar användare, inloggning, roller, auktioner, bud och vinnare. Webbgränssnitt, betalningar och fullständig kontohantering ingår inte.

Budregler och behörighet prioriteras högst, eftersom fel där ger fel vinnare eller röjer uppgifter. 1 är högsta prioritet.

| Prio | Risk |
| --- | --- |
| 1 | Ogiltiga bud godkänns: efter sluttid, under startpris, för liten höjning eller över maxbeloppet |
| 1 | Samtidiga bud godkänns båda |
| 1 | Fel vinnare eller slutpris |
| 1 | Användare gör otillåtna saker eller ser dolda uppgifter, till exempel vem som lagt ett bud |
| 2 | Brister i inloggning och utloggning |
| 2 | Trasig eller osäker kod driftsätts |
| 3 | Fel i listning, filtrering och sortering |

## 2. Våra tester och varför

Vi testar varje regel på den lägsta nivå som kan upptäcka felet.

| Test | Vad | Verktyg | Varför |
| --- | --- | --- | --- |
| Utforskande (manuellt) | Befintligt API, oväntad indata, oklara regler | Postman, anteckningar | Hittar problem vi inte tänkt på i förväg |
| Testmanus (manuellt) | Viktiga fynd med förutsättningar, testdata, steg, förväntat och faktiskt resultat | Markdown | Gör testet möjligt att upprepa och sedan automatisera |
| Enhetstester | Regler och validering | xUnit, NSubstitute | Snabba och exakta, beroenden kan styras |
| Integrationstester | Databasåtkomst och samtidiga bud | xUnit, MySQL | Mockar visar inte SQL- eller låsningsfel |
| API-tester | Statuskoder, svar, dataeffekter, inloggning och åtkomst | Postman och Newman | Testar API:et så som en klient använder det |
| Säkerhetsskanning | Läckta hemligheter, sårbara paket och osäker kod | Gitleaks, NuGet audit, CodeQL | Stoppar osäker kod innan den driftsätts |
| Smoke-test | Att det driftsatta API:et svarar | `curl` mot `/health` i `deploy.yml` | Bekräftar leveransen |

- **Testtekniker:** ekvivalensklasser och gränsvärden. Exempel: minsta startpris är 1 kr, så vi testar 0,99 och 1.
- **TDD:** ny funktionalitet börjar med ett test som misslyckas. Därefter skriver vi koden och förbättrar den.
- **CI:** GitHub Actions (`.github/workflows/dotnet.yml`) körs vid push och pull request mot `main` och `Dev`. Jobben körs i ordning och ett fel stoppar resten:
  1. Secret scan med Gitleaks över hela historiken.
  2. Dependency gate: `dotnet restore` fallerar på kända sårbarheter i NuGet-paket, oavsett nivå (NU1900–NU1905).
  3. SAST med CodeQL (`security-extended`). Öppna larm fallerar jobbet.
  4. Bygge och enhetstester.
  5. Integrationstester mot MySQL 8.4 i en tjänstecontainer.
  6. API-tester: API:et startas och Postman-collectionerna `users`, `auctions` och `bids` körs med Newman.
  7. Driftsättning till Render, bara vid push till `main`. Efter deployen kontrolleras att `/health` svarar 200.

  Testresultat (`.trx`, JUnit och API-logg) sparas som artefakter i varje körning.
- **Kontroll av testerna:** vi ändrar medvetet en regel och visar att ett test misslyckas. Se resultatet i avsnitt 4.
- **Misslyckade tester:** vi avgör om felet ligger i kod, test, testdata eller miljö. Rättade fel får ett regressionstest.

## 3. Testdata och testmiljö

Automatiserade databastester körs bara mot den separata databasen `simple_auctions_test`, aldrig mot den riktiga.

- **Miljö:** .NET 10 och MySQL 8.4. Lokalt startas MySQL med `docker-compose.yml`, som skapar både den riktiga databasen och testdatabasen. Testerna har en egen databasanvändare, `test_auction_user`, som bara kommer åt `simple_auctions_test`. I CI körs MySQL som en tjänst i GitHub Actions.
- **Användare:** testskriptet skapar en admin (`admin@example.com`), en säljare (`seller@example.com`) och en köpare (`buyer@example.com`), alla påhittade. Integrationstesterna och Postman-collectionerna skapar dessutom egna användare med unika e-postadresser, så att körningarna inte krockar.
- **Auktioner:** skapas av testerna själva, minst en per status. Mål: avslutade auktioner med inga, ett och flera bud. Integrationstesterna sätter start- och sluttider och bud direkt i testdatabasen för att nå status som annars kräver att tiden går.
- **Bud:** värden vid gränserna, till exempel startpris, minsta höjning (20 kr) och maxbelopp (1 000 000 kr).
- **Återställning:** `Database/test-script.sql` återskapar testdatabasen. Lokalt med Docker görs det med `docker compose down -v` följt av `docker compose up -d`. I CI skapas den på nytt vid varje körning.
- **Hemligheter:** lösenord ligger i `.env` lokalt (checkas aldrig in) och som GitHub-secrets i CI. Anslutningssträngar ligger i user secrets lokalt och i miljövariabeln `ConnectionStrings__AuctionDatabase` i CI. Integrationstesterna läser båda.

## 4. Resultat, avvikelser och begränsningar

### Resultat

Fylls i efter varje testomgång. Varje push och pull request mot `Dev` och `main` kör hela kedjan i CI. Resultaten finns som artefakter under Actions.

| Datum | Version (commit) | Testnivå | Godkända / misslyckade | Kommentar |
| --- | --- | --- | --- | --- |
| 2026-12-08 | – | API (Newman, bids) | 23 / 0 assertions (19 requests) | Omkörning efter åtgärdade budfynd, se `docs/utforskande-ibuzor.md` |
| 2026-12-15 | `b3ab83f` | Enhetstester | 129 / 0 | Lokal körning på `Dev` efter PR #37 |
| 2026-12-15 | `b3ab83f` | Integrationstester | – | Inte körda lokalt (databasen var inte igång). Körs i CI. |
| 2026-12-16 | `b3ab83f` | Kontroll av testerna (enhetstester) | 128 / 1, efter ångring 129 / 0 | Nikolai tog bort kontrollen av säljare och admin i `AuctionRules.CanSeeWinner`, så att alla såg vinnaren. 1 av 129 enhetstester blev rött: `CanSeeWinner_ReturnsExpected(Ended, false, false)`. Alla blev gröna när han ångrade ändringen. Upprepad lokalt 2026-12-17 med samma resultat. |
| 2026-12-17 | `1bca121` | Enhet, integration och API (Newman) | Enhet 129 / 0, integration 34 / 0, Newman `bids` 33 / 0, `users` 140 / 0, `auctions` 74 / 0 | Lokal körning på grenen `feature/bids-visibility`. H03 och H05 var röda (200 i stället för 404) före åtgärden. |

### Identifierade avvikelser


| Avvikelse mot reglerna | Status |
| --- | --- |
| Bud godkänns efter sluttid, och noll, negativa och saknade belopp godkänns | Åtgärdat i budreglerna (`BidRules`). Se `docs/utforskande-ibuzor.md`, fynd 4–6 |
| Startpris, minsta höjning, maxbelopp och förbud mot bud på egen auktion saknas | Åtgärdat i budreglerna. Se `docs/utforskande-ibuzor.md`, fynd 2–3, och `docs/testmanus-bids.md` |
| Köparen kan buda igen fast hen redan har högsta budet | Åtgärdat, ger 409. Se `docs/utforskande-ibuzor.md`, fynd 1 |
| Budgivarens id visas för alla | Åtgärdat i PR #33: budhistoriken visar bara belopp, tid och `isMine` |
| Användarnamn saknas och lösenord på 1 tecken godkänns | Åtgärdat: e-posten är användarnamnet (beslutat), lösenord 8–128 tecken |
| Auktioner saknar beskrivning, startpris, kategori och start av säljaren | Åtgärdat: fälten i PR #3, start i PR #19. Se `docs/testmanus-auctions.md` |
| `GET /api/auctions/{id}` visar vinnaren för alla, och ej startade och avbrutna auktioner för alla | Åtgärdat i PR #37: 404 för den som inte får se auktionen, vinnaren bara för säljaren och admin |
| `GET /api/auctions/{id}/bids` visar budhistoriken även för ej startade och avbrutna auktioner | Åtgärdat: samma kontroll med `AuctionRules.CanView` som i PR #37. Postman H03–H05 i samlingen `bids` |
| Det finns ingen endpoint där admin ser alla auktioner i alla statusar | Öppen |
| Bud på en ej startad eller avbruten auktion ger 400 "not ongoing" och avslöjar att den finns, medan `GET /api/auctions/{id}` ger 404 (PR #37) | Beslutat: 400 behålls och står i `rules.md` (PR #39). Se avsnitt 5 |
| Admin är en egen klass med egen tabell. | Beslutat 2026-11-30 |

### Kvarvarande begränsningar och risker

- Sessioner ligger i minnet och försvinner vid omstart.
- Det finns ingen begränsning av inloggningsförsök och inget särskilt CSRF-skydd.
- Testadminens lösenord står i `script.sql` och måste bytas före driftsättning.
- Smoke-testet efter driftsättning kontrollerar bara `/health`, inte några funktioner i API:et.
- Prestanda- och lasttester ingår inte.
- Tester av samtidiga bud kan visa fel men inte bevisa att fel saknas.

## 5. AI-stöd och paritetskontroll

Vi har använt Claude och Claude Code för projektledning, dokumentation, rubber ducking, kodning, PR-granskning, förklaringar i pseudokod och struktur. Vi ansvarar för att förstå och kontrollera resultatet. Vi jämför löpande våra källor till sanning: reglerna (`docs/rules.md`), koden, testerna och övrig dokumentation (testplan, testmanus, README, Trello).

### Exempel där en ändring uppdaterade flera underlag: minsta höjning 10 kr → 20 kr

Regeln ändrades i `docs/rules.md` den 27 november 2026 (commit `15eabd1`): "minst 10 kr högre" blev "minst **20 kr** högre", med exemplet 100 kr → 120 kr. Det krävde att flera underlag följde med:

| Underlag | Vad som uppdaterades |
| --- | --- |
| Regler | `docs/rules.md` (minsta höjning 20 kr) |
| Kod | `BidRules.MinRaise = 20m` (TDD-commit `703495e`, 4 december) |
| Enhetstester | `Check_ReturnsTooLow_WhenRaiseIsLessThanTwentyKronor` och `Check_ReturnsNull_WhenRaiseIsAtLeastTwentyKronor` |
| Integrationstester | `CreateAsync_SavesSecondBid_WhenRaiseIsExactlyTwentyKronor` och `CreateAsync_ReturnsTooLowAndDoesNotSave_WhenRaiseIsLessThanTwentyKronor` |
| API-tester | Postman-samlingen `bids` (första bud 120, nästa 140, därefter 409/403/400) |
| Testplan och Trello | testdata "minsta höjning (20 kr)" och kortet för budreglerna |

### Paritetskontroll av dokumentationen mot koden

Vid en genomgång av `Dev` jämfördes testplan, README och `rules.md` mot koden. Flera underlag var inaktuella: testplanen listade fynd som "Att bekräfta" fast de var åtgärdade, och README saknade nya endpoints, CI-steg och deploy. De rättades i PR #38 (README), #39 (rules.md) och #40 (testplan).

En avvikelse som vi hittade: sedan PR #37 säger `rules.md` att `GET /api/auctions/{id}` ger 404 för ej startade och avbrutna auktioner, så att det inte avslöjas att de finns. Bud-endpointen svarar däremot fortfarande 400 ("The auction is not ongoing.") på en ej startad auktion, och vårt API-test B10 förväntar sig just det. Ett bud avslöjar alltså att en dold auktion finns. Regler, kod och test var inte samstämmiga här, eftersom reglerna inte sa vad bud-endpointen ska svara för en dold auktion.

Vi hade två vägar: ändra bud-endpointen till 404 och uppdatera B10, eller behålla 400 och skriva det i reglerna.

**Beslut: vi behåller 400.** Bud på en ej startad eller avbruten auktion ger 400 ("The auction is not ongoing."), även för den som inte får se auktionen. Det står nu i `rules.md` (PR #39). Koden och B10 är oförändrade, och regler, kod och test är samstämmiga igen.

### Hur vi kontrollerade AI-genererad kod och tester

- **Rött först.** Varje föreslaget test kördes och måste misslyckas av rätt skäl innan koden skrevs. Testet för samtidiga bud blev grönt redan vid första körningen. Det visade att testet var för svagt (10 budgivare räckte inte). Det skärptes till 30 budgivare i fem omgångar, blev rött, och blev grönt först efter att transaktionen och radlåset fanns.
- **Granskning av en annan gruppmedlem** på varje PR. Exempel: Nikolais synpunkter på PR #18 och #33 ledde till ändringar innan merge.
- **Körning i CI och lokalt**, inte bara läsning av förslaget: enhetstester, integrationstester mot databasen och Newman.
- **Fel i AI:ns förslag som vi hittade:**
  - Ett förslag på en `.git/info/exclude`-regel (`postman/`) dolde även `tests/postman`. Det upptäcktes när `git status` inte visade filerna, och rättades till `/postman/`.
  - I utforskande-dokumentet hade två Postman-fall (B04 och B05) bytt plats. Det upptäcktes när dokumentet jämfördes mot samlingen.
  - Ett Newman-jobb i CI (PR #24) föll eftersom samlingen inte matchade API-logiken. Felet låg i testdatan, inte i koden.
- **Samstämmiga underlag kan dela ett felaktigt antagande.** Exemplet med 404 mot 400 ovan visar det: koden, testet B10 och budreglerna var överens om 400, men PR #37 införde principen att dolda auktioner ger 404, och reglerna sa inget om bud-endpointen förrän vi beslutade att behålla 400.
