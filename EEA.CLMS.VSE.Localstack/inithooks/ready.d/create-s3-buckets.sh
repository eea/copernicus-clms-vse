#!/bin/bash
    awslocal --endpoint-url=http://localhost:4566 s3 mb s3://productlayers
    awslocal --endpoint-url=http://localhost:4566 s3 mb s3://datasets
    awslocal --endpoint-url=http://localhost:4566 s3 mb s3://externaldatasets
    awslocal --endpoint-url=http://localhost:4566 s3 mb s3://internaldata
