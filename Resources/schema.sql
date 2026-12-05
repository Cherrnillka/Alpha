-- Таблица настроек для каждого отдельного Discord-сервера (Multi-Guild)
CREATE TABLE IF NOT EXISTS guild_settings (
    guild_id INTEGER PRIMARY KEY,
    config_json TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS blocked (
    guild_id INTEGER NOT NULL DEFAULT 0,
    userid INTEGER NOT NULL,
    time INTEGER NOT NULL,
    PRIMARY KEY (guild_id, userid)
);

CREATE TABLE IF NOT EXISTS characters (
    guild_id INTEGER NOT NULL DEFAULT 0,
    userid INTEGER NOT NULL,
    name TEXT NOT NULL,
    au TEXT NOT NULL,
    channel INTEGER NOT NULL,
    anketolog INTEGER NOT NULL
);

CREATE TABLE IF NOT EXISTS economy (
    guild_id INTEGER NOT NULL DEFAULT 0,
    userid INTEGER NOT NULL,
    money INTEGER NOT NULL DEFAULT 0,
    currency TEXT NOT NULL,
    PRIMARY KEY (guild_id, userid, currency)
);

CREATE TABLE IF NOT EXISTS inventories (
    guild_id INTEGER NOT NULL DEFAULT 0,
    userid INTEGER NOT NULL,
    name TEXT NOT NULL,
    description TEXT NOT NULL,
    amount INTEGER NOT NULL DEFAULT 1,
    PRIMARY KEY (guild_id, userid, name)
);

CREATE TABLE IF NOT EXISTS rp_categories (
    guild_id INTEGER NOT NULL DEFAULT 0,
    categoryid INTEGER NOT NULL,
    PRIMARY KEY (guild_id, categoryid)
);

CREATE TABLE IF NOT EXISTS rp_likes (
    guild_id INTEGER NOT NULL DEFAULT 0,
    userid INTEGER NOT NULL,
    likes INTEGER NOT NULL DEFAULT 0,
    dislikes INTEGER NOT NULL DEFAULT 0,
    PRIMARY KEY (guild_id, userid)
);

CREATE TABLE IF NOT EXISTS rp_xp (
    guild_id INTEGER NOT NULL DEFAULT 0,
    userid INTEGER NOT NULL,
    symbols INTEGER NOT NULL DEFAULT 0,
    PRIMARY KEY (guild_id, userid)
);

CREATE TABLE IF NOT EXISTS tags (
    guild_id INTEGER NOT NULL DEFAULT 0,
    tag TEXT NOT NULL,
    value TEXT NOT NULL,
    author INTEGER NOT NULL,
    PRIMARY KEY (guild_id, tag)
);

CREATE TABLE IF NOT EXISTS used_character (
    guild_id INTEGER NOT NULL DEFAULT 0,
    userid INTEGER NOT NULL,
    name TEXT NOT NULL,
    PRIMARY KEY (guild_id, userid)
);

CREATE TABLE IF NOT EXISTS warns (
    guild_id INTEGER NOT NULL DEFAULT 0,
    id INTEGER NOT NULL,
    userid INTEGER NOT NULL,
    grade INTEGER NOT NULL,
    reason TEXT NOT NULL,
    PRIMARY KEY (guild_id, userid, id)
);

CREATE TABLE IF NOT EXISTS staff (
    guild_id INTEGER NOT NULL DEFAULT 0,
    userid INTEGER NOT NULL,
    name TEXT NOT NULL,
    description TEXT NOT NULL,
    competence TEXT NOT NULL,
    age INTEGER NOT NULL,
    exp INTEGER NOT NULL,
    vocation INTEGER NOT NULL,
    status TEXT NOT NULL,
    schedule TEXT NOT NULL,
    admin INTEGER NOT NULL,
    PRIMARY KEY (guild_id, userid)
);

CREATE TABLE IF NOT EXISTS valentine (
    guild_id INTEGER NOT NULL DEFAULT 0,
    userid INTEGER NOT NULL,
    hearts INTEGER NOT NULL DEFAULT 0,
    PRIMARY KEY (guild_id, userid)
);

CREATE TABLE IF NOT EXISTS achievements (
    guild_id INTEGER NOT NULL DEFAULT 0,
    id INTEGER NOT NULL,
    name TEXT NOT NULL,
    emoji TEXT NOT NULL,
    descr TEXT NOT NULL,
    user_id INTEGER,
    PRIMARY KEY (guild_id, id)
);

CREATE TABLE IF NOT EXISTS clans (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    guild_id INTEGER NOT NULL DEFAULT 0,
    name TEXT NOT NULL,
    level INTEGER NOT NULL DEFAULT 0,
    owner INTEGER NOT NULL,
    role INTEGER NOT NULL,
    color INTEGER NOT NULL DEFAULT 0,
    description TEXT NOT NULL,
    party TEXT NOT NULL,
    max_char INTEGER NOT NULL DEFAULT 0,
    UNIQUE (guild_id, owner),
    UNIQUE (guild_id, role)
);

CREATE TABLE IF NOT EXISTS nrp (
    guild_id INTEGER NOT NULL DEFAULT 0,
    userid INTEGER NOT NULL,
    money REAL NOT NULL DEFAULT 0.0,
    series INTEGER NOT NULL DEFAULT 0,
    date TEXT,
    clan_role INTEGER,
    dover INTEGER NOT NULL DEFAULT 0,
    max_char INTEGER NOT NULL DEFAULT 1,
    PRIMARY KEY (guild_id, userid)
);

CREATE TABLE IF NOT EXISTS users_achiv (
    guild_id INTEGER NOT NULL DEFAULT 0,
    userid INTEGER NOT NULL,
    achivid INTEGER NOT NULL,
    PRIMARY KEY (guild_id, userid, achivid)
);

CREATE TABLE IF NOT EXISTS tickets (
    guild_id INTEGER NOT NULL DEFAULT 0,
    id INTEGER NOT NULL,
    channel_id INTEGER NOT NULL,
    creator_id INTEGER NOT NULL,
    claimed_by INTEGER,
    panel_message_id INTEGER NOT NULL DEFAULT 0,
    topic TEXT NOT NULL,
    links TEXT NOT NULL DEFAULT '',
    details TEXT NOT NULL,
    status TEXT NOT NULL DEFAULT 'Открыт',
    created_at INTEGER NOT NULL,
    closed_by INTEGER,
    closed_at INTEGER,
    resolution TEXT,
    PRIMARY KEY (guild_id, id)
);

-- Индексы для горячих запросов и кросс-серверной аналитики
CREATE INDEX IF NOT EXISTS idx_characters_guild_userid ON characters(guild_id, userid);
CREATE INDEX IF NOT EXISTS idx_characters_guild_anketolog ON characters(guild_id, anketolog);
CREATE INDEX IF NOT EXISTS idx_characters_userid ON characters(userid);
CREATE INDEX IF NOT EXISTS idx_nrp_guild_money ON nrp(guild_id, money DESC);
CREATE INDEX IF NOT EXISTS idx_nrp_userid ON nrp(userid);
CREATE INDEX IF NOT EXISTS idx_clans_guild_role ON clans(guild_id, role);
CREATE INDEX IF NOT EXISTS idx_clans_owner ON clans(owner);
CREATE INDEX IF NOT EXISTS idx_warns_userid ON warns(userid);
CREATE INDEX IF NOT EXISTS idx_tickets_guild_channel ON tickets(guild_id, channel_id);
CREATE INDEX IF NOT EXISTS idx_tickets_guild_creator ON tickets(guild_id, creator_id);
CREATE INDEX IF NOT EXISTS idx_tickets_guild_active ON tickets(guild_id, closed_at);
