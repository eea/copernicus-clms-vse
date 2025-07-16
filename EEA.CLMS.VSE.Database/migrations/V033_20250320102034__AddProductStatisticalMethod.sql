CREATE TYPE estimator_method AS ENUM ('stratified_estimator', 'ratio_estimator_with_indicator_function');

ALTER TABLE public.product_layer 
ADD COLUMN estimator_method estimator_method;

UPDATE public.product_layer
SET estimator_method = 'ratio_estimator_with_indicator_function';

ALTER TABLE public.product_layer 
ALTER COLUMN estimator_method SET NOT NULL;