-- Popola il database di FilmAPI: 15 registi, 30 film, 5 cinema, 50 proiezioni.
-- Le date delle proiezioni sono relative alla data corrente (da 7 giorni fa a 17 giorni avanti).
-- Eseguire dopo 01-crea-database.sql. Lo script è rieseguibile: svuota prima le tabelle.
SET NAMES utf8mb4;
USE `film-api-db-malafronte`;

START TRANSACTION;

DELETE FROM `Proiezioni`;
DELETE FROM `Films`;
DELETE FROM `Cinemas`;
DELETE FROM `Registi`;
ALTER TABLE `Proiezioni` AUTO_INCREMENT = 1;
ALTER TABLE `Films` AUTO_INCREMENT = 1;
ALTER TABLE `Cinemas` AUTO_INCREMENT = 1;
ALTER TABLE `Registi` AUTO_INCREMENT = 1;

INSERT INTO `Registi` (`Id`, `Nome`, `Cognome`, `Nazionalità`) VALUES
(1,  'Federico',    'Fellini',    'Italiana'),
(2,  'Akira',       'Kurosawa',   'Giapponese'),
(3,  'Steven',      'Spielberg',  'Americana'),
(4,  'Hayao',       'Miyazaki',   'Giapponese'),
(5,  'Vittorio',    'De Sica',    'Italiana'),
(6,  'Luc',         'Besson',     'Francese'),
(7,  'Michael',     'Curtiz',     'Americana'),
(8,  'Roberto',     'Benigni',    'Italiana'),
(9,  'Peter',       'Weir',       'Australiana'),
(10, 'Dino',        'Risi',       'Italiana'),
(11, 'Sergio',      'Leone',      'Italiana'),
(12, 'Christopher', 'Nolan',      'Britannica'),
(13, 'Quentin',     'Tarantino',  'Americana'),
(14, 'Pedro',       'Almodóvar',  'Spagnola'),
(15, 'Paolo',       'Sorrentino', 'Italiana');

INSERT INTO `Cinemas` (`Id`, `Nome`, `Indirizzo`, `Città`) VALUES
(1, 'Cinema Odeon',         'Piazza dei Cavalieri 1',  'Pisa'),
(2, 'Multisala Arlecchino', 'Via Santa Maria 25',      'Pisa'),
(3, 'Cinema Lumière',       'Via Azzo Gardino 65',     'Bologna'),
(4, 'Cinema Vesuvio',       'Via Toledo 120',          'Napoli'),
(5, 'Cinema Centrale',      'Via Giuseppe Mazzini 14', 'Roma');

INSERT INTO `Films` (`Id`, `Titolo`, `DataProduzione`, `RegistaId`, `Durata`) VALUES
(1,  'La dolce vita',                      '1960-01-01 00:00:00', 1,  174),
(2,  '8½',                                 '1963-01-01 00:00:00', 1,  138),
(3,  'I sette samurai',                    '1954-01-01 00:00:00', 2,  207),
(4,  'Rashomon',                           '1950-01-01 00:00:00', 2,  88),
(5,  'Jurassic Park',                      '1993-01-01 00:00:00', 3,  127),
(6,  'E.T. - L''extraterrestre',           '1982-01-01 00:00:00', 3,  115),
(7,  'La città incantata',                 '2001-01-01 00:00:00', 4,  125),
(8,  'Il castello errante di Howl',        '2004-01-01 00:00:00', 4,  119),
(9,  'Ladri di biciclette',                '1948-01-01 00:00:00', 5,  89),
(10, 'La ciociara',                        '1960-01-01 00:00:00', 5,  100),
(11, 'Il quinto elemento',                 '1997-01-01 00:00:00', 6,  126),
(12, 'Léon',                               '1994-01-01 00:00:00', 6,  110),
(13, 'Casablanca',                         '1942-01-01 00:00:00', 7,  102),
(14, 'La leggenda di Robin Hood',          '1938-01-01 00:00:00', 7,  102),
(15, 'La vita è bella',                    '1997-01-01 00:00:00', 8,  116),
(16, 'Il mostro',                          '1994-01-01 00:00:00', 8,  112),
(17, 'L''attimo fuggente',                 '1989-01-01 00:00:00', 9,  128),
(18, 'The Truman Show',                    '1998-01-01 00:00:00', 9,  103),
(19, 'Il sorpasso',                        '1962-01-01 00:00:00', 10, 105),
(20, 'Profumo di donna',                   '1974-01-01 00:00:00', 10, 103),
(21, 'C''era una volta il West',           '1968-01-01 00:00:00', 11, 165),
(22, 'Il buono, il brutto, il cattivo',    '1966-01-01 00:00:00', 11, 178),
(23, 'Inception',                          '2010-01-01 00:00:00', 12, 148),
(24, 'Interstellar',                       '2014-01-01 00:00:00', 12, 169),
(25, 'Pulp Fiction',                       '1994-01-01 00:00:00', 13, 154),
(26, 'Django Unchained',                   '2012-01-01 00:00:00', 13, 165),
(27, 'Tutto su mia madre',                 '1999-01-01 00:00:00', 14, 101),
(28, 'Parla con lei',                      '2002-01-01 00:00:00', 14, 112),
(29, 'La grande bellezza',                 '2013-01-01 00:00:00', 15, 142),
(30, 'È stata la mano di Dio',             '2021-01-01 00:00:00', 15, 130);

-- 50 proiezioni: i cinema ruotano, i primi 30 film compaiono una volta ciascuno
-- (i*7 mod 30 è una permutazione) e 20 film hanno una seconda proiezione.
INSERT INTO `Proiezioni` (`CinemaId`, `FilmId`, `Data`, `Ora`)
WITH RECURSIVE n (i) AS (
  SELECT 0
  UNION ALL
  SELECT i + 1 FROM n WHERE i < 49
)
SELECT
  (i % 5) + 1,
  ((i * 7) % 30) + 1,
  DATE_ADD(CURDATE(), INTERVAL ((i % 25) - 7) DAY),
  ELT((i % 4) + 1, '15:30:00', '18:00:00', '20:30:00', '22:45:00')
FROM n;

COMMIT;

-- Verifica rapida
SELECT 'Registi' AS Tabella, COUNT(*) AS Righe FROM `Registi`
UNION ALL SELECT 'Films', COUNT(*) FROM `Films`
UNION ALL SELECT 'Cinemas', COUNT(*) FROM `Cinemas`
UNION ALL SELECT 'Proiezioni', COUNT(*) FROM `Proiezioni`;
