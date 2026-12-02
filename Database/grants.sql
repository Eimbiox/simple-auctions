-- Körs automatiskt av docker-compose efter script.sql och test-script.sql.
GRANT SELECT, INSERT, UPDATE, DELETE ON simple_auctions.* TO 'auctionuser'@'%';
GRANT SELECT, INSERT, UPDATE, DELETE ON simple_auctions_test.* TO 'auctionuser'@'%';