
CREATE TYPE step_type AS ENUM ('automatic', 'manual');


ALTER TABLE product_validation_step_configuration
    ADD COLUMN fail_job_on_error bool NOT NULL,
    ADD COLUMN step_type step_type NOT NULL
