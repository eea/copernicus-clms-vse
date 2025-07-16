-- Fix typo in the word Weighted

UPDATE public.product_layer_validation_step_configuration
SET validation_step = 'Weighted Confusion Matrix (Whole Extent)'
WHERE validation_step = 'Weighed Confusion Matrix (Whole Extent)';
