ALTER TABLE public.validation_job
ADD COLUMN is_first_bin_separate boolean NOT NULL DEFAULT true;
