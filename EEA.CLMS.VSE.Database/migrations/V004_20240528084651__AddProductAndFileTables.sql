CREATE TYPE product_type AS ENUM ();

CREATE TABLE product (
    product_id                      serial PRIMARY KEY,
    product_type                    product_type NOT NULL,
    product_name                    text NOT NULL,
    years                           text NOT NULL,
    is_using_internal_s3_service    bool,
    internal_product_dataset        text,
    external_s3_endpoint            text,
    external_bucket_name            text,
    external_access_key_id          text,
    external_secret                 text
);

CREATE TABLE product_validation_step_configuration (
    product_validation_step_configuration_id    serial PRIMARY KEY,
    product_id                                  int NOT NULL,
    validation_step                             text NOT NULL,
    is_enabled                                  bool,
    FOREIGN KEY (product_id) REFERENCES product (product_id)
);

CREATE TYPE file_type AS ENUM ();

CREATE TABLE file (
    file_id         serial PRIMARY KEY,
    display_name    text NOT NULL,
    s3_filename     text NOT NULL,
    uploaded_at     timestamp NOT NULL,
    user_id         text NOT NULL,
    file_type       file_type NOT NULL,
    FOREIGN KEY (user_id) REFERENCES public.asp_net_users (id)
);

CREATE TABLE product_type_boundary (
    product_type_boundary_id    serial PRIMARY KEY,
    product_type                product_type NOT NULL,
    boundary_file_id            int NOT NULL,
    FOREIGN KEY (boundary_file_id) REFERENCES file (file_id)
);
