
ALTER TABLE product_layer_validation_step_configuration
    ADD COLUMN prevent_disable BOOLEAN NOT NULL DEFAULT FALSE;
