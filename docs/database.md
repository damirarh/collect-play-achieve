# Database access

## Stack

- SQLite
- EF Core

## Rules

- Code first approach
- Generate migrations for each commit with model changes
- Run migrations during API project startup
  - Restore the local tools with `dotnet tool restore`.
  - Then add migrations from the repository root with `dotnet tool run dotnet-ef migrations add <MigrationName> --output-dir Data/Migrations` (`project` and `startupProject` are configured in `.config/dotnet-ef.json`).
  - Do not make any modifications to the generated files.
- Database file location
  - Data folder is read from the optional `App:DataFolder` setting in `appsettings.json`. Only absolute paths and paths starting with `~` as home-directory shorthand are allowed.
  - When setting is not specified, the data folder defaults to `data` under the process working directory.
  - The database file is `db/collect-play-achieve.db` inside the resolved data folder.

## Security and backups

The database contains user data and data-protection keys. Keys are not separately
encrypted at rest. Restrict access to the database and its backups, and use
appropriate storage encryption for the deployment.

Preserve the database across restarts and include it in backups. Use SQLite's
backup API or stop the application before copying the database so the backup is
consistent, including any pending write-ahead log changes.
