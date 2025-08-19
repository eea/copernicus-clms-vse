CREATE TABLE report_style (
    report_style_id serial PRIMARY KEY,
    name text NOT NULL,
    vse_file_id int NOT NULL,
    FOREIGN KEY (vse_file_id) REFERENCES vse_file (vse_file_id)
);

ALTER TYPE file_type ADD VALUE 'report_style_document';
ALTER TYPE file_type ADD VALUE 'output_docx';
