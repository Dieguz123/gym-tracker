# Gym Tracker

App personale per registrare gli allenamenti in palestra: schede, sessioni, serie con peso e ripetizioni,
storico dei carichi, record personali e volume settimanale per gruppo muscolare.
Include un piccolo diario del ginocchio per tenere traccia di cedimenti e fastidi.

Pensata per essere usata soprattutto da telefono (PWA installabile su iPhone).

## Stack

- **.NET 10** – Blazor Web App con interattività **Server** globale
- **Entity Framework Core** con **SQLite**
- Bootstrap per lo stile di base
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
```

## Avvio in locale

Prerequisiti: [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet restore
dotnet run --project src/GymTracker.Web
dotnet test
```

### Database

Il database SQLite viene creato in locale (`gymtracker.db`) e non è versionato.
Le migration vengono applicate automaticamente all'avvio.
Lo strumento `dotnet-ef` è installato come tool locale (versione fissata in `dotnet-tools.json`):

```bash
dotnet tool restore
dotnet ef migrations add <Nome> --project src/GymTracker.Web
dotnet ef database update --project src/GymTracker.Web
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
- [ ] 8. PWA (manifest fatto), test xUnit (fatti), deploy, screenshot

## Screenshot

_In arrivo._
