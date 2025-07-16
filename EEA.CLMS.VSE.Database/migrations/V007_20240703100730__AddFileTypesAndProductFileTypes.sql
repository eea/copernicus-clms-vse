-- Make boolean not null
ALTER TABLE product_validation_step_configuration ALTER COLUMN is_enabled SET NOT NULL;

-- Add enum values
ALTER TYPE product_type ADD VALUE 'categorical_vector';
ALTER TYPE product_type ADD VALUE 'categorical_raster';
ALTER TYPE product_type ADD VALUE 'continuous_vector';
ALTER TYPE product_type ADD VALUE 'continuous_raster';

ALTER TYPE file_type ADD VALUE 'boundary';
ALTER TYPE file_type ADD VALUE 'blind_validation';
ALTER TYPE file_type ADD VALUE 'plausibility_validation';
ALTER TYPE file_type ADD VALUE 'extracted_blind_validation';
ALTER TYPE file_type ADD VALUE 'extracted_plausibility_validation';
