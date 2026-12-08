# Fynd
- Auktion 2 har start_time och end_time = NULL, och API:et tar ändå emot bud. Enligt reglerna ska bud bara gå att lägga på en pågående auktion.

Testad av: Ibuzor. Datum: 2026-12-03. Verktyg: Postman. Miljö: lokal MySQL, API på localhost:5000. Auktion: startpris 100 kr, ej startad (start_time/end_time = NULL).

| #  | Bud / situation | Förväntat enligt rules.md | Faktiskt | Status | 
| --- | --- | --- | --- | --- | 
| 1 | Samma köpare budar 140 igen (hen leder redan med 120) | Ska nekas (statuskod ospecificerad, förslag 409) | 201. Regeln "redan högstbjudande" saknas i koden. | ❌ Fynd 1 | 
| 2 | Säljaren budar 140 på sin egen auktion (localhost) | 403 (eget bud) | 201. Säljaren kan buda på sin egen auktion. | ❌ Fynd 2 |
| 3 | Utloggad: bud utan cookie | 401 | 401 (201 när köparen är inloggad, som det ska vara) | ✅ | 
| 4 | Bud på `/api/auctions/99999/bids` (auktion finns inte) | 404 | 404 | ✅ |
| 5 | `amount: 120.005` (tre decimaler) | 400 | 400, "Amount must have at most two decimal places." | ✅ |
| 6 | `amount: 1000000.01` | 400 | 201. Maxgränsen 1 000 000 saknas. | ❌ Fynd 3 |
| 7 | `amount: 0` och `amount: -5` | 400 | 201 för båda. Noll och negativa belopp accepteras. | ❌ Fynd 5 |
| 8 | `{}` utan `amount` | 400 | 201. Saknat `amount` tolkas som 0 och sparas som ett bud. | ❌ Fynd 6 |
| 9 | Giltigt bud 120 på startpris 100 (köpare) | 201 | 201 | ✅ |
| 10 | Bud på auktion som inte är startad (start_time/end_time = NULL) | 400 (bud bara på pågående auktion) | 201. Ingen kontroll av auktionens status. | ❌ Fynd 4 |

## Fynd

| Fynd | Regel i rules.md som bryts | Allvar | Kommentar | Åtgärdat |
| --- | --- | --- | --- | --- |
| 1 | Högstbjudande får inte buda igen | Medel | Teamet beslutade 409 (granskningen av PR #15). Regeln `AlreadyHighestBidder` i `BidRules.Check`. Verifierat i Postman B02. | 08-12-2026 |
| 2 | Säljaren får inte buda på sin egen auktion (403) | Hög | Kan ge manipulerade priser. | 04-12-2026 |
| 3 | Max 1 000 000 kr per bud | Låg | Ingen övre gräns i `BidRules`. | 03-12-2026 | 
| 4 | Bud bara på pågående auktion | Hög | Auktionen har inga tider än, men bud accepteras ändå. | 04-12-2026 |
| 5 | Lägsta bud: startpris eller högsta bud + 20 kr (belopp > 0) | Hög | Både 0 och -5 sparas. Ett negativt bud kan också bli "högsta bud". |  03-12-2026 |
| 6 | Obligatoriskt `amount` | Medel | `CreateBidDto(decimal Amount)` gav 0 när fältet saknades. Sedan fynd 5 (belopp ≤ 0) åtgärdades gav `{}` redan 400, men med det missvisande meddelandet "Amount must be greater than zero.". Nu är `Amount` `decimal?` och ett saknat fält ger 400 med "Amount is required.". | 08-12-2026 |

## Att göra
- Köra rad 3, 7 och 8.
- Köra fall för minsta höjning (+20 kr) med en andra köpare.
