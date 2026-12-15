# Testmanus – skapa, starta och lista auktioner

Ansvarig: Nikolai

Manusen kommer från den utforskande testningen i Postman. De är automatiserade i Postman-collectionen `tests/postman/auctions.postman_collection.json`, som körs med Newman i CI. Varje rad nedan motsvarar ett anrop i collectionen.

## Innehåll
1. [Skapa auktion](#skapa-auktion)
2. [Starta auktion](#starta-auktion)
3. [Visa en auktion](#visa-auktion)
4. [Lista, filtrera och sortera](#lista-auktioner)

## Gemensamma förutsättningar
- API:et körs enligt README på `http://localhost:5000`.
- Databasen är skapad från seed-skripten och innehåller admin `admin@example.com` med lösenordet `Admin123!`.
- Säljare S och köpare K är registrerade med unika e-postadresser och lösenordet `Test123!`.
- Anropen skickas i Postman. Body är JSON.
- Varje avsnitt börjar utloggat: skicka först `DELETE /api/auth/login`.

Giltig body som de andra fallen utgår från (bara ett fält ändras per rad):

```json
{ "name": "Android S10", "description": "Fungerar fint, små repor", "startPrice": 500, "category": "Ljud", "durationDays": 7 }
```

---

<a id="skapa-auktion"></a>

## 1. Skapa auktion (`POST /api/auctions`)

| ID | Testfall | Testdata (ändring mot giltig body) | Förväntat | Faktiskt |
|---|---|---|---|---|
| S-01 | Inte inloggad | Giltig body, utloggad | 401 | 401 ✅ |
| S-02 | Giltig auktion | Logga in som S, giltig body | 201. `startTime` och `endTime` är `null` (ej startad). Anteckna id:t. | 201 ✅ |
| S-03 | Negativt startpris | `startPrice: -5` | 400 | 400 ✅ |
| S-04 | Startpris 0.99 (gränsvärde) | `startPrice: 0.99` | 400 | 400 ✅ |
| S-05 | Startpris 1 (gränsvärde) | `startPrice: 1` | 201 | 201 ✅ |
| S-06 | Längd 0 dagar (gränsvärde) | `durationDays: 0` | 400 | 400 ✅ |
| S-07 | Längd 1 dag (gränsvärde) | `durationDays: 1` | 201 | 201 ✅ |
| S-08 | Längd 7 dagar (gränsvärde) | `durationDays: 7` | 201 (samma som S-02) | 201 ✅ |
| S-09 | Längd 8 dagar (gränsvärde) | `durationDays: 8` | 400 | 400 ✅ |
| S-10 | Okänd kategori | `category: "Bilar"` | 400 | 400 ✅ |
| S-11 | Rätt kategori med fel versaler | `category: "ljud"` | 400 | 400 ✅ |
| S-12 | Tomt namn | `name: ""` | 400 | 400 ✅ |
| S-13 | Tom beskrivning | `description: ""` | 400 | 400 ✅ |

<a id="starta-auktion"></a>

## 2. Starta auktion (`POST /api/auctions/{id}/start`)

Förutsättning: S har skapat en auktion med längd 7 dagar (S-02). Anteckna id:t.

| ID | Testfall | Steg | Förväntat | Faktiskt |
|---|---|---|---|---|
| T-01 | Inte inloggad | Logga ut, `POST /api/auctions/{id}/start` | 401 | 401 ✅ |
| T-02 | Auktionen finns inte | Logga in som S, `POST /api/auctions/999999/start` | 404 | 404 ✅ |
| T-03 | Inte säljaren | Logga ut, logga in som K, `POST /api/auctions/{id}/start` | 403 | 403 ✅ |
| T-04 | Säljaren startar | Logga ut, logga in som S, `POST /api/auctions/{id}/start` | 200. `startTime` är nu och `endTime` är exakt 7 dagar senare. | 200, 7 dagar ✅ |
| T-05 | Redan startad | Samma anrop igen | 400 | 400 ✅ |
| T-06 | Avbruten auktion | Som S: skapa en ny auktion. Logga in som admin och avbryt den med `POST /api/admin/auctions/{nytt id}/cancel`. Logga in som S, `POST /api/auctions/{nytt id}/start` | 400 | 400 ✅ |

<a id="visa-auktion"></a>

## 3. Visa en auktion (`GET /api/auctions/{id}`)

| ID | Testfall | Steg | Förväntat | Faktiskt |
|---|---|---|---|---|
| V-01 | Befintlig auktion | `GET /api/auctions/{id från T-04}` | 200, svaret innehåller namn, beskrivning, startpris, kategori, tider och `bids` | 200 ✅ |
| V-02 | Auktionen finns inte | `GET /api/auctions/999999` | 404 | 404 ✅ |
| V-03 | Ej startad, utloggad | Utloggad: `GET /api/auctions/{id}` på en auktion som inte är startad | 404 | 404 ✅ |
| V-04 | Avbruten, säljaren | Som S: `GET /api/auctions/{id från T-06}` | 200, `ended` är `false` och `winnerId` är `null` | 200 ✅ |
| V-05 | Avbruten, utloggad | Utloggad: `GET /api/auctions/{id från T-06}` | 404 | 404 ✅ |

Att vinnaren bara visas för säljaren och admin när auktionen är avslutad går inte att testa via API:et, eftersom kortaste längden är en dag. Regeln täcks av enhetstestet `CanSeeWinner_ReturnsExpected` i `AuctionVisibilityTests`.

<a id="lista-auktioner"></a>

## 4. Lista, filtrera och sortera (`GET /api/auctions`)

Förutsättning: auktionen från T-04 är pågående i kategorin Ljud. Auktionen från T-06 är avbruten. Skapa också en auktion som inte startas och anteckna id:t. Alla anrop görs utloggat.

| ID | Testfall | Steg | Förväntat | Faktiskt |
|---|---|---|---|---|
| G-01 | Standard, utloggad | `GET /api/auctions` | 200. Bara pågående auktioner, den som slutar först överst. Varje rad har id, namn, kategori, aktuellt pris, antal bud, sluttid och status, men ingen vinnare. | 200 ✅ |
| G-02 | Ej startad syns inte | Leta efter den ej startade auktionens id i G-01 | Finns inte i listan | Syns inte ✅ |
| G-03 | Avbruten syns inte | Leta efter id:t från T-06 i G-01 | Finns inte i listan | Syns inte ✅ |
| G-04 | Filtrera på kategori | `?category=Ljud` | 200, bara auktioner i Ljud. T-04:s auktion finns med. | 200 ✅ |
| G-05 | Avslutade | `?status=ended` | 200, bara avslutade (kan vara tom lista) | 200, `[]` ✅ |
| G-06 | Sortera på pris | `?sort=price` | 200, lägst aktuellt pris först | 200 ✅ |
| G-07 | Sortera på antal bud | `?sort=bids` | 200, flest bud först | 200, flest bud först ✅ |
| G-08 | Kombinerat | `?category=Ljud&sort=price` | 200, bara Ljud, lägst pris först | 200, bara Ljud, lägst pris först ✅ |
| G-09 | Aktuellt pris utan bud | Som S: skapa en auktion med `startPrice: 123` och starta den. Logga ut, `GET /api/auctions` och hitta auktionen | Aktuellt pris är startpriset (123) och antal bud är 0 | 200, 123 och 0 bud ✅ |
| G-10 | Ogiltig status | `?status=active` | 400 | 400 ✅ |
| G-11 | Ogiltig kategori | `?category=ljud` | 400 | 400 ✅ |
| G-12 | Ogiltig sortering | `?sort=name` | 400 | 400 ✅ |

En auktion som har gått ut går inte att framkalla via API:et, eftersom kortaste längden är en dag. Att avslutade auktioner listas med `status=ended`, och att en auktion räknas som avslutad exakt på sluttiden, täcks av enhetstesterna `ListAuctionsAsync_ReturnsOnlyEnded_WhenStatusIsEnded` och `ListAuctionsAsync_CountsAsEnded_WhenEndTimeIsExactlyNow` i `AuctionServiceTests`.

Att två samtidiga startanrop bara startar auktionen en gång täcks av `StartAuctionAsync_ReturnsCannotStart_WhenSomeoneStartedItFirst` (enhet) och `StartAsync_ReturnsFalseAndKeepsFirstStartTime_WhenAlreadyStarted` (integration).

---
