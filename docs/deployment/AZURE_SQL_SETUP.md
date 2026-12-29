# Azure SQL — schema script

## What the script contains

`azure-sql-migrate.sql` is an **idempotent** EF Core migration script. It creates all schemas/tables/indexes and inserts **seed roles** from migrations. It does **not** include demo catalog products (those come from `Database__SeedCatalogOnStartup` in Development only).

Regenerate after schema changes:

```bash
dotnet tool restore
dotnet tool run dotnet-ef migrations script --idempotent \
  -p backend/FoodCommerce.Infrastructure \
  -s backend/FoodCommerce.Api \
  -o docs/deployment/azure-sql-migrate.sql \
  --configuration Release
```

## Apply on Azure SQL

1. In Azure Portal, create a **SQL database** (e.g. name `FoodCommerce`) on your logical server.
2. Open **Query editor** (or use `sqlcmd`/SSMS/Azure Data Studio) as a user with rights to create schemas and tables.
3. Connect to the **FoodCommerce** database (not `master`).
4. Run the full contents of `azure-sql-migrate.sql`.
5. Create an API login/user with **db_datareader** and **db_datawriter** (and **EXECUTE** if you use stored procedures later).
6. Set App Service `ConnectionStrings__FoodCommerce` to that user.
7. On first API deploy, set `BootstrapAdmin__*` once to create the admin user, then remove the password setting.

## sqlcmd example

```bash
sqlcmd -S tcp:<server>.database.windows.net,1433 -d FoodCommerce -U <admin> -P "<password>" -i azure-sql-migrate.sql
```