-- Testdatabas för integrationstesterna.
-- Tabellerna är samma som i script.sql. Ändras script.sql måste den här filen ändras likadant.
-- Kör om filen för att återställa testdatabasen till känd testdata.
-- OBS: Raderar hela simple_auctions_test. Kör den aldrig mot den riktiga databasen.

DROP DATABASE IF EXISTS simple_auctions_test;
CREATE DATABASE simple_auctions_test CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE simple_auctions_test;

CREATE TABLE users (
    id INT AUTO_INCREMENT PRIMARY KEY,
    email VARCHAR(254) NOT NULL UNIQUE,
    password_hash VARCHAR(512) NOT NULL
) ENGINE=InnoDB;

CREATE TABLE auctions (
    id INT AUTO_INCREMENT PRIMARY KEY,
    name VARCHAR(200) NOT NULL,
    description TEXT NOT NULL,
    start_price DECIMAL(12,2) NOT NULL,
    category VARCHAR(20) NOT NULL,
    duration_days INT NOT NULL,
    start_time DATETIME(6) NULL COMMENT 'UTC, NULL = ej startad',
    end_time DATETIME(6) NULL COMMENT 'UTC, sätts vid start',
    cancelled_at DATETIME(6) NULL COMMENT 'UTC, NULL = inte avbruten',
    seller_id INT NOT NULL,
    FOREIGN KEY (seller_id) REFERENCES users(id)
) ENGINE=InnoDB;

CREATE TABLE bids (
    id INT AUTO_INCREMENT PRIMARY KEY,
    amount DECIMAL(12,2) NOT NULL,
    time DATETIME(6) NOT NULL COMMENT 'UTC',
    buyer_id INT NOT NULL,
    auction_id INT NOT NULL,
    FOREIGN KEY (buyer_id) REFERENCES users(id),
    FOREIGN KEY (auction_id) REFERENCES auctions(id),
    INDEX auction_amount (auction_id, amount)
) ENGINE=InnoDB;

CREATE TABLE admins (
    id INT AUTO_INCREMENT PRIMARY KEY,
    email VARCHAR(254) NOT NULL UNIQUE,
    password_hash VARCHAR(512) NOT NULL
) ENGINE=InnoDB;

-- Testdata

-- Admin. Lösenord: Admin123!
INSERT INTO admins (email, password_hash) VALUES (
    'admin@example.com',
    'AQAAAAIAAYagAAAAEG5+166xeR+RGI27HpZdTRL8qg0hMqr9LKe4G4JdOHCQOct3/JSuxik+jycQXeLnTQ=='
);

-- Användare. Lösenord för båda: Test123!
INSERT INTO users (email, password_hash) VALUES (
    'seller@example.com',
    'AQAAAAIAAYagAAAAEGJKZdC3LRYw+EB9sl71ghPu1edo7/rBeXBIlhV7BldDMGT7dtIwN5EbagT8nXO7xA=='
);

INSERT INTO users (email, password_hash) VALUES (
    'buyer@example.com',
    'AQAAAAIAAYagAAAAEGJKZdC3LRYw+EB9sl71ghPu1edo7/rBeXBIlhV7BldDMGT7dtIwN5EbagT8nXO7xA=='
);
