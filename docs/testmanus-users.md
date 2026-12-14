# Testmanus – användare, inloggning och admin-login

Ansvarig: Eimantas

Manusen kommer från den utforskande testningen i Postman. De är automatiserade i Postman-collectionen `Simple Auctions - Admins & Users`. Varje rad nedan motsvarar ett anrop i collectionen.

## Innehåll
1. [Admin-login](#admin-login) – admin
2. [Registrering](#registrering) – user
3. [Inloggning och "vem är jag"](#inloggning) – user
4. [Åtkomst till användare](#atkomst) – user
5. [Utloggning](#utloggning) – user
6. [Avbryta auktion](#avbryta-auktion) – admin
7. [Egna auktioner](#egna-auktioner) – user
8. [Auktioner man har budat på](#mina-bud) – user

## Gemensamma förutsättningar
- API:et körs enligt README på `http://localhost:5000`.
- Databasen är skapad från seed-skripten och innehåller admin `admin@example.com` med lösenordet `Admin123!`.
- Anropen skickas i Postman. Body är JSON.
- Varje avsnitt börjar utloggat: skicka först `DELETE /api/auth/login`.

---

<a id="admin-login"></a>

## 1. Admin-login (`POST /api/admin/login`)

| ID | Testfall | Testdata (body) | Förväntat | Faktiskt |
|---|---|---|---|---|
| A-01 | Rätt uppgifter | `admin@example.com` / `Admin123!` | 200, svaret innehåller e-posten men inte `passwordHash` | 200 ✅ |
| A-02 | E-post med versaler och mellanslag | `" ADMIN@Example.com "` / `Admin123!` | 200, e-posten i svaret är `admin@example.com` | 200 ✅ |
| A-03 | Fel lösenord | `admin@example.com` / `wrongPassword!` | 401 | 401 ✅ |
| A-04 | Okänd e-post | `doesNotExist@example.com` / `Admin123!` | 401 (samma som A-03) | 401 ✅ |
| A-05 | Tom e-post | `""` / `Admin123!` | 400 | 400 ✅ |
| A-06 | Tomt lösenord | `admin@example.com` / `""` | 400 | 400 ✅ |
| A-07 | Vanlig användare försöker logga in som admin | `user@example.com` / `User123!` (registrera först med `POST /api/users`) | 401 | 401 ✅ |

<a id="registrering"></a>

## 2. Registrering (`POST /api/users`)

| ID | Testfall | Testdata (body) | Förväntat | Faktiskt |
|---|---|---|---|---|
| R-01 | Ny användare | `usera@example.com` / `User123!` | 201 (409 om den redan finns sedan tidigare körning) | 409 ✅ (usern fanns sedan tidigare körning) |
| R-02 | Samma e-post igen | `usera@example.com` / `User123!` | 409 | 409 ✅ |
| R-03 | Samma e-post med versaler och mellanslag | `" UserA@Example.com "` / `User123!` | 409 | 409 ✅ |
| R-04 | Ogiltig e-post | `abc` / `User123!` | 400 | 400 ✅ |
| R-05 | Tomt lösenord | `empty.password@example.com` / `""` | 400 | 400 ✅ |
| R-06 | Lösenord 7 tecken (gränsvärde) | ny e-post / `Abc123!` | 400 | 400 ✅ |
| R-07 | Lösenord 8 tecken (gränsvärde) | samma e-post som R-06 / `Abc1234!` | 201 (visar också att R-06 inte skapade någon användare) | 201 ✅ |

<a id="inloggning"></a>

## 3. Inloggning och "vem är jag" (`/api/auth/login`)

Förutsättning: användare A finns (R-01).

| ID | Testfall | Steg | Förväntat | Faktiskt |
|---|---|---|---|---|
| L-01 | Inte inloggad | `GET /api/auth/login` | 401 | 401 ✅ |
| L-02 | Okänd e-post | `POST` med `nobody@example.com` / `User123!` | 401 | 401 ✅ |
| L-03 | Fel lösenord | `POST` med `usera@example.com` / `WrongPassword!` | 401 | 401 ✅ |
| L-04 | Tom e-post | `POST` med `""` / `User123!` | 400 | 400 ✅ |
| L-05 | Rätt uppgifter | `POST` med `usera@example.com` / `User123!` | 200, svaret innehåller id och e-post men inte `passwordHash`. Anteckna id:t. | 200 ✅ |
| L-06 | Vem är jag, inloggad | `GET /api/auth/login` efter L-05 | 200, e-posten är `usera@example.com` | 200 ✅ |

<a id="atkomst"></a>

## 4. Åtkomst till användare (`GET /api/users/{id}`)

| ID | Testfall | Steg | Förväntat | Faktiskt |
|---|---|---|---|---|
| U-01 | Inte inloggad | Logga ut, `GET /api/users/1` | 401 | 401 ✅ |
| U-02 | Eget konto | Logga in som A, `GET /api/users/{A:s id}` | 200, ingen `passwordHash` | 200 ✅ |
| U-03 | Annans konto | Registrera och logga in som B och anteckna B:s id. Logga ut, logga in som A, `GET /api/users/{B:s id}` | 403 | 403 ✅ |

<a id="utloggning"></a>

## 5. Utloggning (`DELETE /api/auth/login`)

| ID | Testfall | Steg | Förväntat | Faktiskt |
|---|---|---|---|---|
| O-01 | Logga ut | Logga in som A, sedan `DELETE /api/auth/login` | 204 | 204 ✅ |
| O-02 | Vem är jag efter utloggning | `GET /api/auth/login` | 401 | 401 ✅ |
| O-03 | Eget konto efter utloggning | `GET /api/users/{A:s id}` | 401 | 401 ✅ |

<a id="avbryta-auktion"></a>

## 6. Avbryta auktion (`POST /api/admin/auctions/{id}/cancel`)

Förutsättning: en vanlig användare finns och har skapat en auktion med `POST /api/auctions` (ej startad). Anteckna auktionens id.

| ID | Testfall | Steg | Förväntat | Faktiskt |
|---|---|---|---|---|
| C-01 | Inte inloggad | Logga ut, `POST /api/admin/auctions/{id}/cancel` | 401 | 401 ✅ |
| C-02 | Inloggad som vanlig användare | Logga in som säljaren, `POST /api/admin/auctions/{id}/cancel` | 403 | 403 ✅ |
| C-03 | Auktionen finns inte | Logga in som admin, `POST /api/admin/auctions/999999/cancel` | 404 | 404 ✅ |
| C-04 | Ej startad auktion | Som admin, `POST /api/admin/auctions/{id}/cancel` | 200. I databasen har `cancelled_at` fått ett värde. | 200 ✅ |
| C-05 | Redan avbruten | Samma anrop igen | 400 | 400 ✅ |
| C-06 | Efter admin-logout | `DELETE /api/auth/login`, sedan `POST /api/admin/auctions/{id}/cancel` | 401 (visar att logout loggar ut admin) | 401 ✅ |

Avslutad auktion (nu ≥ sluttid) ska ge 400. Det går inte att framkalla via API:et, eftersom en auktion inte kan fås att gå ut snabbt. Fallet täcks av enhetstesterna i `AdminServiceTests`.

<a id="egna-auktioner"></a>

## 7. Egna auktioner (`GET /api/users/me/auctions`)

Förutsättning: två nya användare, säljare A och säljare B, med unika e-postadresser, och admin `admin@example.com` / `Admin123!`. Manuset följer mappen "User - my auctions" i Postman och ska köras i ordning.

| ID | Testfall | Steg | Förväntat | Faktiskt |
|---|---|---|---|---|
| M-01 | Inte inloggad | Logga ut, `GET /api/users/me/auctions` | 401 | 401 ✅ |
| M-02 | Inloggad utan auktioner | Registrera och logga in som A, skapa en auktion och anteckna id:t. Logga ut. Registrera och logga in som B (som inte har skapat något), `GET /api/users/me/auctions` | 200, tom lista `[]` | 200, `[]` ✅ |
| M-03 | Bara egna auktioner, ny auktion | Som B: skapa en auktion och anteckna id:t, sedan `GET /api/users/me/auctions` | 200. Listan innehåller B:s auktion men inte A:s. B:s auktion har `status` `"NotStarted"`, `highestBid` `null` och `winnerId` `null`. | 200, NotStarted ✅ |
| M-04 | Pågående auktion visar högsta bud | Som B: `POST /api/auctions/{B:s id}/start`. Logga ut, logga in som A och lägg ett bud på 150 med `POST /api/auctions/{B:s id}/bids`. Logga ut, logga in som B, `GET /api/users/me/auctions` | 200. B:s auktion har `status` `"Ongoing"`, `highestBid` `150` och `winnerId` `null` (ingen vinnare medan den pågår). | 200, Ongoing, 150 ✅ |
| M-05 | Avbruten auktion visar inget bud och ingen vinnare | Logga ut, logga in som admin, `POST /api/admin/auctions/{B:s id}/cancel`. Logga ut, logga in som B, `GET /api/users/me/auctions` | 200. B:s auktion har `status` `"Cancelled"`, `highestBid` `null` och `winnerId` `null`, trots att A har budat. | 200, Cancelled ✅ |
| M-06 | Efter utloggning | `DELETE /api/auth/login`, sedan `GET /api/users/me/auctions` | 401 | 401 ✅ |
En avslutad auktion (status `"Ended"` med slutpris och vinnarens id) går inte att framkalla via API:et, eftersom en auktion inte kan fås att gå ut snabbt. Fallet täcks av enhetstesterna `ShowsWinner_WhenAuctionHasEnded` och `ShowsNoWinner_WhenEndedAuctionHasNoBids` i `UserTests`, och gränsvärdet "exakt på sluttiden" av `AuctionRulesTests`.

Att ej startade, startade och avbrutna auktioner alla kommer med från databasen täcks av integrationstesterna i `UserIntegrationTests`.

---

<a id="mina-bud"></a>

## 8. Auktioner man har budat på (`GET /api/users/me/bids`)

Förutsättning: tre nya användare, en säljare och köparna A och B, med unika e-postadresser, och admin `admin@example.com` / `Admin123!`. Manuset följer mappen "User - my bids" i Postman och ska köras i ordning.

| ID | Testfall | Steg | Förväntat | Faktiskt |
|---|---|---|---|---|
| B-01 | Inte inloggad | Logga ut, `GET /api/users/me/bids` | 401 | 401 ✅ |
| B-02 | Inloggad utan bud | Som säljaren: skapa och starta auktion X och Y, anteckna id:n. Logga ut. Registrera A och B. Logga in som A, `GET /api/users/me/bids` | 200, tom lista `[]` | 200, `[]` ✅ |
| B-03 | Flera bud på samma auktion, inget bud på en annan | Som A: bud 150 på X. Logga ut, logga in som B: bud 200 på X och 150 på Y. Logga ut, logga in som A: bud 250 på X, sedan `GET /api/users/me/bids` | 200. X finns med **en** gång trots två bud. Y finns inte med. X har `status` `"Ongoing"`, `highestBid` `250` och `winnerId` `null`. | 200, X en gång, Ongoing, 250 ✅ |
| B-04 | Säljare som inte har budat | Logga ut, logga in som säljaren, `GET /api/users/me/bids` | 200, tom lista `[]`. Egna auktioner räknas inte. | 200, `[]` ✅ |
| B-05 | Avbruten auktion finns kvar i listan | Logga ut, logga in som admin, `POST /api/admin/auctions/{X}/cancel`. Logga ut, logga in som B, `GET /api/users/me/bids` | 200. X finns kvar med `status` `"Cancelled"`, `highestBid` `null` och `winnerId` `null`. Y har `status` `"Ongoing"` och `highestBid` `150`. | 200, Cancelled + Ongoing ✅ |
| B-06 | Efter utloggning | `DELETE /api/auth/login`, sedan `GET /api/users/me/bids` | 401 | 401 ✅ |

Status, högsta bud och vinnare räknas ut av samma kod som för egna auktioner (`ToAuctionDtosAsync` i `UserService`). En avslutad auktion med vinnare går inte att framkalla via API:et och täcks därför av enhetstesterna för egna auktioner.

---

