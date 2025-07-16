-- create the initial roles
CREATE ROLE :adminrole;
CREATE ROLE :restrictedrole;
GRANT :adminrole TO jba;
GRANT :restrictedrole TO jba;

-- create the admin role
CREATE ROLE :projectname WITH LOGIN ENCRYPTED PASSWORD :'password';
GRANT :restrictedrole TO :projectname;
GRANT :adminrole TO :projectname;
ALTER ROLE :projectname SET ROLE TO :adminrole;

-- create the app role
CREATE ROLE :approle WITH LOGIN ENCRYPTED PASSWORD :'password';
GRANT :restrictedrole TO :approle;

-- change the owner to be the admin
ALTER DATABASE :databasename OWNER TO :adminrole;

-- revoke the public role
REVOKE ALL ON DATABASE :databasename FROM public;
GRANT CONNECT ON DATABASE :databasename TO :restrictedrole;

REVOKE ALL ON SCHEMA public FROM public;
ALTER SCHEMA public OWNER TO :adminrole;
GRANT USAGE ON SCHEMA public TO :restrictedrole;

