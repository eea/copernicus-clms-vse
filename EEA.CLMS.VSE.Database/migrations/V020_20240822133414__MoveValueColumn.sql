-- Move the value_column field from the validation_dataset table to the validation_dataset_version table
-- This will allow us to track the value field name on a per version basis

ALTER TABLE validation_dataset DROP COLUMN value_column;

ALTER TABLE validation_dataset_version ADD COLUMN value_column TEXT NOT NULL;