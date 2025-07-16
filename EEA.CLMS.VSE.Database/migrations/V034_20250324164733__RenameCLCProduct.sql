UPDATE public.product_layer 
SET product_layer_name = 'CLCplus BB Raster'
WHERE product_layer_name = 'CLC+ BB Raster';

UPDATE public.product_layer 
SET associated_product = 'CLC Plus BackBone (CLCplusBB)'
WHERE associated_product = 'CLC Plus BackBone (CLC+BB)';