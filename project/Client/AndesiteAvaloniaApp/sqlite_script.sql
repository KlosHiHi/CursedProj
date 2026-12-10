CREATE TABLE "category" (
  "category_id" TEXT PRIMARY KEY NOT NULL,
  "name" TEXT NOT NULL,
  "icon_name" TEXT NOT NULL DEFAULT 'default'
);

CREATE TABLE "draft" (
  "draft_id" TEXT PRIMARY KEY NOT NULL,
  "title" TEXT NOT NULL,
  "category_id" TEXT DEFAULT NULL,
  "last_change_time" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  "creation_time" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  "is_archived" INTEGER NOT NULL DEFAULT 0 CHECK ("is_archived" IN (0, 1)),
  "is_deleted" INTEGER NOT NULL DEFAULT 0 CHECK ("is_deleted" IN (0, 1)),
  FOREIGN KEY ("category_id") REFERENCES "category" ("category_id") ON UPDATE CASCADE
);

CREATE TABLE "note" (
  "note_id" TEXT PRIMARY KEY NOT NULL,
  "title" TEXT NOT NULL,
  "content" TEXT NOT NULL CHECK (json_valid("content")),
  "category_id" TEXT DEFAULT NULL,
  "is_commented" INTEGER NOT NULL DEFAULT 0 CHECK ("is_commented" IN (0, 1)),
  "creation_time" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  "last_change_time" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  "is_archived" INTEGER NOT NULL DEFAULT 0 CHECK ("is_archived" IN (0, 1)),
  "is_deleted" INTEGER NOT NULL DEFAULT 0 CHECK ("is_deleted" IN (0, 1)),
  FOREIGN KEY ("category_id") REFERENCES "category" ("category_id") ON UPDATE CASCADE
);

CREATE TABLE "setting" (
  "id" INTEGER PRIMARY KEY CHECK ("id" = 1) DEFAULT 1,
  "token" TEXT,
  "localdb_name" TEXT,
  "color_theme" INTEGER DEFAULT 0 CHECK ("color_theme" IN (0, 1, 2))
);

CREATE INDEX "idx_draft_category" ON "draft" ("category_id");
CREATE INDEX "idx_note_category" ON "note" ("category_id");