# Simple Auctions

En liten startpunkt för kursprojektet i **Test, integration, leverans**. C#/.NET 10 Minimal API, MySQL och explicita SQL-frågor med MySqlConnector. Strukturen följer [MovieAPI](https://github.com/no92one/MovieAPI) och kursguiderna om REST och sessionsinloggning.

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
dotnet user-secrets set "ConnectionStrings:AuctionDatabase" "Server=localhost;Port=3306;Database=simple_auctions;User ID=auctionuser;Password=samma-som-MYSQL_PASSWORD;" --project auctionApi
```

6. Sätt connection string för **integrationstesterna**. Nyckeln heter samma sak (`ConnectionStrings:AuctionDatabase`), eftersom repositoryn letar efter just det namnet, men den ska peka på `simple_auctions_test` med `test_auction_user`. Lösenordet ska vara samma som `MYSQL_TEST_PASSWORD` i `.env`:

```bash
dotnet user-secrets set "ConnectionStrings:AuctionDatabase" "Server=localhost;Port=3306;Database=simple_auctions_test;User ID=test_auction_user;Password=samma-som-MYSQL_TEST_PASSWORD;" --project tests/SimpleAuctions.IntegrationTests
```

7. **Kontrollera** att varje projekt pekar på rätt databas:

```bash
dotnet user-secrets list --project auctionApi                              # ska visa simple_auctions och auctionuser
dotnet user-secrets list --project tests/SimpleAuctions.IntegrationTests   # ska visa simple_auctions_test och test_auction_user
```

⚠️ Om API:et visar `simple_auctions_test` har testsecreten hamnat i fel projekt. Då pratar API:et med testdatabasen. Kör steg 5 igen.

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

Kontrollera sedan att **secreten** har samma lösenord. Det gör du genom att köra integrationstesterna (`dotnet test`, se nedan). Om de är gröna stämmer testernas secret. Om de failar med `Access denied`, kör steg 6 igen.

9. Starta API:et:

```bash
dotnet run --project auctionApi
```

Om API:et startar men alla anrop mot databasen ger `500`, stämmer troligen inte lösenordet i API:ets secret. Kör steg 5 igen.

### Köra testerna

Från repots rot (databasen måste vara igång för integrationstesterna):

```bash
dotnet test
```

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

## Struktur

| Del | Ansvar |
| --- | --- |
| `auctionApi/` | API-projektet (allt nedan utom `Database/`) |
| `Program.cs` | Konfiguration, DI, session och registrering av endpoints |
| `Models/` | User, Admin, Auction och Bid som records |
| `DTOs/` | Data in till API:et och användarsvar utan lösenordshash |
| `Endpoints/` | HTTP, session, grundvalidering och svar |
| `Repositories/` | Parameteriserad SQL och mappning från MySQL |
| `Services/` | Logik som kan enhetstestas med mockade repositories, t.ex. `AdminService` |
| `Rules/BidRules.cs` | Budregler som kan testas utan databas |
| `Database/script.sql` | Databas och tabeller |
| `Database/test-script.sql` | Testdatabas med känd testdata |
| `Database/grants.sql`, `Database/test-user.sh` | Databasanvändare för API:et respektive testerna |
| `docker-compose.yml` | Startar MySQL och kör skripten ovan första gången |
| `tests/` | Enhetstester, integrationstester och Postman-collections |

En budläggning går från endpoint till BidRepository, som kontrollerar att auktionen finns, anropar `BidRules.Validate(amount)` och sparar budet. Budreglerna är avsiktligt ofullständiga: studenterna ska undersöka och vidareutveckla dem.

## Databas och regler

| Tabell | Kolumner |
| --- | --- |
| users | id, email (unik), password_hash |
| admins | id, email (unik), password_hash |
| auctions | id, name, end_time, seller_id |
| bids | id, amount, time, buyer_id, auction_id |

- **E-postadressen är användarnamnet.** Man registrerar sig och loggar in med e-post och lösenord. Det finns inget separat användarnamn. Startkoden använde redan e-post för inloggning, och uppgiften säger att ett fullständigt kontohanteringssystem inte ingår. E-posten är unik och görs om till små bokstäver utan mellanslag (`Trim().ToLowerInvariant()`) vid både registrering och inloggning.
- Admin är ett eget konto i tabellen `admins` och loggar in på `POST /api/admin/login`. Admin-konton skapas i SQL-skriptet. Det går inte att bli admin via API:et.
- Auktioner startar direkt och måste ha namn och en framtida sluttid.
- Budregel att beloppet får ha högst två decimaler.
- Inloggning krävs för att skapa auktioner och bud.
- Alla tider lagras i UTC. Skicka `endTime` som ISO 8601 med `Z` eller explicit offset.
- Säljare och köpare tas från sessionen. Budets tid sätts av servern.
- Auktionens status härleds från tiden.
- Det finns inga startpriser, reservationspriser, dolda bud, ändrings-/raderingsfunktioner eller alternativa auktionstyper.

`GET /api/auctions/{id}` visar även `ended`, `currentPrice`, `winnerId` och `bids`. Pris är `null` före första budet och vinnare är `null` före avslut eller om bud saknas. Dessa värden lagras inte separat.

## Endpoints

| Metod | URL | Funktion |
| --- | --- | --- |
| POST | /api/users | Registrera användare |
| GET | /api/users/{id} | Visa egen användare (inloggning krävs) |
| GET | /api/users/me/auctions | Visa egna auktioner, även ej startade och avbrutna (inloggning krävs) |
| GET | /api/users/me/bids | Visa auktioner man har budat på, även avslutade och avbrutna (inloggning krävs) |
| POST | /api/auth/login | Logga in |
| GET | /api/auth/login | Kontrollera inloggning |
| DELETE | /api/auth/login | Logga ut (både användare och admin) |
| POST | /api/admin/login | Logga in som admin |
| DELETE | /api/auth/login | Logga ut som admin (samma endpoint som för användare) |
| POST | /api/admin/auctions/{id}/cancel | Avbryt auktion (admin krävs) |
| GET | /api/auctions | Lista auktioner |
| GET | /api/auctions/{id} | Visa auktion, bud och resultat |
| POST | /api/auctions | Skapa auktion |
| GET | /api/auctions/{id}/bids | Visa öppna bud |
| POST | /api/auctions/{id}/bids | Lägg bud |

Exempel på request bodies:

```json
{ "email": "seller@example.test", "password": "DemoPassword123!" }
```

Samma format används för registrering, inloggning och admin-inloggning. `email` är användarnamnet.

```json
{ "name": "En gammal synt", "endTime": "2030-01-01T12:00:00Z" }
```

## Avgränsning

Sessionsinloggningen följer kursens pedagogiska exempel med `HttpContext.Session`. Lösenord hashats med ASP.NET Cores `PasswordHasher`, och hash returneras aldrig till klienten. Sessioner finns i processens minne, försvinner vid omstart och delas inte mellan instanser. Produktionsläge kräver HTTPS för cookien. Produktionsautentisering, sessionsrotation, CSRF-skydd och inloggningsbegränsning behöver behandlas före verklig användning. 

Vidareutveckla startpunkten med testning, dokumentation och små funktionella steg enligt projektuppgiften.
