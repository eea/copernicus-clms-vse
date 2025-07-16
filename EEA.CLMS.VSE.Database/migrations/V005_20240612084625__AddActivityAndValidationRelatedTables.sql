-- Enums types
CREATE TYPE status AS ENUM ();

CREATE TYPE activity_type AS ENUM ();

-- Activity table
CREATE TABLE activity (
    activity_id     serial PRIMARY KEY,
    activity        text NOT NULL,
    user_id         text,
    activity_type   activity_type NOT NULL,
    created_at      timestamp NOT NULL,
    FOREIGN KEY (user_id) REFERENCES asp_net_users (id)
);

-- Validation module related tables
CREATE TABLE validation_module (
    validation_module_id    serial PRIMARY KEY,
    version                 text NOT NULL
);

CREATE TABLE validation_script (
    validation_script_id    serial PRIMARY KEY,
    name                    text NOT NULL,
    version                 text NOT NULL,
    checksum                text NOT NULL
);

CREATE TABLE validation_module_script (
    validation_module_id    int NOT NULL,
    validation_script_id    int NOT NULL,
	PRIMARY KEY (validation_module_id, validation_script_id),
    FOREIGN KEY (validation_module_id) REFERENCES validation_module (validation_module_id),
    FOREIGN KEY (validation_script_id) REFERENCES validation_script (validation_script_id)
);

-- Validation dataset related tables
CREATE TABLE validation_dataset (
    validation_dataset_id   serial PRIMARY KEY,
    product_id              int NOT NULL,
    FOREIGN KEY (product_id) REFERENCES product (product_id)
);

CREATE TABLE validation_dataset_version (
    validation_dataset_version_id   serial PRIMARY KEY,
    validation_dataset_id           int NOT NULL,
    version                         text NOT NULL,
    created_at                      timestamp NOT NULL,
    FOREIGN KEY (validation_dataset_id) REFERENCES validation_dataset (validation_dataset_id)
);

CREATE TABLE validation_dataset_version_file (
    validation_dataset_version_id   int NOT NULL,
    file_id                         int NOT NULL,
	PRIMARY KEY (validation_dataset_version_id, file_id),
    FOREIGN KEY (validation_dataset_version_id) REFERENCES validation_dataset_version (validation_dataset_version_id),
    FOREIGN KEY (file_id) REFERENCES file (file_id)
);

CREATE TABLE validation_dataset_activity (
    validation_dataset_id   int NOT NULL,
    activity_id             int NOT NULL,
	PRIMARY KEY (validation_dataset_id, activity_id),
    FOREIGN KEY (validation_dataset_id) REFERENCES validation_dataset (validation_dataset_id),
    FOREIGN KEY (activity_id) REFERENCES activity (activity_id)
);

-- Validation job related tables
CREATE TABLE validation_job (
    validation_job_id               serial PRIMARY KEY,
    product_id                      int NOT NULL,
    validation_dataset_id           int NOT NULL,
    validation_dataset_version_id   int NOT NULL,
    validation_module_id            int NOT NULL,
    created_at                      timestamp NOT NULL,
    FOREIGN KEY (product_id) REFERENCES product (product_id),
    FOREIGN KEY (validation_dataset_id) REFERENCES validation_dataset (validation_dataset_id),
    FOREIGN KEY (validation_dataset_version_id) REFERENCES validation_dataset_version (validation_dataset_version_id),
    FOREIGN KEY (validation_module_id) REFERENCES validation_module (validation_module_id)
);

CREATE TABLE validation_job_file (
    validation_job_id   int NOT NULL,
    file_id             int NOT NULL,
	PRIMARY KEY (validation_job_id, file_id),
    FOREIGN KEY (validation_job_id) REFERENCES validation_job (validation_job_id),
    FOREIGN KEY (file_id) REFERENCES file (file_id)
);

-- Validation step related tables
CREATE TABLE validation_step (
    validation_step_id  serial PRIMARY KEY,
    validation_job_id   int NOT NULL,
    name                text NOT NULL,
    is_manual           bool NOT NULL,
    user_id             text,
    status              status NOT NULL,
    started_at          timestamp,
    ended_at            timestamp,
    FOREIGN KEY (validation_job_id) REFERENCES validation_job (validation_job_id),
    FOREIGN KEY (user_id) REFERENCES asp_net_users (id)
);

CREATE TABLE validation_step_file (
    validation_step_id  int NOT NULL,
    file_id             int NOT NULL,
	PRIMARY KEY (validation_step_id, file_id),
    FOREIGN KEY (validation_step_id) REFERENCES validation_step (validation_step_id),
    FOREIGN KEY (file_id) REFERENCES file (file_id)
);

CREATE TABLE validation_step_activity (
    validation_step_id  int NOT NULL,
    activity_id         int NOT NULL,
	PRIMARY KEY (validation_step_id, activity_id),
    FOREIGN KEY (validation_step_id) REFERENCES validation_step (validation_step_id),
    FOREIGN KEY (activity_id) REFERENCES activity (activity_id)
);
