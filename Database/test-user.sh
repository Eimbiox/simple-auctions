#!/bin/bash
# Körs automatiskt av docker-compose efter grants.sql.
# Skapar en egen databasanvändare för testerna som BARA kommer åt testdatabasen.
# Lösenordet hämtas från MYSQL_TEST_PASSWORD i .env, så det hamnar aldrig i koden.
set -e

mysql -uroot -p"$MYSQL_ROOT_PASSWORD" <<-EOSQL
    CREATE USER IF NOT EXISTS 'test_auction_user'@'%' IDENTIFIED BY '${MYSQL_TEST_PASSWORD}';
    GRANT SELECT, INSERT, UPDATE, DELETE ON simple_auctions_test.* TO 'test_auction_user'@'%';
EOSQL
