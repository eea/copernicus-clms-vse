FROM mcr.microsoft.com/dotnet/aspnet:8.0-alpine AS base
WORKDIR /app
EXPOSE 8080

# Fix for language localisation not working in alpine
# See https://andrewlock.net/dotnet-core-docker-and-cultures-solving-culture-issues-porting-a-net-core-app-from-windows-to-linux/
# Install cultures (same approach as Alpine SDK image)
RUN apk add --no-cache icu-libs
# Disable the invariant mode (set in base image)
ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false

# check to see if the service is up and running
HEALTHCHECK \
    CMD wget --no-verbose --tries=1 --spider http://localhost:8080/health || exit 1

FROM mcr.microsoft.com/dotnet/sdk:8.0-alpine AS build
RUN apk add --no-cache --update npm

ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["EEA.CLMS.VSE.Web/EEA.CLMS.VSE.Web.csproj", "EEA.CLMS.VSE.Web/"]
RUN dotnet restore "EEA.CLMS.VSE.Web/EEA.CLMS.VSE.Web.csproj"
COPY . .

WORKDIR "/src/EEA.CLMS.VSE.Web/app"
RUN npm install && npm run build -- --env production

WORKDIR "/src/EEA.CLMS.VSE.Web"
RUN dotnet build "EEA.CLMS.VSE.Web.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "EEA.CLMS.VSE.Web.csproj" -c $BUILD_CONFIGURATION -r linux-x64 -o /app/publish /p:UseAppHost=false

FROM base AS final
VOLUME /tmp
WORKDIR /app
COPY --from=publish /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "EEA.CLMS.VSE.Web.dll"]
