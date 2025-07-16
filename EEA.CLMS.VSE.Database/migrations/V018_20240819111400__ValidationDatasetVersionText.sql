
ALTER TABLE validation_dataset_version
    ADD COLUMN version text;

    
ALTER TABLE validation_step
    ADD COLUMN step_order int;
    
ALTER TABLE validation_step
    ADD COLUMN description text;
    
ALTER TABLE validation_step
    ADD COLUMN automatic_task_arguments text;