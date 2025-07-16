
ALTER TABLE validation_dataset_version DROP COLUMN version;

ALTER TABLE activity
    ADD comment text null;

ALTER TABLE validation_dataset_version ADD COLUMN blind_validation_file_id INT
CONSTRAINT validation_dataset_version_blind_validation_file_id_fkey REFERENCES vse_file (file_id)
ON UPDATE CASCADE ON DELETE CASCADE;

ALTER TABLE validation_dataset_version ADD COLUMN plausibility_validation_file_id INT
CONSTRAINT validation_dataset_version_plausibility_validation_file_id_fkey REFERENCES vse_file (file_id)
ON UPDATE CASCADE ON DELETE CASCADE;

DROP TABLE validation_dataset_version_file;