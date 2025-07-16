CREATE OR REPLACE VIEW public.v_validation_job_display
 AS
 SELECT j.validation_job_id,
    CONCAT(pl.product_layer_name, ' (', pl.years, ') ', pl.product_layer_version_and_revision) AS formatted_product_layer_name,
    j.created_at,
    j.job_status
   FROM validation_job j
     JOIN product_layer pl ON j.product_layer_id = pl.product_layer_id;
