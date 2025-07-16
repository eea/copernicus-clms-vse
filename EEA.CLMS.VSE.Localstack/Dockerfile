FROM gresau/localstack-persist:3
EXPOSE 4566

RUN apt update && \
    apt install -y dos2unix

RUN pip install awscli-local[ver1]

COPY inithooks/ready.d/create-s3-buckets.sh /etc/localstack/init/ready.d/

#NOTE: chmod not done as part of copy, as caused issues within testcontainers for integration testing
RUN dos2unix /etc/localstack/init/ready.d/create-s3-buckets.sh && \
    chmod -R 777 /etc/localstack/init/ready.d/create-s3-buckets.sh
