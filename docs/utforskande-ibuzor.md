# Utforskande testning: bud (Ibuzor)

Testad av: Ibuzor. Datum: 2026-12-03 (omkörningar 2026-12-07 och 2026-12-08, Newman 2026-12-08). Verktyg: Postman (samlingen `Simple Auctions: bids`, exporterad som `tests/postman/bids.postman_collection.json`). Miljö: lokal MySQL, API på localhost:5000. Auktion: startpris 100 kr, ej startad (start_time/end_time = NULL) vid första testet. Samlingen startar nu auktionen själv med endpointen "Start Auction as Seller" (Nikolai), så ingen SQL behövs vid omkörning.

Status: alla sex fynd och de extra fynden 7 och 8 är åtgärdade med TDD (rött test först, sedan kod). Åtgärderna är verifierade med enhets- och integrationstester. Alla tio fall är omkörda med Newman mot den uppdaterade samlingen (19 requests, 23 assertions, 0 failed, 2026-12-08).

## Resultat av första testet

| #  | Bud / situation | Förväntat enligt rules.md | Faktiskt (2026-12-03) | Status | Omkörning efter åtgärd |
| --- | --- | --- | --- | --- | --- |
| 1 | Samma köpare budar 140 igen (hen leder redan med 120) | Ska nekas (statuskod ospecificerad, förslag 409) | 201. Regeln "redan högstbjudande" saknas i koden. | ❌ Fynd 1 | 409, "You already have the highest bid." ✅ (Newman 2026-12-08, B02) |
| 2 | Säljaren budar 140 på sin egen auktion (localhost) | 403 (eget bud) | 201. Säljaren kan buda på sin egen auktion. | ❌ Fynd 2 | 403, "You cannot bid on your own auction." ✅ (Newman 2026-12-08, B03) |
| 3 | Utloggad: bud utan cookie | 401 | 401 (201 när köparen är inloggad, som det ska vara) | ✅ | 401 ✅ (Newman 2026-12-08, B09, efter "Log out Buyer") |
| 4 | Bud på `/api/auctions/99999/bids` (auktion finns inte) | 404 | 404 | ✅ | 404 ✅ (Newman 2026-12-08, B06) |
| 5 | `amount: 120.005` (tre decimaler) | 400 | 400, "Amount must have at most two decimal places." | ✅ | 400 ✅ (Newman 2026-12-08, B04) |
| 6 | `amount: 1000000.01` | 400 | 201. Maxgränsen 1 000 000 saknas. | ❌ Fynd 3 | 400 ✅ (Newman 2026-12-08, B05). Täcks även av enhetstester. |
| 7 | `amount: 0` och `amount: -5` | 400 | 201 för båda. Noll och negativa belopp accepteras. | ❌ Fynd 5 | 400 för båda ✅ (Newman 2026-12-08, B07a och B07b). Täcks även av enhetstester. |
| 8 | `{}` utan `amount` | 400 | 201. Saknat `amount` tolkas som 0 och sparas som ett bud. | ❌ Fynd 6 | 400, "Amount is required." ✅ (Newman 2026-12-08, B08). Täcks även av enhetstest. |
| 9 | Giltigt bud 120 på startpris 100 (köpare) | 201 | 201 | ✅ | 201 ✅ (Newman 2026-12-08, B01 på startad auktion) |
| 10 | Bud på auktion som inte är startad (start_time/end_time = NULL) | 400 (bud bara på pågående auktion) | 201. Ingen kontroll av auktionens status. | ❌ Fynd 4 | 400, "not ongoing" ✅ (Newman 2026-12-08, B10 på en ny, ej startad auktion). Täcks även av enhets- och integrationstester. |

## Fynd

