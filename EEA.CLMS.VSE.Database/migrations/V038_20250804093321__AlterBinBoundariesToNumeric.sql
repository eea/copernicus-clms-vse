-- The column was previously int but we now want to allow floating point bin boundaries
ALTER TABLE public.validation_job
ALTER COLUMN bin_boundaries TYPE numeric[]
USING bin_boundaries::numeric[];
