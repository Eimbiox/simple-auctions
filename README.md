# Simple Auctions

Kursprojekt i **Test, integration, leverans**: ett REST-API för engelska auktioner med begagnad elektronik. C#/.NET 10 Minimal API, MySQL och explicita SQL-frågor med MySqlConnector. Strukturen följer [MovieAPI](https://github.com/no92one/MovieAPI) och kursguiderna om REST och sessionsinloggning.

Affärsreglerna står i [docs/rules.md](docs/rules.md) och testplanen i [docs/Testplan_Auktions_API.md](docs/Testplan_Auktions_API.md). README:n beskriver läget på grenen `Dev` (till och med PR #37, "Dölj vinnare och ej synliga auktioner").

**Driftsatt API:** https://simple-auctions-juye.onrender.com (driftsätts från `main`, se [CI och driftsättning](#ci-och-driftsättning)). Exempel: [`/health`](https://simple-auctions-juye.onrender.com/health) och [`/api/auctions`](https://simple-auctions-juye.onrender.com/api/auctions).

## Dokumentation

| Fil | Innehåll |
| --- | --- |
| [docs/rules.md](docs/rules.md) | Affärsregler och statuskoder |
| [docs/Testplan_Auktions_API.md](docs/Testplan_Auktions_API.md) | Risker, testnivåer, testdata och resultat |
| [docs/testmanus-users.md](docs/testmanus-users.md) | Testmanus för användare, inloggning, admin, egna auktioner och bud |
| [docs/testmanus-auctions.md](docs/testmanus-auctions.md) | Testmanus för att skapa, starta och lista auktioner |
| [docs/testmanus-bids.md](docs/testmanus-bids.md) | Testmanus för bud och samtidiga bud |
| [docs/utforskande-ibuzor.md](docs/utforskande-ibuzor.md) | Utforskande testning av bud, med fynd och åtgärder |

## Struktur

| Del | Ansvar |
| --- | --- |
| `auctionApi/Program.cs` | Konfiguration, DI, session, JSON (enums som text), felhantering och registrering av endpoints |
| `auctionApi/Endpoints/` | HTTP, session, grundvalidering och statuskoder (`User`, `Auth`, `Admin`, `Auction`, `Bid`) |
| `auctionApi/Services/` | Affärslogik som enhetstestas med mockade repositories: `UserService`, `AdminService`, `AuctionService` |
| `auctionApi/Rules/` | Rena regler utan databas: `BidRules` (budregler), `AuctionRules` + `AuctionStatus` (status och vem som ser auktion och vinnare), `BidHistory` (anonym budhistorik) |
| `auctionApi/Repositories/` | Parameteriserad SQL och mappning från MySQL, med interfaces i `Interfaces/` |
| `auctionApi/Models/` | `User`, `Admin`, `Auction`, `AuctionSummary` och `Bid` som records |
| `auctionApi/DTOs/` | Data in till API:et och svar utan lösenordshash eller budgivar-id |
| `Database/` | `script.sql`, `test-script.sql`, `grants.sql` och `test-user.sh` (se ovan) |
| `docker-compose.yml` | Lokal MySQL 8.4 som kör skripten första gången |
| `Dockerfile` | Bygger API:et för driftsättning på Render |
| `.github/workflows/` | `dotnet.yml` (CI) och `deploy.yml` (driftsättning) |
| `tests/SimpleAuctions.UnitTests/` | xUnit + NSubstitute: budregler, budhistorik, auktionsstatus, synlighet, `AuctionService`, `AdminService`, användarvalidering |
| `tests/SimpleAuctions.IntegrationTests/` | xUnit mot `simple_auctions_test`: användare, admin, auktioner, bud och samtidiga bud |
| `tests/postman/` | API-tester för users, auctions och bids som körs med Newman i CI |
| `docs/` | Regler, testplan, testmanus och utforskande testning |

**Ett bud** går från `BidEndpoints` till `BidRepository.CreateAsync`. Repositoryn öppnar en transaktion och låser auktionsraden (`SELECT ... FOR UPDATE`), hämtar högsta budet och anropar `BidRules.Check`. Först om reglerna godkänner budet sparas det. Låset gör att samtidiga bud på samma auktion behandlas ett i taget.

**Status** på en auktion lagras inte. Den räknas ut av `AuctionRules.GetStatus` från `start_time`, `end_time` och `cancelled_at`. `AuctionRules.CanView` och `CanSeeWinner` avgör vem som får se auktionen och vinnaren.

## Kom igång

### Med Docker (rekommenderat)

Du behöver .NET 10 SDK och Docker Desktop.

1. Klona repositoryt.
2. Kopiera `.env.example` till `.env` och fyll i egna lösenord. `.env` checkas aldrig in.

| Variabel i `.env` | Används till |
| --- | --- |
| `MYSQL_ROOT_PASSWORD` | root-kontot i containern (används bara när databasen skapas) |
| `MYSQL_PASSWORD` | `auctionuser`, som API:et använder |
| `MYSQL_TEST_PASSWORD` | `test_auction_user`, som testerna använder |
| `MYSQL_PORT` | porten på din dator, standard `3306` (se [Port upptagen](#port-upptagen)) |

3. **Stoppa andra MySQL-containrar** som använder samma port. Annars startar inte databasen:

```bash
docker ps                  # visar containrar som körs och deras portar
docker stop <namn>         # till exempel en gammal mysql-container
```

4. Starta databasen från repots rot:

```bash
docker compose up -d
docker compose ps   # vänta tills STATUS är "healthy"
```

Första gången skapas allt automatiskt från filerna i `Database/`:

| Fil | Skapar |
| --- | --- |
| `script.sql` | databasen `simple_auctions` med tabeller och en testadmin |
| `test-script.sql` | testdatabasen `simple_auctions_test` med känd testdata |
| `grants.sql` | ger `auctionuser` rättigheter på **bara** `simple_auctions` |
| `test-user.sh` | skapar `test_auction_user` med rättigheter på **bara** `simple_auctions_test` |

API:et och testerna har alltså **var sin databasanvändare**. Om testerna av misstag pekar mot den riktiga databasen nekas de (`SELECT command denied`), så testerna kan aldrig ändra riktig data.

> [!IMPORTANT]
> **Stå i repots rotmapp (`simple-auctions/`) när du kör ALLA kommandon i den här README:n.** Där ligger `docker-compose.yml` och `.env`, och sökvägarna efter `--project` utgår därifrån.
>
> Om du står i fel mapp kan secreten hamna i **fel projekt**. Då pratar API:et med testdatabasen, eller testerna med fel databas, utan att något felmeddelande syns. Kontrollera var du står med `pwd` (Git Bash) eller `Get-Location` (PowerShell). Svaret ska sluta på `simple-auctions`.

5. Sätt connection string för **API:et**. Den ska peka på `simple_auctions` med `auctionuser`. Lösenordet ska vara samma som `MYSQL_PASSWORD` i `.env`:

```bash
dotnet user-secrets set "ConnectionStrings:AuctionDatabase" "Server=localhost;Port=3306;Database=simple_auctions;User ID=auctionuser;Password=<DITT_MYSQL_PASSWORD>;" --project auctionApi
```

> [!WARNING]
> **Byt ut `<DITT_MYSQL_PASSWORD>`** mot värdet på `MYSQL_PASSWORD` i din `.env`, och ta bort `<` och `>`. Om du kör kommandot som det står blir platshållaren ditt lösenord.

6. Sätt connection string för **integrationstesterna**. Nyckeln heter samma sak (`ConnectionStrings:AuctionDatabase`), eftersom repositoryn letar efter just det namnet, men den ska peka på `simple_auctions_test` med `test_auction_user`. Lösenordet ska vara samma som `MYSQL_TEST_PASSWORD` i `.env`:

```bash
dotnet user-secrets set "ConnectionStrings:AuctionDatabase" "Server=localhost;Port=3306;Database=simple_auctions_test;User ID=test_auction_user;Password=<DITT_MYSQL_TEST_PASSWORD>;" --project tests/SimpleAuctions.IntegrationTests
```

> [!WARNING]
> **Byt ut `<DITT_MYSQL_TEST_PASSWORD>`** mot värdet på `MYSQL_TEST_PASSWORD` i din `.env`, och ta bort `<` och `>`. Annars failar integrationstesterna med `Access denied for user 'test_auction_user'`.

7. **Kontrollera** att varje projekt pekar på rätt databas:

```bash
dotnet user-secrets list --project auctionApi                              # ska visa simple_auctions och auctionuser
dotnet user-secrets list --project tests/SimpleAuctions.IntegrationTests   # ska visa simple_auctions_test och test_auction_user
```

⚠️ Om API:et visar `simple_auctions_test` har testsecreten hamnat i fel projekt. Då pratar API:et med testdatabasen. Kör steg 5 igen.

⚠️ Om någon av dem visar `Password=<DITT_...>` har platshållaren inte bytts ut. Kör steg 5 eller 6 igen med ditt riktiga lösenord från `.env`.

8. **Kontrollera att lösenorden stämmer.** Logga in i databasen som respektive användare. Du får frågan `Enter password:`. Skriv lösenordet från `.env` (det syns inte när du skriver):

```bash
# API-användaren: skriv MYSQL_PASSWORD
docker exec -it simple-auctions-mysql mysql -u auctionuser -p -e "SELECT email FROM simple_auctions.admins;"

# Testanvändaren: skriv MYSQL_TEST_PASSWORD
docker exec -it simple-auctions-mysql mysql -u test_auction_user -p -e "SELECT email FROM simple_auctions_test.admins;"
```

| Du ser | Betyder |
| --- | --- |
| `admin@example.com` | ✅ lösenordet stämmer |
| `Access denied for user ...` | ❌ fel lösenord. Jämför med `.env`. Om du har ändrat `.env` efter att databasen skapades, se [Återställa databasen](#återställa-databasen). |
| `the input device is not a TTY` | du kör Git Bash. Lägg till `winpty` först: `winpty docker exec -it ...` |

Kontrollera sedan att **secreten** har samma lösenord. Det gör du genom att köra integrationstesterna (`dotnet test`, se nedan). Om de är gröna stämmer testernas secret. Om de failar med `Access denied`, kontrollera med steg 7 att platshållaren har bytts ut, och kör sedan steg 6 igen.

9. Starta API:et:

```bash
dotnet run --project auctionApi
```

Om API:et startar men alla anrop mot databasen ger `500`, stämmer troligen inte lösenordet i API:ets secret. Kör steg 5 igen.

### Köra testerna

Från repots rot (databasen måste vara igång för integrationstesterna):

```bash
dotnet test                                    # alla tester
dotnet test tests/SimpleAuctions.UnitTests     # bara enhetstester, ingen databas behövs
dotnet test tests/SimpleAuctions.IntegrationTests
```

Integrationstesterna läser connection string från user secrets (steg 6) eller från miljövariabeln `ConnectionStrings__AuctionDatabase`, som CI använder.

Postman-collections i `tests/postman/` kan köras med Newman mot ett API som är igång på `http://localhost:5000`:

```bash
npm install -g newman@6
for c in users auctions bids; do
  newman run tests/postman/$c.postman_collection.json \
    --env-var "baseUrl=http://localhost:5000" --env-var "BASE_URL=http://localhost:5000"
done
```

Collectionerna är gjorda för en nyskapad testdatabas (se [Återställa databasen](#återställa-databasen)).

### Hantera containern

Alla kommandon körs **från repots rot**, eftersom `docker compose` letar efter `docker-compose.yml` i mappen du står i.

| Vad vill du göra? | Kommando | Datan i databasen |
| --- | --- | --- |
| Se om containern körs | `docker compose ps` | — |
| Stoppa databasen | `docker compose stop` | finns kvar |
| Starta den igen | `docker compose start` | finns kvar |
| Ta bort containern | `docker compose down` | finns kvar (i volymen) |
| Skapa containern igen efter `down` | `docker compose up -d` | finns kvar |
| **Ta bort containern OCH all data** | `docker compose down -v` | ❌ **raderas** |
| Se loggar och felmeddelanden | `docker compose logs mysql` | — |

Den viktiga skillnaden är **`-v`**. Utan `-v` sparas datan i en Docker-volym och kommer tillbaka nästa gång. Med `-v` raderas volymen och allt börjar om från noll.

### Återställa databasen

Skripten i `Database/` körs **bara första gången** databasen skapas, alltså när volymen är tom. Att starta om containern eller köra `down` utan `-v` kör dem **inte** igen.

Gör om databasen från början när du har:
- ändrat något av skripten i `Database/`
- ändrat ett lösenord i `.env` (lösenorden sätts bara när databasen skapas)
- vill få tillbaka testdatan som den var från början

```bash
docker compose down -v      # tar bort containern och ALL data
docker compose up -d        # skapar allt på nytt från skripten
docker compose ps           # vänta tills STATUS är "healthy"
```

Om du har ändrat ett lösenord i `.env`: uppdatera också secreten (steg 5 eller 6) och kontrollera igen (steg 7 och 8).

### Port upptagen

Om `docker compose up -d` säger att port `3306` redan används (`port is already allocated`) kör något annat MySQL redan på den porten, till exempel en annan container eller en lokal MySQL-installation. Du kan antingen:

- stoppa det andra (`docker ps` och sedan `docker stop <namn>`), eller
- byta port i `.env`, till exempel `MYSQL_PORT=3307`. Då måste du också ändra `Port=3306` till `Port=3307` i **båda** connection strings ovan.

Inne i containern är porten alltid `3306`. `MYSQL_PORT` ändrar bara porten på din egen dator.

### Utan Docker

Du behöver .NET 10 SDK och MySQL 8.0.16 eller senare (exempelvis MySQL 8.4).

1. Klona repositoryt.
2. Kör `Database/script.sql` i din SQL-klient. Skriptet skapar databas och tabeller utan att radera befintlig data.
3. Skapa ett separat databaskonto. Kör med ett administratörskonto och välj ett eget lösenord:

```sql
CREATE USER 'auctionuser'@'localhost' IDENTIFIED BY 'byt-till-eget-losenord';
GRANT SELECT, INSERT, UPDATE, DELETE ON simple_auctions.* TO 'auctionuser'@'localhost';
```

För integrationstesterna: kör även `Database/test-script.sql` och skapa en egen testanvändare som bara kommer åt testdatabasen:

```sql
CREATE USER 'test_auction_user'@'localhost' IDENTIFIED BY 'byt-till-eget-test-losenord';
GRANT SELECT, INSERT, UPDATE, DELETE ON simple_auctions_test.* TO 'test_auction_user'@'localhost';
```

Om MySQL körs i en Docker-container ska host vara `'%'` i stället för `'localhost'`, eftersom anslutningen kommer utifrån containern. Connection string för testerna sätts och kontrolleras som i steg 6 och 7 under Docker.

4. Konfigurera lokal anslutning från API-mappen `auctionApi/`:

```bash
dotnet user-secrets set "ConnectionStrings:AuctionDatabase" "Server=localhost;Port=3306;Database=simple_auctions;User ID=auctionuser;Password=byt-till-eget-losenord;" --project auctionApi
dotnet run --project auctionApi
```

API:et kör på `http://localhost:5000` med den medföljande utvecklingsprofilen. Konfiguration kan också ges med miljövariabeln `ConnectionStrings__AuctionDatabase`. Inga riktiga anslutningsuppgifter ska checkas in.

## Databas

| Tabell | Kolumner |
| --- | --- |
| users | id, email (unik), password_hash |
| admins | id, email (unik), password_hash |
| auctions | id, name, description, start_price, category, duration_days, start_time, end_time, cancelled_at, seller_id |
| bids | id, amount, time, buyer_id, auction_id |

`start_time` och `end_time` är `NULL` tills säljaren startar auktionen. `cancelled_at` sätts när en admin avbryter den. Alla tider lagras i UTC.

Testdatabasen (`Database/test-script.sql`) innehåller:

| Konto | E-post | Lösenord |
| --- | --- | --- |
| Admin | `admin@example.com` | `Admin123!` |
| Säljare | `seller@example.com` | `Test123!` |
| Köpare | `buyer@example.com` | `Test123!` |

Den riktiga databasen (`script.sql`) har bara testadminen. Byt dess lösenord före driftsättning.

## Regler i korthet

Hela regelverket finns i [docs/rules.md](docs/rules.md).

**Användare och roller**
- E-posten är användarnamnet. Den måste vara giltig och unik, högst 254 tecken, och sparas med `Trim().ToLowerInvariant()`.
- Lösenord: 8–128 tecken. Lösenord hashas med `PasswordHasher` och hash returneras aldrig.
- Admin är ett eget konto i tabellen `admins` och loggar in på `POST /api/admin/login`. Det går inte att bli admin via API:et.
- Sessionen sparar `UserId` för användare och `AdminId` för admin.

**Auktioner**
- Inloggade användare skapar auktioner med namn (1–200 tecken), beskrivning, startpris (minst 1 kr), kategori och längd (1–7 dagar).
- Kategorier: `Mobiler`, `Datorer`, `Ljud`, `Spel`, `Kameror`, `Övrigt` (exakt stavning).
- En ny auktion är **ej startad**. Säljaren startar den en gång med `POST /api/auctions/{id}/start`. Då blir starttiden "nu" och sluttiden starttid + längd.
- Status: `NotStarted`, `Ongoing`, `Ended` eller `Cancelled`.
- Admin kan avbryta en ej startad eller pågående auktion, men inte en avslutad.

**Bud**
- Man måste vara inloggad och får bara buda på pågående auktioner. Sluttiden är exklusiv.
- Beloppet ska vara större än 0, högst 1 000 000 kr och ha högst två decimaler.
- Första budet ska vara minst startpriset. Följande bud ska vara minst **20 kr** över högsta budet.
- Man får inte buda på sin egen auktion (403) eller buda när man redan har högsta budet (409).
- Budhistoriken är anonym: varje bud visar `amount`, `time` och `isMine`.
- Högsta budet när tiden gått ut vinner. Avbrutna auktioner har ingen vinnare.
- Vinnaren visas bara för säljaren och admin. Köparen ser att hen har vunnit i `GET /api/users/me/bids`.
- Ej startade och avbrutna auktioner syns bara för säljaren och admin.

## Endpoints

| Metod | URL | Funktion | Inloggning |
| --- | --- | --- | --- |
| GET | /health | Health check (används vid driftsättning) | – |
| POST | /api/users | Registrera användare | – |
| GET | /api/users/{id} | Visa egen användare (403 för andras id) | användare |
| GET | /api/users/me/auctions | Egna auktioner i alla statusar, med högsta bud och vinnare | användare |
| GET | /api/users/me/bids | Auktioner man har budat på. Vinnaren visas bara om man själv vann | användare |
| POST | /api/auth/login | Logga in som användare | – |
| GET | /api/auth/login | Kontrollera inloggning | användare |
| DELETE | /api/auth/login | Logga ut (både användare och admin) | – |
| POST | /api/admin/login | Logga in som admin | – |
| POST | /api/admin/auctions/{id}/cancel | Avbryt auktion | admin |
| GET | /api/auctions | Lista pågående eller avslutade auktioner | – |
| GET | /api/auctions/{id} | Visa auktion, aktuellt pris, vinnare och anonym budhistorik. Ej startade och avbrutna ger 404 för andra än säljaren och admin. Vinnaren visas bara för säljaren och admin | – |
| POST | /api/auctions | Skapa auktion (ej startad) | användare |
| POST | /api/auctions/{id}/start | Starta egen auktion | användare (säljaren) |
| GET | /api/auctions/{id}/bids | Anonym budhistorik, högsta bud först | – |
| POST | /api/auctions/{id}/bids | Lägg bud | användare |

### Lista auktioner

`GET /api/auctions` tar frivilliga query-parametrar som går att kombinera:

| Parameter | Värden | Standard |
| --- | --- | --- |
| `status` | `ongoing`, `ended` | `ongoing` |
| `category` | en av kategorierna | alla |
| `sort` | `ending` (slutar först), `price` (lägst pris), `bids` (flest bud) | `ending` |

Ej startade och avbrutna auktioner visas aldrig i listan. Varje rad visar `id`, `name`, `category`, `currentPrice` (högsta bud, annars startpris), `bidCount`, `endTime` och `status`. Ogiltiga värden ger 400.

### Exempel på request bodies

Registrering, inloggning och admin-inloggning:

```json
{ "email": "seller@example.test", "password": "DemoPassword123!" }
```

Skapa auktion:

```json
{ "name": "En gammal synt", "description": "Fungerar, små repor", "startPrice": 500, "category": "Ljud", "durationDays": 7 }
```

Lägg bud:

```json
{ "amount": 520 }
```

### Statuskoder

| Situation | Kod |
| --- | --- |
| Inte inloggad | 401 |
| Saknar behörighet (inte admin, inte säljaren, bud på egen auktion) | 403 |
| Bryter mot en regel (för lågt bud, ej pågående auktion, ogiltig längd) | 400 |
| Auktion eller användare finns inte, eller man får inte se auktionen | 404 |
| E-posten finns redan, eller köparen har redan högsta budet | 409 |

## CI och driftsättning

GitHub Actions (`.github/workflows/dotnet.yml`) körs vid push och pull request mot `main` och `Dev`. Jobben körs i ordning och ett fel stoppar resten:

1. **Secret scan** med Gitleaks över hela historiken
2. **Dependency scan**: `dotnet restore` fallerar på kända sårbarheter i NuGet-paket
3. **SAST** med CodeQL (`security-extended`). Öppna larm fallerar jobbet.
4. **Build och enhetstester**
5. **Integrationstester** mot MySQL 8.4 i en tjänstecontainer
6. **API-tester**: API:et startas och Postman-collectionerna körs med Newman
7. **Deploy** (bara vid push till `main`): `deploy.yml` startar en deploy på Render via deploy hook, väntar tills den är `live` och kontrollerar att `/health` svarar 200

Testresultat (`.trx`, JUnit, API-logg) och Gitleaks-rapporten sparas som artefakter.

GitHub-secrets som behövs: `MYSQL_ROOT_PASSWORD`, `RENDER_DEPLOY_HOOK_URL`, `RENDER_API_KEY`. Variabler: `RENDER_SERVICE_ID`, `API_HEALTH_URL`.

API:et är driftsatt på https://simple-auctions-juye.onrender.com. På Render byggs det från `Dockerfile`. Containern lyssnar på `$PORT` (standard `10000`). Connection string ges som miljövariabeln `ConnectionStrings__AuctionDatabase`.

## Kända avvikelser och begränsningar

- `GET /api/auctions/{id}/bids` visar budhistoriken även för ej startade och avbrutna auktioner, för alla. Enligt `rules.md` ska bara säljaren och admin se dem.
- Det finns ingen endpoint där admin ser alla auktioner i alla statusar, som `rules.md` beskriver.
- Sessioner ligger i processens minne, försvinner vid omstart och delas inte mellan instanser.
- Det finns ingen begränsning av inloggningsförsök, ingen sessionsrotation och inget särskilt CSRF-skydd (cookien är `SameSite=Strict`). I produktion kräver cookien HTTPS.
- Testadminens lösenord står i `script.sql` och måste bytas före verklig användning.
- Prestanda- och lasttester ingår inte.
