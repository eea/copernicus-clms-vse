-- Drop not null constraint on user in VSE file table for worker created files won't have user
-- Add default value to VSE file upload datetime
ALTER TABLE vse_file
    ALTER COLUMN user_id DROP NOT NULL,
    ALTER COLUMN uploaded_at SET DEFAULT NOW();


-- Add default value to activity created at
ALTER TABLE activity
    ALTER COLUMN created_at SET DEFAULT NOW();
