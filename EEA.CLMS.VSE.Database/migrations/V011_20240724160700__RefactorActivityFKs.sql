
ALTER TABLE activity ADD COLUMN validation_dataset_id INT
CONSTRAINT activity_validation_dataset_id_fkey REFERENCES validation_dataset (validation_dataset_id)
ON UPDATE CASCADE ON DELETE CASCADE;

ALTER TABLE activity ADD COLUMN validation_step_id INT
CONSTRAINT activity_validation_step_id_fkey REFERENCES validation_step (validation_step_id)
ON UPDATE CASCADE ON DELETE CASCADE;

ALTER TABLE activity ADD COLUMN validation_job_id INT
CONSTRAINT activity_validation_job_id_fkey REFERENCES validation_job (validation_job_id)
ON UPDATE CASCADE ON DELETE CASCADE;

ALTER TABLE activity ADD COLUMN vse_file_id INT
CONSTRAINT activity_vse_file_id_fkey REFERENCES vse_file (file_id)
ON UPDATE CASCADE ON DELETE CASCADE;

ALTER TABLE activity DROP COLUMN activity_text;

DROP TABLE validation_dataset_activity;
DROP TABLE validation_step_activity;
