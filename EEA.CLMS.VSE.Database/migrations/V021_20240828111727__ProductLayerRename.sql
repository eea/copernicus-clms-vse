--Tables
ALTER TABLE product
    RENAME TO product_layer;

ALTER TABLE product_validation_step_configuration
    RENAME TO product_layer_validation_step_configuration;

--Columns
ALTER TABLE product_layer
    RENAME COLUMN product_id TO product_layer_id;
ALTER TABLE product_layer
    RENAME COLUMN product_type TO product_layer_type;
ALTER TABLE product_layer
    RENAME COLUMN product_name TO product_layer_name;
ALTER TABLE product_layer
    RENAME COLUMN product_dataset_path TO product_layer_dataset_path;
ALTER TABLE product_layer
    RENAME COLUMN is_product_data_compressed TO is_product_layer_data_compressed;
ALTER TABLE product_layer
    RENAME COLUMN product_version_and_revision TO product_layer_version_and_revision;

ALTER TABLE product_layer_validation_step_configuration
    RENAME COLUMN product_id TO product_layer_id;
ALTER TABLE product_layer_validation_step_configuration
    RENAME COLUMN product_validation_step_configuration_id TO product_layer_validation_step_configuration_id;

ALTER TABLE validation_dataset
    RENAME COLUMN product_id TO product_layer_id;

ALTER TABLE validation_job
    RENAME COLUMN product_id TO product_layer_id;

ALTER TABLE product_layer ADD COLUMN associated_product TEXT NULL;
ALTER TABLE product_layer ADD COLUMN associated_product_suite TEXT NULL;

ALTER TABLE validation_step ADD COLUMN automatic_task_name TEXT NULL;

--Constraints
ALTER TABLE product_layer
    RENAME CONSTRAINT "product_boundary_id_fkey" TO "product_layer_boundary_id_fkey";
ALTER TABLE product_layer
    RENAME CONSTRAINT "product_pkey" TO "product_layer_pkey";

ALTER TABLE product_layer_validation_step_configuration
    RENAME CONSTRAINT "product_validation_step_configuration_product_id_fkey" TO "product_layer_validation_step_configuration_product_layer_id_fkey";
ALTER TABLE product_layer_validation_step_configuration
    RENAME CONSTRAINT "product_validation_step_configuration_pkey" TO "product_layer_validation_step_configuration_pkey";

ALTER TABLE validation_dataset
    RENAME CONSTRAINT "validation_dataset_product_id_fkey" TO "validation_dataset_product_layer_id_fkey";

ALTER TABLE validation_job
    RENAME CONSTRAINT "validation_job_product_id_fkey" TO "validation_job_product_layer_id_fkey";

--Types
ALTER TYPE product_type RENAME TO product_layer_type;
