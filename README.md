# Frameworks de développement: ASP.NET Core MVC (TP1 to TP3)

Three practical works, each one a **complete, runnable project** that builds on the previous one.

| Folder | Topic | What it contains |
|---|---|---|
| [`TP1`](TP1) | ASP.NET Core MVC and routing | Movie model, controller, views, conventional and attribute routing, optional parameters and constraints, ViewModel (`MovieCustomerViewModel`), static in-memory data |
| [`TP2`](TP2) | EF Core and CRUD | SQL Server (LocalDB) with Code First, `ApplicationDbContext`, seed genres, Genre-Movie 1-N relation, full Movie CRUD, sorting and pagination |
| [`TP3`](TP3) | Relations, seed data, several data stores | Second `DbContext` (rental database), JSON seed data, Guid genres, customers, movie rental across two databases (concurrency and compensation), customer reviews in MongoDB |

Each folder has its own `ASPCoreFirstApp.slnx`. Open the one you want in Visual Studio.

## Requirements
- Visual Studio 2022 or later with the *ASP.NET and web development* workload
- .NET 10 SDK
- SQL Server LocalDB (installed with Visual Studio), TP2 and TP3
- MongoDB on `localhost:27017`, TP3 only (for example `docker run -d -p 27017:27017 mongo`)

## Running each TP

### TP1
Open `TP1/ASPCoreFirstApp.slnx` and press F5. No database needed.
Try `/Movie`, `/Movie/Details/1`, `/Movie/released/2020/03`, `/Movie/CustomerDetails/1`.

### TP2
The EF Core migrations are not committed. Create them once, in the Package Manager Console (project: `ASPCoreFirstApp`):
```
Add-Migration InitialCreate
Update-Database
```
Then press F5 and try `/Genre`, `/Movie`, `/Movie/Create`.

### TP3
Start MongoDB first. With two `DbContext`s, `-Context` is mandatory:
```
Add-Migration CatalogV2 -Context ApplicationDbContext -OutputDir Migrations/Catalog
Update-Database -Context ApplicationDbContext
Add-Migration RentalV1 -Context RentalDbContext -OutputDir Migrations/Rental
Update-Database -Context RentalDbContext
```
This creates two databases: `CinemaDb` (catalogue) and `CinemaRentalDb` (rental).
Then press F5 and try `/Movie`, `/Movie/Details/1` (rent a movie, leave a review), `/Customer`, `/Customer/Light`, `/Customer/Create`.

> If you ran an older TP2 against the same `CinemaDb`, delete that database first: TP3 changes `Genre.Id` from `int` to `Guid`, which cannot be migrated in place.

## After generating migrations
Commit the generated `Migrations/` folders so the schema history is part of the repository.

## Git quick start
```
git init
git add .
git commit -m "TP1, TP2, TP3"
```
