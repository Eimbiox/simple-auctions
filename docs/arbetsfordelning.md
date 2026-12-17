# Arbetsfördelning och individuella bidrag

Vi har alla tre deltagit i både utveckling och testning. Varje bidrag går att följa i repositoryts commits och pull requests (PR). Tabellen bygger på PR-historiken på `Dev` och `main`. GitHub-användare: Nikolai = nikolaisneckenborg, Eimantas = Eimbiox, Ibuzor = Ibuzor.

| Person | Funktioner (TDD) | Testning | CI/CD och säkerhet | Dokumentation och granskning |
| --- | --- | --- | --- | --- |
| **Nikolai** | Auktionstabell och `AuctionService` (PR #3), kategorivalidering (PR #8), starta auktion (PR #19), lista, filtrera och sortera (PR #29), dölj vinnare och ej synliga auktioner (PR #37). | Postman-tester och testmanus för auktioner (PR #12, #31). | docker-compose med MySQL för dev och test (PR #5). GitHub Actions (PR #11, #13). Säkerhetsjobb: Gitleaks, NuGet audit, CodeQL och testresultat (PR #20). Integrationstester i CI (PR #21). Driftsättning till Render: `Dockerfile`, `deploy.yml` och `/health` (commit `795540a` i PR #34). Leverans från Dev till main (PR #35). | Felmeddelanden på engelska (PR #16). Granskade 17 PR:er, bland annat #9, #14, #18, #23, #33 och #36. |
| **Eimantas** | Admin-login (PR #4, #7) och avbryta auktion som admin (PR #17). Egna auktioner (PR #28) och auktioner man budat på (PR #36). | Testmanus och Postman för användare, inloggning och admin (PR #10). Testdatabasens egna användare (PR #6). | Newman-jobb för alla Postman-samlingar i CI (PR #26). Öppnade PR #34 för driftsättningen och kopplade databasen på Render. Åtgärd av sårbart paket (PR #32). | Granskade 11 PR:er, bland annat #1, #2, #3, #18, #20, #21, #30, #31 och #35. |
| **Ibuzor** | Budregler: belopp, startpris, minsta höjning, bud bara på pågående och inte på egen auktion (PR #9, #14). Högstbjudande får inte buda igen och samtidiga bud med transaktion och radlås (PR #18). Anonym budhistorik och `isMine` (PR #33). | Utforskande testning av bud, fynd 1–8 (`docs/utforskande-ibuzor.md`). Testmanus för bud (`docs/testmanus-bids.md`). Enhets- och integrationstester för bud, inklusive samtidiga bud. Postman-samling `bids` (PR #15, #23). | Säkerhetsfynd: budgivarens id röjdes för alla (PR #33). Första försök med Newman i CI (PR #24, ersatt av gruppens jobb). Rensning av Postmans rotmapp (PR #30). | Testplan v1 (PR #1) och solution-fil (PR #2). Uppdatering av README, rules.md och testplan efter läget på Dev (PR #38–#40, öppna). Granskade 13 PR:er, bland annat #3, #4, #17, #19, #20, #29 och #37. |

## Gemensamt
- **Regler och testplan:** `docs/rules.md` och `docs/Testplan_Auktions_API.md`, skrivna tillsammans.
- **Pipeline:** `.github/workflows/dotnet.yml` (CI) och `deploy.yml` (deploy till Render).
- **Arbetssätt:** Trello-tavla, en gren per uppgift, PR mot `Dev` och granskning av en annan gruppmedlem innan merge.
- **Stängda PR:er utan merge** (#22, #24, #25, #27) var försök som ersattes av andra PR:er, till exempel Newman-jobbet i #26.
