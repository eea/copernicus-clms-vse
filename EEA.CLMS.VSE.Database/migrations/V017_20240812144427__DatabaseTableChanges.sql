DO $$
	BEGIN
	IF EXISTS(SELECT *
		FROM information_schema.columns
		WHERE table_name='vse_file' and column_name='file_id')
	  THEN
		ALTER TABLE vse_file
		RENAME COLUMN file_id TO vse_file_id;
	END IF;
END $$;

DO $$
BEGIN
IF EXISTS(SELECT *
    FROM information_schema.columns
    WHERE table_name='boundary' and column_name='file_id')
  THEN
	ALTER TABLE boundary
    RENAME COLUMN file_id TO vse_file_id;
END IF;
END $$;

DO $$
	BEGIN
IF EXISTS(SELECT *
    FROM information_schema.columns
    WHERE table_name='validation_job_file' and column_name='file_id')
  THEN
	ALTER TABLE validation_job_file
    RENAME COLUMN file_id TO vse_file_id;
END IF;
END $$;

DO $$
	BEGIN
IF EXISTS(SELECT *
    FROM information_schema.columns
    WHERE table_name='validation_step_file' and column_name='file_id')
  THEN
	ALTER TABLE validation_step_file
    RENAME COLUMN file_id TO vse_file_id;
END IF;
END $$;

DO $$
	BEGIN
IF NOT EXISTS(SELECT *
    FROM information_schema.columns
    WHERE table_name='validation_step' and column_name='fail_job_on_error')
  THEN
	ALTER TABLE validation_step 
    ADD COLUMN fail_job_on_error boolean NOT NULL;
END IF;
END $$;

DO $$
	BEGIN
IF NOT EXISTS(SELECT *
    FROM information_schema.columns
    WHERE table_name='validation_job' and column_name='job_status')
  THEN
	ALTER TABLE validation_job 
    ADD COLUMN job_status status NOT NULL;
END IF;
END $$;


DO $$
	BEGIN
IF NOT EXISTS(SELECT *
    FROM information_schema.columns
    WHERE table_name='validation_dataset' and column_name='value_column')
  THEN
	ALTER TABLE validation_dataset 
    ADD COLUMN value_column text NOT NULL;
END IF;
END $$;



DO $$
	BEGIN
IF NOT EXISTS(SELECT *
    FROM information_schema.columns
    WHERE table_name='vse_file' and column_name='uploaded_at')
  THEN
	ALTER TABLE vse_file
    ALTER COLUMN uploaded_at SET DEFAULT NOW();
END IF;
END $$;


DO $$
	BEGIN
IF NOT EXISTS(SELECT *
    FROM information_schema.columns
    WHERE table_name='product' and column_name='is_product_data_compressed')
  THEN
	ALTER TABLE product
    ADD COLUMN is_product_data_compressed boolean NOT NULL,
    ADD COLUMN product_version_and_revision text NOT NULL;
END IF;
END $$;



DO $$
	BEGIN
IF EXISTS(SELECT *
    FROM information_schema.columns
    WHERE table_name='product' and column_name='internal_product_dataset')
  THEN
	ALTER TABLE product
    RENAME COLUMN internal_product_dataset TO product_dataset_path;

END IF;
END $$;



ALTER TYPE status ADD VALUE IF NOT EXISTS 'started';
ALTER TYPE status ADD VALUE IF NOT EXISTS 'ongoing';
ALTER TYPE status ADD VALUE IF NOT EXISTS 'complete';
ALTER TYPE status ADD VALUE IF NOT EXISTS 'pending';
ALTER TYPE status ADD VALUE IF NOT EXISTS 'skipped';
ALTER TYPE status ADD VALUE IF NOT EXISTS 'failed';

ALTER TYPE activity_type ADD VALUE IF NOT EXISTS 'job_step_started';
ALTER TYPE activity_type ADD VALUE IF NOT EXISTS 'job_step_complete';
ALTER TYPE activity_type ADD VALUE IF NOT EXISTS 'job_step_failed';
ALTER TYPE activity_type ADD VALUE IF NOT EXISTS 'job_step_skipped';
ALTER TYPE activity_type ADD VALUE IF NOT EXISTS 'job_started';
ALTER TYPE activity_type ADD VALUE IF NOT EXISTS 'job_complete';
ALTER TYPE activity_type ADD VALUE IF NOT EXISTS 'job_failed';


