ALTER TABLE product
    RENAME COLUMN is_using_internal_s3_service TO is_using_internal_vse_service;

ALTER TABLE product
    RENAME COLUMN external_s3_endpoint TO external_file_endpoint;
