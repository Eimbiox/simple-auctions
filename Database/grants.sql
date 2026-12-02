-- Körs automatiskt av docker-compose efter script.sql och test-script.sql.
-- API:ets användare kommer bara åt den riktiga databasen.
-- Testdatabasen har en egen användare, se test-user.sh.
GRANT SELECT, INSERT, UPDATE, DELETE ON simple_auctions.* TO 'auctionuser'@'%';
