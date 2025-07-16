CREATE TABLE asp_net_roles
(
    id text not null primary key,
    name text NULL UNIQUE,
    normalized_name text NULL UNIQUE,
	concurrency_stamp text NULL
);

CREATE INDEX ON asp_net_roles USING btree
    (normalized_name);


CREATE TABLE asp_net_role_claims
(
    id serial not null primary key,
    role_id text NOT NULL,
    claim_type text NULL,
    claim_value text NULL,
    FOREIGN KEY (role_id) REFERENCES asp_net_roles (id) MATCH SIMPLE ON DELETE CASCADE
);

CREATE INDEX ON asp_net_role_claims USING btree
    (id);

    
CREATE TABLE asp_net_users
(
	id text NOT NULL primary key,
	user_name text NULL,
	normalized_user_name text NULL,
	email text NULL,
	normalized_email text NULL,
	email_confirmed boolean NOT NULL,
	password_hash text NULL,
	security_stamp text NULL,
	concurrency_stamp text NULL,
	phone_number text NULL,
	phone_number_confirmed boolean NOT NULL,
	two_factor_enabled boolean NOT NULL,
	lockout_end timestamptz NULL,
	lockout_enabled boolean NOT NULL,
	access_failed_count int NOT NULL,
	user_type int NOT NULL DEFAULT cast(0 as int),
	is_active boolean NOT NULL DEFAULT true
); 

CREATE INDEX ON asp_net_users USING btree
    (normalized_email);
	
CREATE INDEX ON asp_net_users USING btree
    (normalized_user_name);

CREATE TABLE asp_net_user_claims
(
    id serial not null primary key,
    user_id text not null,
    claim_type text NULL,
    claim_value text NULL,
    FOREIGN KEY (user_id) REFERENCES asp_net_users (id) MATCH SIMPLE ON DELETE CASCADE
);

CREATE INDEX ON asp_net_user_claims USING btree
    (user_id);

CREATE TABLE asp_net_user_logins
(
    login_provider text NOT NULL,
    provider_key text NOT NULL,
    provider_display_name text NULL,
    user_id text NULL,
    PRIMARY KEY (login_provider, provider_key),
    FOREIGN KEY (user_id) REFERENCES asp_net_users (id) MATCH SIMPLE ON DELETE CASCADE
);

CREATE INDEX ON asp_net_user_logins USING btree
    (user_id);

CREATE TABLE asp_net_user_roles
(
    user_id text not null,
    role_id text not null,
    PRIMARY KEY (user_id, role_id),
    FOREIGN KEY (role_id) REFERENCES asp_net_roles (id) MATCH SIMPLE ON DELETE CASCADE,
    FOREIGN KEY (user_id) REFERENCES asp_net_users (id) MATCH SIMPLE ON DELETE CASCADE
);

CREATE INDEX ON asp_net_user_roles USING btree
    (role_id);

CREATE TABLE asp_net_user_tokens
(
	user_id text NOT NULL,
	login_provider text NOT NULL,
	name text NOT NULL,
	value text NULL,
    PRIMARY KEY (user_id, login_provider, name),
    FOREIGN KEY (user_id) REFERENCES asp_net_users (id) MATCH SIMPLE ON DELETE CASCADE
);
