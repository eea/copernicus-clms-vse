ALTER TABLE activity
    RENAME COLUMN activity TO activity_text;

    
-- Add enum values
ALTER TYPE activity_type ADD VALUE 'upload_file';
ALTER TYPE activity_type ADD VALUE 'object_created';
ALTER TYPE activity_type ADD VALUE 'step_added';
ALTER TYPE activity_type ADD VALUE 'step_removed';
ALTER TYPE activity_type ADD VALUE 'comment_added';