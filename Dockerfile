# Stage 1: build and publish
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Prima solo i file di progetto: il restore resta in cache finché le dipendenze non cambiano.
COPY src/GymTracker.Web/GymTracker.Web.csproj src/GymTracker.Web/
RUN dotnet restore src/GymTracker.Web/GymTracker.Web.csproj

COPY src/GymTracker.Web src/GymTracker.Web
RUN dotnet publish src/GymTracker.Web/GymTracker.Web.csproj -c Release -o /app --no-restore

# Stage 2: runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app

# /data ospita il database SQLite e le chiavi del cookie: è il volume, l'unica cosa che sopravvive ai deploy.
# La cartella appartiene all'utente non privilegiato dell'immagine, così il volume nasce con i permessi giusti.
RUN mkdir -p /data/keys && chown -R $APP_UID /data
COPY --from=build /app .
USER $APP_UID

ENV ASPNETCORE_HTTP_PORTS=8080 \
    ConnectionStrings__GymTracker="Data Source=/data/gymtracker.db" \
    DataProtection__KeysPath=/data/keys \
    TZ=Europe/Rome

EXPOSE 8080
ENTRYPOINT ["dotnet", "GymTracker.Web.dll"]
