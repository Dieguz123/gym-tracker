# Gym Tracker

![CI](https://github.com/Dieguz123/gym-tracker/actions/workflows/ci.yml/badge.svg)

App personale per registrare gli allenamenti in palestra: schede, sessioni, serie con peso e ripetizioni,
storico dei carichi, record personali e volume settimanale per gruppo muscolare.
Include un piccolo diario del ginocchio per tenere traccia di cedimenti e fastidi.

Pensata per essere usata soprattutto da telefono (PWA installabile su iPhone).

## Stack

- **.NET 10** – Blazor Web App con interattività **Server** globale
- **Entity Framework Core** con **SQLite**
- Stile proprio "Night Lift" (CSS in `wwwroot/app.css`, font Barlow Condensed e Inter); Bootstrap solo per le utility
- Grafici in SVG generato lato server, senza librerie JavaScript
- Accesso con una sola password e cookie di autenticazione
- xUnit, con SQLite in memoria
- Docker, Caddy (HTTPS automatico), AWS EC2, GitHub Actions
- IDE: JetBrains Rider

## Struttura

```
GymTracker.slnx
src/
  GymTracker.Web/        # Blazor Web App (UI, servizi, accesso dati)
    Components/          # Pagine e layout Razor
    Data/                # DbContext, entità, migration
    Services/            # Logica applicativa e query (EF Core)
    wwwroot/             # Asset statici, manifest PWA e icone
tests/
  GymTracker.Tests/      # xUnit, SQLite in memoria
Dockerfile               # immagine dell'app
compose.prod.yaml        # app + Caddy, per il server
deploy.sh                # eseguito sul server da GitHub Actions
```

## Avvio in locale

Prerequisiti: [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet restore
dotnet run --project src/GymTracker.Web
dotnet test
```

In sviluppo la password di accesso è `dev` (in `appsettings.Development.json`).
In produzione si imposta con la variabile d'ambiente `Auth__Password`: senza, l'app non parte.

### Database

Il database SQLite viene creato in locale (`gymtracker.db`) e non è versionato.
Le migration vengono applicate automaticamente all'avvio.
Lo strumento `dotnet-ef` è installato come tool locale (versione fissata in `dotnet-tools.json`):

```bash
dotnet tool restore
dotnet ef migrations add <Nome> --project src/GymTracker.Web
dotnet ef database update --project src/GymTracker.Web
```

## Deploy

L'app gira su un'istanza AWS EC2 con Docker Compose, in due container:

- **web**: Caddy, l'unico esposto su internet (porte 80 e 443). Ottiene da solo il certificato HTTPS
  e inoltra tutto all'app, websocket compresi (Blazor Server ne ha bisogno).
- **app**: l'app .NET. Il database SQLite e le chiavi che cifrano il cookie stanno nel volume `gym-data`,
  quindi restano tra un deploy e l'altro (e non serve rifare il login).

### Deploy continuo

A ogni push su `main`, GitHub Actions esegue build e test; solo se passano si collega al server via SSH.
La chiave SSH ha un *forced command* in `authorized_keys`, quindi può eseguire soltanto `deploy.sh`:
`git pull`, poi `docker compose up -d --build`. Se un test fallisce, online resta la versione precedente.

### Prima installazione sul server

```bash
git clone https://github.com/Dieguz123/gym-tracker.git ~/gym-tracker
cd ~/gym-tracker
printf 'DOMAIN=gym.example.com\nGYM_PASSWORD=...\n' > .env
chmod 600 .env
docker compose -f compose.prod.yaml up -d --build
```

Poi: record `A` del dominio verso l'IP del server, e in `~/.ssh/authorized_keys` la chiave di GitHub con
`command="/home/ubuntu/gym-tracker/deploy.sh",no-port-forwarding,no-agent-forwarding,no-pty`.
Segreti del repository: `DEPLOY_SSH_KEY` (chiave privata in base64), `DEPLOY_KNOWN_HOSTS`, `DEPLOY_HOST`.

### Backup

Il database è un solo file nel volume. Per una copia coerente si ferma l'app per un istante
(così SQLite scrive nel file anche le modifiche rimaste nel WAL), si copia e si riavvia:

```bash
docker compose -f compose.prod.yaml stop app
docker compose -f compose.prod.yaml cp app:/data/gymtracker.db ./backup-$(date +%F).db
docker compose -f compose.prod.yaml start app
```

## Roadmap

- [x] 0. Sistemazione repo (README, .gitignore)
- [x] 1. EF Core + SQLite, DbContext registrato in `Program.cs`
- [x] 2. Modello dati (Exercise, WorkoutTemplate, TemplateExercise, WorkoutSession, SetEntry, KneeNote; MuscleGroup come enum), prima migration e seed
- [x] 3. Pagine esercizi e schede (CRUD con validazione)
- [x] 4. Sessione di allenamento ottimizzata per telefono, con confronto con la volta precedente
- [x] 5. Storico e grafico del carico per esercizio
- [x] 6. Record personali e serie settimanali per gruppo muscolare
- [x] 7. Diario del ginocchio con riepilogo copiabile
- [x] 8. PWA, test xUnit, nuovo design, accesso con password, Docker e CI/CD
- [ ] 9. Primo deploy sul server e screenshot

## Screenshot

_In arrivo._
