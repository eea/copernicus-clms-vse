# Copernicus Land Monitoring Service

## Introduction

The Copernicus Land Monitoring Service ([CLMS](https://land.copernicus.eu/en)) Validation System
Environment (VSE) is designed to assist the European Environment Agency
([EEA](https://www.eea.europa.eu/en)) in the validation of product layers via manual and automated
mechanisms, as well as provide auditing and tracking of the validation process.

## Getting started

To stand up a local copy of the VSE, simply run the following commands in a terminal:

```cmd
set AUTHENTICATION_MICROSOFT_CLIENTID=CONTACT PROJECT MANAGER TO GET VALUE
set AUTHENTICATION_MICROSOFT_CLIENTSECRET=CONTACT PROJECT MANAGER TO GET VALUE
docker compose build
docker compose up -d
```

The local VSE homepage can then be accessed by navigating to `http://localhost` in a browser.
