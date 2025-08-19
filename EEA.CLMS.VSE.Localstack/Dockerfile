FROM gresau/localstack-persist:3
EXPOSE 4566

ENV SERVICES s3

RUN pip install awscli-local[ver1]

COPY inithooks/ready.d/create-s3-buckets.sh /etc/localstack/init/ready.d/

# NOTE: chmod not done as part of copy, as caused issues within testcontainers for integration testing
RUN chmod -R 777 /etc/localstack/init/ready.d/create-s3-buckets.sh
