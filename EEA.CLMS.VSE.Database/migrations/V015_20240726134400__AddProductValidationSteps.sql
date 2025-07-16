ALTER TABLE product_validation_step_configuration
    ADD COLUMN step_order int NOT NULL,
    ADD COLUMN automatic_task_name text NOT NULL,
    ADD COLUMN automatic_task_arguments text NOT NULL,
    ADD COLUMN validation_step_description text NOT NULL
