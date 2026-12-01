# EF Core Database-First mapping

The starter already contains `SaigonBiteContext.cs` and POCO entity classes matching `sql/01_Create_SaigonBite.sql`. Run the SQL script first; the app reads the existing schema and does not create tables or run migrations.

If the team changes the SQL schema, refresh the mappings from SQL Server in Visual Studio: open **Tools → NuGet Package Manager → Package Manager Console**, set the Default project to `SaigonBite.Web`, and run:

```powershell
Scaffold-DbContext "Server=.\SQLEXPRESS;Database=SaigonBiteDb;Trusted_Connection=True;TrustServerCertificate=True" Microsoft.EntityFrameworkCore.SqlServer -OutputDir Data/Entities -ContextDir Data -Context SaigonBiteContext -Namespace SaigonBite.Web.Data.Entities -ContextNamespace SaigonBite.Web.Data -NoOnConfiguring -DataAnnotations -Force
```

Review the generated diff and build/test after scaffolding. The command overwrites matching context/entity files. Keep the namespaces the same because the services reference `SaigonBite.Web.Data.SaigonBiteContext` and `SaigonBite.Web.Data.Entities`.
