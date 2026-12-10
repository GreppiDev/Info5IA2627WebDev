-- Ricrea il database di FilmAPI per MariaDB con lo stesso schema della migrazione
-- 20261210171808_InitialMigrate (opzioni predefinite: InnoDB, charset e collation di default).
-- ATTENZIONE: elimina e ricrea il database, cancellando tutti i dati.

DROP DATABASE IF EXISTS `film-api-db-malafronte`;
CREATE DATABASE `film-api-db-malafronte`;
USE `film-api-db-malafronte`;

CREATE TABLE `Cinemas` (
  `Id` INT NOT NULL AUTO_INCREMENT,
  `Nome` VARCHAR(100) NOT NULL,
  `Indirizzo` VARCHAR(200) NOT NULL,
  `Città` VARCHAR(100) NOT NULL,
  CONSTRAINT `PK_Cinemas` PRIMARY KEY (`Id`)
);

CREATE TABLE `Registi` (
  `Id` INT NOT NULL AUTO_INCREMENT,
  `Nome` VARCHAR(100) NOT NULL,
  `Cognome` VARCHAR(100) NOT NULL,
  `Nazionalità` VARCHAR(50) NOT NULL,
  CONSTRAINT `PK_Registi` PRIMARY KEY (`Id`)
);

CREATE TABLE `Films` (
  `Id` INT NOT NULL AUTO_INCREMENT,
  `Titolo` VARCHAR(200) NOT NULL,
  `DataProduzione` DATETIME(6) NOT NULL,
  `RegistaId` INT NOT NULL,
  `Durata` INT NOT NULL,
  CONSTRAINT `PK_Films` PRIMARY KEY (`Id`),
  CONSTRAINT `FK_Films_Registi_RegistaId` FOREIGN KEY (`RegistaId`)
    REFERENCES `Registi` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `Proiezioni` (
  `Id` INT NOT NULL AUTO_INCREMENT,
  `CinemaId` INT NOT NULL,
  `FilmId` INT NOT NULL,
  `Data` DATE NOT NULL,
  `Ora` TIME(6) NOT NULL,
  CONSTRAINT `PK_Proiezioni` PRIMARY KEY (`Id`),
  CONSTRAINT `FK_Proiezioni_Cinemas_CinemaId` FOREIGN KEY (`CinemaId`)
    REFERENCES `Cinemas` (`Id`) ON DELETE CASCADE,
  CONSTRAINT `FK_Proiezioni_Films_FilmId` FOREIGN KEY (`FilmId`)
    REFERENCES `Films` (`Id`) ON DELETE CASCADE
);

CREATE INDEX `IX_Films_RegistaId` ON `Films` (`RegistaId`);
CREATE INDEX `IX_Proiezioni_CinemaId` ON `Proiezioni` (`CinemaId`);
CREATE INDEX `IX_Proiezioni_FilmId` ON `Proiezioni` (`FilmId`);

-- Tabella di storico di EF Core: evita che `dotnet ef database update`
-- tenti di rieseguire la migrazione iniziale su uno schema già creato.
CREATE TABLE `__EFMigrationsHistory` (
  `MigrationId` VARCHAR(150) NOT NULL,
  `ProductVersion` VARCHAR(32) NOT NULL,
  CONSTRAINT `PK___EFMigrationsHistory` PRIMARY KEY (`MigrationId`)
);

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261210171808_InitialMigrate', '11.0.0');
