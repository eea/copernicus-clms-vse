ALTER TABLE activity ALTER activity_type TYPE TEXT;

DROP TYPE activity_type;
CREATE TYPE activity_type AS ENUM ();
ALTER TYPE activity_type ADD VALUE IF NOT EXISTS 'upload_file';
ALTER TYPE activity_type ADD VALUE IF NOT EXISTS 'object_created';
ALTER TYPE activity_type ADD VALUE IF NOT EXISTS 'step_enabled';
ALTER TYPE activity_type ADD VALUE IF NOT EXISTS 'step_disabled';
ALTER TYPE activity_type ADD VALUE IF NOT EXISTS 'comment_added';
ALTER TYPE activity_type ADD VALUE IF NOT EXISTS 'validation_dataset_created';
ALTER TYPE activity_type ADD VALUE IF NOT EXISTS 'job_step_started';
ALTER TYPE activity_type ADD VALUE IF NOT EXISTS 'job_step_complete';
ALTER TYPE activity_type ADD VALUE IF NOT EXISTS 'job_step_incomplete';
ALTER TYPE activity_type ADD VALUE IF NOT EXISTS 'job_step_failed';
ALTER TYPE activity_type ADD VALUE IF NOT EXISTS 'job_step_skipped';
ALTER TYPE activity_type ADD VALUE IF NOT EXISTS 'job_created';
ALTER TYPE activity_type ADD VALUE IF NOT EXISTS 'job_started';
ALTER TYPE activity_type ADD VALUE IF NOT EXISTS 'job_complete';
ALTER TYPE activity_type ADD VALUE IF NOT EXISTS 'job_failed';

ALTER TABLE activity ALTER activity_type TYPE activity_type USING activity_type::activity_type;

ALTER TABLE activity ADD COLUMN product_layer_id INT
CONSTRAINT activity_product_layer_id_fkey REFERENCES product_layer (product_layer_id)
ON UPDATE CASCADE ON DELETE CASCADE;

ALTER TABLE activity ADD COLUMN product_layer_validation_step_configuration_id INT
CONSTRAINT activity_product_layer_validation_step_configuration_id_fkey REFERENCES product_layer_validation_step_configuration (product_layer_validation_step_configuration_id)
ON UPDATE CASCADE ON DELETE CASCADE;
