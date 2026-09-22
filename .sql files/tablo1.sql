DROP DATABASE IF EXISTS gamequest_db;
CREATE DATABASE gamequest_db CHARACTER SET utf8mb4;
USE gamequest_db;


CREATE TABLE Users (
  user_id       INT AUTO_INCREMENT PRIMARY KEY,
  username      VARCHAR(50) NOT NULL UNIQUE,
  password_hash VARCHAR(255) NOT NULL,
  role          ENUM('admin','player') DEFAULT 'player',
  created_at    DATETIME DEFAULT CURRENT_TIMESTAMP,
  last_active   DATETIME
);

CREATE TABLE Characters (
  character_id  INT AUTO_INCREMENT PRIMARY KEY,
  user_id       INT NOT NULL,
  name          VARCHAR(100) NOT NULL,
  level         INT DEFAULT 1,
  xp            INT DEFAULT 0,
  xp_to_next    INT DEFAULT 100,
  hp            INT DEFAULT 100,
  mana          INT DEFAULT 50,
  strength      INT DEFAULT 10,
  agility       INT DEFAULT 10,
  intelligence  INT DEFAULT 10,
  skill_points  INT DEFAULT 5,
  gold          INT DEFAULT 0,
  FOREIGN KEY (user_id) REFERENCES Users(user_id) ON DELETE CASCADE
);

CREATE TABLE Items (
  item_id        INT AUTO_INCREMENT PRIMARY KEY,
  name           VARCHAR(100) NOT NULL,
  description    TEXT,
  rarity         ENUM('Common','Uncommon','Rare','Epic','Legendary') DEFAULT 'Common',
  slot_type      ENUM('Weapon','Helmet','Chest','Legs','Boots','Ring','None') DEFAULT 'None',
  stat_bonus_str INT DEFAULT 0,
  stat_bonus_agi INT DEFAULT 0,
  stat_bonus_int INT DEFAULT 0,
  base_attack    INT DEFAULT 0,
  base_defence   INT DEFAULT 0,
  value          INT DEFAULT 0,
  drop_weight    FLOAT DEFAULT 1.0
);

CREATE TABLE Inventory (
  inventory_id  INT AUTO_INCREMENT PRIMARY KEY,
  character_id  INT NOT NULL,
  item_id       INT NOT NULL,
  quantity      INT DEFAULT 1,
  is_equipped   BOOLEAN DEFAULT FALSE,
  obtained_at   DATETIME DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (character_id) REFERENCES Characters(character_id) ON DELETE CASCADE,
  FOREIGN KEY (item_id) REFERENCES Items(item_id) ON DELETE CASCADE
);


CREATE TABLE Skills (
  skill_id          INT AUTO_INCREMENT PRIMARY KEY,
  name              VARCHAR(100) NOT NULL,
  description       TEXT,
  required_points   INT DEFAULT 1,
  req_level         INT DEFAULT 1,
  mana_cost         INT DEFAULT 0,
  stat_effect_type  VARCHAR(50),
  stat_effect_value INT DEFAULT 0
);


CREATE TABLE Skill_Prerequisites (
  skill_id              INT NOT NULL,
  prerequisite_skill_id INT NOT NULL,
  PRIMARY KEY (skill_id, prerequisite_skill_id),
  FOREIGN KEY (skill_id) REFERENCES Skills(skill_id) ON DELETE CASCADE,
  FOREIGN KEY (prerequisite_skill_id) REFERENCES Skills(skill_id) ON DELETE CASCADE
);


CREATE TABLE Character_Skills (
  character_skill_id INT AUTO_INCREMENT PRIMARY KEY,
  character_id       INT NOT NULL,
  skill_id           INT NOT NULL,
  is_unlocked        BOOLEAN DEFAULT FALSE,
  unlocked_at        DATETIME,
  FOREIGN KEY (character_id) REFERENCES Characters(character_id) ON DELETE CASCADE,
  FOREIGN KEY (skill_id) REFERENCES Skills(skill_id) ON DELETE CASCADE
);


CREATE TABLE Enemies (
  enemy_id         INT AUTO_INCREMENT PRIMARY KEY,
  name             VARCHAR(100) NOT NULL,
  enemy_type       VARCHAR(50),
  level_range_min  INT DEFAULT 1,
  level_range_max  INT DEFAULT 10,
  xp_reward        INT DEFAULT 0,
  gold_drop_chance FLOAT DEFAULT 0.5,
  description      TEXT
);

CREATE TABLE Chests (
  chest_id    INT AUTO_INCREMENT PRIMARY KEY,
  chest_name  VARCHAR(100) NOT NULL,
  location    VARCHAR(100),
  req_level   INT DEFAULT 1,
  is_locked   BOOLEAN DEFAULT FALSE,
  gold_amount INT DEFAULT 0
);

CREATE TABLE Loot_Tables (
  loot_id      INT AUTO_INCREMENT PRIMARY KEY,
  enemy_id     INT DEFAULT NULL,
  chest_id     INT DEFAULT NULL,
  item_id      INT DEFAULT NULL,
  gold_amount  INT DEFAULT 0,
  drop_chance  FLOAT NOT NULL,
  min_quantity INT DEFAULT 1,
  max_quantity INT DEFAULT 1,
  FOREIGN KEY (enemy_id) REFERENCES Enemies(enemy_id) ON DELETE SET NULL,
  FOREIGN KEY (chest_id) REFERENCES Chests(chest_id) ON DELETE SET NULL,
  FOREIGN KEY (item_id) REFERENCES Items(item_id) ON DELETE SET NULL
);


