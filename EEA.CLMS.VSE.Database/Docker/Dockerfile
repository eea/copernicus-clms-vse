FROM postgis/postgis:16-3.4 as build
RUN apt update && \
    apt install -y dos2unix

COPY ConfigureEnvironment.sql /build/ConfigureEnvironment.sql

# Files copied to here, will be run as part of the init, see https://hub.docker.com/_/postgres/ for details
COPY configure.sh /docker-entrypoint-initdb.d/configure.sh

#NOTE: chmod not done as part of copy, as caused issues within testcontainers for integration testing
RUN dos2unix /docker-entrypoint-initdb.d/configure.sh && \
  chmod -R 644 /build/ConfigureEnvironment.sql && \
  chmod -R 777 /docker-entrypoint-initdb.d/configure.sh 

# NOTE: PostgreSQL restarts during first initialization, so --start-period and --start-interval increased
#       to prevent false positive healthcheck (and subsequent flyway errors) during first init
HEALTHCHECK --start-period=30s --start-interval=30s --interval=5s --timeout=3s \
  CMD pg_isready -d "${POSTGRES_DB}" -U ${POSTGRES_USER} || exit 1
