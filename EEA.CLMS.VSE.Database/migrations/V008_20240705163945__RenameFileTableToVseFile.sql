ALTER TABLE file
  RENAME TO vse_file;

ALTER TABLE vse_file
    RENAME COLUMN s3_filename TO internal_filename;
