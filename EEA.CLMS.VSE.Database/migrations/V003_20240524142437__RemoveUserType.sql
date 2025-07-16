-- Drop the user_type field as going forward the type of user will be determined by a single asp net user role per user
ALTER TABLE public.asp_net_users
DROP COLUMN user_type;

-- Drop application_user_type given we no longer track the user type in the database
DROP TYPE application_user_type;