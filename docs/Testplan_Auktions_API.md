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
| Smoke-test | Att det driftsatta API:et fungerar | Newman | Bekräftar leveransen |

- **Testtekniker:** ekvivalensklasser och gränsvärden. Exempel: minsta startpris är 1 kr, så vi testar 0,99 och 1.
- **TDD:** ny funktionalitet börjar med ett test som misslyckas. Därefter skriver vi koden och förbättrar den.
- **CI:** GitHub Actions bygger, kör de automatiserade testerna, gör statisk kodanalys och en dependency gate. Fel stoppar driftsättningen. Vårt förslag är att beroendefynd med nivå High eller Critical stoppar.
- **Kontroll av testerna:** vi ändrar medvetet en regel och visar att ett test misslyckas.
- **Misslyckade tester:** vi avgör om felet ligger i kod, test, testdata eller miljö. Rättade fel får ett regressionstest.

## 3. Testdata och testmiljö

Automatiserade databastester körs bara mot den separata databasen `simple_auctions_test`, aldrig mot den riktiga.

- **Miljö:** .NET 10 och MySQL 8.4. Lokalt startas MySQL med docker-compose (planerat). I CI körs MySQL som en tjänst i GitHub Actions.
- **Användare:** en admin, en säljare och två köpare, alla påhittade. Testadmin skapas av testskriptet och används bara i testdatabasen.
- **Auktioner:** minst en per status, och avslutade med inga, ett och flera bud.
- **Bud:** värden vid gränserna, till exempel startpris, minsta höjning (20 kr) och maxbelopp (1 000 000 kr).
- **Återställning:** `Database/test-script.sql` återskapar testdatabasen. Den har i dag användare och admin men behöver en andra köpare, auktioner och bud.
- **Hemligheter:** anslutningssträngar ligger i user secrets lokalt och i miljövariabler i CI. Integrationstesterna behöver anpassas för att läsa miljövariabler.

## 4. Resultat, avvikelser och begränsningar

### Resultat

Fylls i efter varje testomgång. Inga tester har körts inom ramen för denna plan än.

| Datum | Version (commit) | Testnivå | Godkända / misslyckade | Kommentar |
| --- | --- | --- | --- | --- |
|  |  |  |  |  |

### Identifierade avvikelser


| Avvikelse mot reglerna | Status |
| --- | --- |
| Bud godkänns efter sluttid, och negativa belopp godkänns | Att bekräfta |
| Startpris, minsta höjning, maxbelopp och förbud mot bud på egen auktion saknas | Att bekräfta |
| Budgivarens id visas för alla | Att bekräfta |
| Användarnamn saknas och lösenord på 1 tecken godkänns | Att bekräfta |
| Auktioner saknar beskrivning, startpris, kategori och start av säljaren | Åtgärdat: fälten i PR #3, start i PR #19. Se `docs/testmanus-auctions.md` |
| Admin är en egen klass med egen tabell. | Beslutat 2026-11-30 |

### Kvarvarande begränsningar och risker

- Sessioner ligger i minnet och försvinner vid omstart.
- Det finns ingen begränsning av inloggningsförsök och inget särskilt CSRF-skydd.
- Testadminens lösenord står i `script.sql` och måste bytas före driftsättning.
- Prestanda- och lasttester ingår inte.
- Tester av samtidiga bud kan visa fel men inte bevisa att fel saknas.
