-- Existing validation datasets with vector products will have map_column set to NULL.
-- This means the user will need to update these existing validation datasets with a map_column via the VSE.
ALTER TABLE public.validation_dataset_version
ADD COLUMN map_column text;
