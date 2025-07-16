
-- Types can't be edited easily in Postgres, we must replace the old type with a new version
CREATE TYPE product_layer_type_new AS ENUM ('categorical_raster', 'continuous_raster');

-- Delete any existing data associated with the product layers to delete

-- Delete activities
DELETE FROM activity
USING product_layer, validation_job_file vjf
WHERE activity.vse_file_id = vjf.vse_file_id
  AND vjf.validation_job_id = product_layer.product_layer_id
  AND product_layer.product_layer_type = 'categorical_vector';

DELETE FROM activity
USING product_layer, validation_job vj
WHERE activity.validation_job_id = vj.validation_job_id
  AND vj.product_layer_id = product_layer.product_layer_id
  AND product_layer.product_layer_type = 'categorical_vector';

DELETE FROM activity
USING product_layer, validation_step vs, validation_job vj
WHERE activity.validation_step_id = vs.validation_step_id
  AND vs.validation_job_id = vj.validation_job_id
  AND vj.product_layer_id = product_layer.product_layer_id
  AND product_layer.product_layer_type = 'categorical_vector';

DELETE FROM activity
USING validation_dataset vd, product_layer pl
WHERE activity.validation_dataset_id = vd.validation_dataset_id
  AND vd.product_layer_id = pl.product_layer_id
  AND pl.product_layer_type = 'categorical_vector';

DELETE FROM activity
USING product_layer_validation_step_configuration plvsc, product_layer pl
WHERE activity.product_layer_validation_step_configuration_id = plvsc.product_layer_validation_step_configuration_id
  AND plvsc.product_layer_id = pl.product_layer_id
  AND pl.product_layer_type = 'categorical_vector';

DELETE FROM activity
USING validation_dataset_version vdv, validation_dataset vd, product_layer pl
WHERE activity.validation_dataset_version_id = vdv.validation_dataset_version_id
  AND vdv.validation_dataset_id = vd.validation_dataset_id
  AND vd.product_layer_id = pl.product_layer_id
  AND pl.product_layer_type = 'categorical_vector';

DELETE FROM activity
USING product_layer
WHERE activity.product_layer_id = product_layer.product_layer_id
  AND product_layer.product_layer_type = 'categorical_vector';

-- Other tables

DELETE FROM product_layer_validation_step_configuration
USING product_layer
WHERE product_layer.product_layer_type = 'categorical_vector'
  AND product_layer_validation_step_configuration.product_layer_id = product_layer.product_layer_id;

DELETE FROM validation_step_file
USING validation_step, product_layer
WHERE validation_step_file.validation_step_id = validation_step.validation_step_id 
	AND product_layer.product_layer_type = 'categorical_vector';

-- Need to delete from validation_job_file and validation_step_file first due to FK constraints but vse files don't have a link themselves so need to track those to delete
CREATE TEMP TABLE vse_files_to_delete AS 
SELECT vjf.vse_file_id
FROM validation_job_file vjf
JOIN validation_job vj ON vjf.validation_job_id = vj.validation_job_id
JOIN product_layer pl ON vj.product_layer_id = pl.product_layer_id
WHERE pl.product_layer_type = 'categorical_vector'

UNION

SELECT vsf.vse_file_id
FROM validation_step_file vsf
JOIN validation_step vs ON vsf.validation_step_id = vs.validation_step_id
JOIN validation_job vj ON vs.validation_job_id = vj.validation_job_id
JOIN product_layer pl ON vj.product_layer_id = pl.product_layer_id
WHERE pl.product_layer_type = 'categorical_vector';

DELETE FROM validation_step_file
WHERE vse_file_id IN (SELECT vse_file_id FROM vse_files_to_delete);

DELETE FROM validation_job_file
WHERE vse_file_id IN (SELECT vse_file_id FROM vse_files_to_delete);

DELETE FROM vse_file
WHERE vse_file_id IN (SELECT vse_file_id FROM vse_files_to_delete);

DELETE FROM validation_step
USING validation_job, product_layer
WHERE validation_step.validation_job_id = validation_job.validation_job_id
  AND validation_job.product_layer_id = product_layer.product_layer_id
  AND product_layer.product_layer_type = 'categorical_vector';

DELETE FROM validation_job
USING product_layer
WHERE product_layer.product_layer_type = 'categorical_vector'
  AND validation_job.product_layer_id = product_layer.product_layer_id;

DELETE FROM validation_dataset_version
USING validation_dataset, product_layer
WHERE validation_dataset_version.validation_dataset_id = validation_dataset.validation_dataset_id
  AND validation_dataset.product_layer_id = product_layer.product_layer_id
  AND product_layer.product_layer_type = 'categorical_vector';

DELETE FROM validation_dataset
USING product_layer
WHERE product_layer.product_layer_type = 'categorical_vector'
  AND validation_dataset.product_layer_id = product_layer.product_layer_id;

DELETE FROM product_layer
WHERE product_layer.product_layer_type = 'categorical_vector';

ALTER TABLE product_layer ALTER COLUMN product_layer_type TYPE product_layer_type_new USING product_layer_type::text::product_layer_type_new;
DROP TYPE product_layer_type;
ALTER TYPE product_layer_type_new RENAME TO product_layer_type;