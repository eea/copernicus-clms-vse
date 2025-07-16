-- Drop table relating product type to boundary file
DROP TABLE product_type_boundary;

-- Create boundary table
CREATE TABLE boundary (
    boundary_id     serial PRIMARY KEY,
    name            text NOT NULL,
    file_id         int NOT NULL,
    FOREIGN KEY (file_id) REFERENCES file (file_id)
);

-- Add boundary to product
ALTER TABLE product
    ADD COLUMN boundary_id int NOT NULL,
    ADD FOREIGN KEY (boundary_id) REFERENCES boundary (boundary_id);