CREATE TABLE Market_Items (
  market_id    INT AUTO_INCREMENT PRIMARY KEY,
  item_id      INT NOT NULL UNIQUE,
  price        INT NOT NULL,
  stock        INT DEFAULT -1,
  is_available BOOLEAN DEFAULT TRUE,
  FOREIGN KEY (item_id) REFERENCES Items(item_id) ON DELETE CASCADE
);

CREATE TABLE Market_Transactions (
  transaction_id INT AUTO_INCREMENT PRIMARY KEY,
  character_id   INT NOT NULL,
  item_id        INT NOT NULL,
  price_paid     INT NOT NULL,
  purchase_date  DATETIME DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (character_id) REFERENCES Characters(character_id) ON DELETE CASCADE,
  FOREIGN KEY (item_id) REFERENCES Items(item_id) ON DELETE CASCADE
);

-- ============================================================
-- ADVANCED QUERIES
-- ============================================================

-- Q1: Top 10 Characters by Combat Power Score

SELECT u.username, c.name AS character_name, c.level,
  (c.strength * 2 + c.agility + c.intelligence) AS combat_power, c.gold,
  RANK() OVER (ORDER BY (c.strength * 2 + c.agility + c.intelligence) DESC) AS power_rank
FROM Characters c JOIN Users u ON c.user_id = u.user_id
ORDER BY power_rank LIMIT 10;

-- Q2: Item Drop Rate Analysis per Enemy

SELECT e.name AS enemy_name, e.enemy_type, i.name AS item_name,
  i.rarity, lt.drop_chance, lt.min_quantity, lt.max_quantity, lt.gold_amount
FROM Loot_Tables lt JOIN Enemies e ON lt.enemy_id = e.enemy_id
LEFT JOIN Items i ON lt.item_id = i.item_id
ORDER BY e.name, lt.drop_chance DESC;

-- Q3: Skill Unlock Funnel (Bottleneck Detection)

SELECT s.name AS skill_name, s.req_level,
  COUNT(cs.character_skill_id) AS total_assigned,
  SUM(CASE WHEN cs.is_unlocked THEN 1 ELSE 0 END) AS total_unlocked,
  ROUND(SUM(CASE WHEN cs.is_unlocked THEN 1 ELSE 0 END) * 100.0 / NULLIF(COUNT(cs.character_skill_id),0), 2) AS unlock_rate_pct
FROM Skills s LEFT JOIN Character_Skills cs ON s.skill_id = cs.skill_id
GROUP BY s.skill_id, s.name, s.req_level ORDER BY unlock_rate_pct ASC;

-- Q4: Per-Character Inventory Value Report

SELECT c.name AS character_name, c.level, c.gold,
  SUM(i.value * inv.quantity * CASE i.rarity
    WHEN 'Common' THEN 1.0 WHEN 'Uncommon' THEN 1.5
    WHEN 'Rare' THEN 2.5 WHEN 'Epic' THEN 4.0 WHEN 'Legendary' THEN 8.0 ELSE 1.0
  END) AS inventory_value
FROM Characters c JOIN Inventory inv ON c.character_id = inv.character_id
JOIN Items i ON inv.item_id = i.item_id
GROUP BY c.character_id, c.name, c.level, c.gold ORDER BY inventory_value DESC;


-- Q5: Skill Prerequisite Integrity Check

SELECT c.name AS character_name, s.name AS unlocked_skill, sp2.name AS missing_prereq
FROM Character_Skills cs JOIN Characters c ON cs.character_id = c.character_id
JOIN Skills s ON cs.skill_id = s.skill_id
JOIN Skill_Prerequisites sp ON s.skill_id = sp.skill_id
JOIN Skills sp2 ON sp.prerequisite_skill_id = sp2.skill_id
WHERE cs.is_unlocked = TRUE AND NOT EXISTS (
  SELECT 1 FROM Character_Skills cs2
  WHERE cs2.character_id = cs.character_id AND cs2.skill_id = sp.prerequisite_skill_id
  AND cs2.is_unlocked = TRUE);

-- Q6: Most Equipped Item per Slot Type

SELECT slot_type, item_name, equip_count FROM (
  SELECT i.slot_type, i.name AS item_name, COUNT(*) AS equip_count,
    RANK() OVER (PARTITION BY i.slot_type ORDER BY COUNT(*) DESC) AS rnk
  FROM Inventory inv JOIN Items i ON inv.item_id = i.item_id
  WHERE inv.is_equipped = TRUE GROUP BY i.slot_type, i.item_id, i.name
) ranked WHERE rnk = 1 ORDER BY slot_type;

-- Q7: Market Sales Potential

SELECT i.name AS item_name, i.rarity, mi.price, mi.stock,
  COUNT(inv.inventory_id) AS owners,
  ROUND(COUNT(inv.inventory_id) * 100.0 / (SELECT COUNT(*) FROM Characters), 2) AS ownership_pct
FROM Market_Items mi JOIN Items i ON mi.item_id = i.item_id
LEFT JOIN Inventory inv ON i.item_id = inv.item_id
WHERE mi.is_available = TRUE
GROUP BY mi.market_id, i.name, i.rarity, mi.price, mi.stock
ORDER BY ownership_pct DESC;

-- Q8: Top 5 Most Purchased Items (Popularity Analysis)

SELECT i.name AS item_name, i.rarity, COUNT(mt.transaction_id) AS total_sales, SUM(mt.price_paid) AS total_revenue
FROM Market_Transactions mt JOIN Items i ON mt.item_id = i.item_id
GROUP BY i.item_id, i.name, i.rarity ORDER BY total_sales DESC LIMIT 5;