| Fynd | Regel i rules.md som bryts | Allvar | Kommentar | Åtgärdat |
| --- | --- | --- | --- | --- |
| 1 | Högstbjudande får inte buda igen | Medel | Teamet beslutade 409 (granskningen av PR #15). Regeln `AlreadyHighestBidder` i `BidRules.Check`, högsta budgivare läses i `BidRepository` och 409 i `BidEndpoints`. Verifierat i Postman B02. | 08-12-2026 |
| 2 | Säljaren får inte buda på sin egen auktion (403) | Hög | Kunde ge manipulerade priser. Regeln `OwnAuction` i `BidRules.Check` och 403 i `BidEndpoints`. Verifierat i Postman B03. | 04-12-2026 |
| 3 | Max 1 000 000 kr per bud | Låg | Ingen övre gräns fanns i `BidRules`. Nu `MaxAmount` i `BidRules.Validate`. | 03-12-2026 |
| 4 | Bud bara på pågående auktion | Hög | Auktionen hade inga tider och bud accepterades ändå. Nu `IsOngoing` i `BidRules.Check` (startad, inte avbruten, före sluttid, sluttiden exklusiv). Bud på en auktion som inte är startad ger 400. Auktionen startas med endpointen för att starta auktion. | 04-12-2026 |
| 5 | Lägsta bud: startpris eller högsta bud + 20 kr (belopp > 0) | Hög | Både 0 och -5 sparades. Ett negativt bud kunde också bli "högsta bud". Belopp > 0 i `Validate`, startpris och +20 kr-regeln i `Check`. | 03-12-2026 (belopp > 0), 04-12-2026 (startpris och +20 kr) |
| 6 | Obligatoriskt `amount` | Medel | `CreateBidDto(decimal Amount)` gav 0 när fältet saknades. Sedan fynd 5 (belopp ≤ 0) åtgärdades gav `{}` redan 400, men med det missvisande meddelandet "Amount must be greater than zero.". Nu är `Amount` `decimal?` och ett saknat fält ger 400 med "Amount is required.". | 08-12-2026 |
| 7 | Samtidiga bud får inte båda bli sparade (högsta bud + 20 kr gäller även vid samtidighet) | Hög | Hittat vid planering av integrationstester, inte i Postman. Läsning av högsta bud och insert var två steg utan lås, så flera samtidiga bud kunde passera. Nu körs `CreateAsync` i en transaktion som låser auktionsraden med `SELECT ... FOR UPDATE`. | 07-12-2026 |
| 8 | Budhistoriken visar bara belopp och tid. Budgivarna är anonyma. | Medel | Säkerhetsfynd, hittat vid genomgång av testplanens P1-risker och inte i Postman. `GET /api/auctions/{id}/bids` och `bids` i auktionsdetaljen returnerade hela `Bid` med `BuyerId` till alla, även utloggade, så en budgivare gick att följa över auktioner. Nu returneras `BidHistoryItemDto` (belopp, tid och `IsMine`) via `BidHistory.ToItems`. Tester: `BidHistoryTests` (enhet) och Postman H01 och H02. `winnerId` i auktionsdetaljen visas fortfarande för alla och hör till "Status och vinnare". | 11-12-2026 |

## Tester per fynd

| Fynd | Enhetstester (`tests/SimpleAuctions.UnitTests/Bids`) | Integrationstester (`tests/SimpleAuctions.IntegrationTests/Bids`) |
| --- | --- | --- |
| 1 | `BidCheckTests`: `Check_ReturnsAlreadyHighestBidder_*`, `Check_ReturnsNull_WhenSomeoneElseHoldsTheHighestBid` | `CreateAsync_ReturnsAlreadyHighestBidderAndDoesNotSave_WhenBuyerBidsAgain`, `CreateAsync_SavesBid_WhenPreviousHighestBidderIsOutbid` |
| 2 | `BidCheckTests`: `Check_ReturnsOwnAuction_WhenSellerBidsOnOwnAuction` | `CreateAsync_ReturnsOwnAuctionAndDoesNotSave_WhenSellerBids` |
| 3 | `BidTests`: `Validate_ReturnsError_WhenAmountExceedsMaximum` | |
| 4 | `BidCheckTests`: `Check_ReturnsNotOngoing_*`, `Check_ReturnsNull_WhenBidArrivesOneTickBeforeEndTime` | `CreateAsync_ReturnsNotOngoingAndDoesNotSave_WhenAuctionHasNotStarted` |
| 5 | `BidTests`: `Validate_ReturnsError_WhenAmountIsZeroOrNegative`. `BidCheckTests`: startpris och +20 kr | `CreateAsync_SavesSecondBid_WhenRaiseIsExactlyTwentyKronor`, `CreateAsync_ReturnsTooLowAndDoesNotSave_WhenRaiseIsLessThanTwentyKronor` |
| 6 | `BidTests`: `Validate_ReturnsRequiredError_WhenAmountIsMissing` | |
| 7 | | `CreateAsync_SavesOnlyOneBid_WhenManyBuyersBidSimultaneously` (30 köpare, fem omgångar) |
| 8 | `BidHistoryTests`: `ToItems_MarksOnlyTheViewersOwnBidsAsMine`, `ToItems_MarksNoBidAsMine_WhenViewerIsNotLoggedIn`, `ToItems_KeepsAmountTimeAndOrder`, `BidHistoryItemDto_HasNoBuyerIdentity`. Postman: H01 och H02 | |

## Att göra
- Postman-fallen är omkörda och gröna i Newman (19 requests, 23 assertions, 0 failed, 2026-12-08). Samlingen startar auktionen själv och loggar ut köparen före B09.
- Newman körs i CI i Eimantas jobb för alla samlingar. Kontrollera att `bids` är grön där, så att fynden skyddas även när någon annan ändrar koden.
- Integrationstesterna körs redan i CI (PR #21).