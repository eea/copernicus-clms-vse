CREATE TYPE application_user_type AS ENUM ('user', 'administrator');

ALTER TABLE asp_net_users
    ADD name text null;

ALTER TABLE asp_net_users
    ADD last_login timestamptz null;

 ALTER TABLE asp_net_users
    DROP COLUMN user_type;

ALTER TABLE asp_net_users
    ADD COLUMN user_type application_user_type DEFAULT 'user';
