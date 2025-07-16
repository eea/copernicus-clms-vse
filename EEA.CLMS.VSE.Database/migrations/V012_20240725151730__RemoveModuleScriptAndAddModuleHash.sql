DROP TABLE validation_module_script;

DROP TABLE validation_script;

ALTER TABLE validation_module
    ALTER COLUMN version TYPE integer USING version::integer,
    ADD UNIQUE (version),
    ADD COLUMN hash text NOT NULL UNIQUE,
    ADD COLUMN created_on date NOT NULL DEFAULT NOW();
