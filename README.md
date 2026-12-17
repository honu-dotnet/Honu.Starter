# Honu.Starter

A starting point for an app on Honu: fork it, replace the model, regenerate everything. The model is written
once in `model.blueprint.yaml`; [Honu.EntityBlueprint](https://github.com/honu-dotnet/Honu.EntityBlueprint/wiki)
generates the server and the client code from it, [Honu.OData](https://github.com/honu-dotnet/Honu.OData/wiki)
publishes it as an OData v4 service and the mobile app (.NET MAUI with Honu.Maui) uses it.

The repository is also the integration test of the Honu packages: Dependabot keeps them up to date and CI checks
every update. The sample model is a small CMMS (machines, maintenance plans, service requests, jobs, parts).

```
model.blueprint.yaml            the model; everything generated (*.g.*, docs/) comes from it
scripts/
  generate.sh                   regenerates the generated code and docs/ (--reset-db also deletes the local database)
  rename.sh                     renames the product after forking: scripts/rename.sh Acme.Maintenance
  verify.sh                     what CI runs: generated code up to date, build, tests
templates/                      generator targets of this repository: dto, mauiviewmodels, mauiviews (templates/README.md)
docs/App.md                     mermaid diagram of the model

src/shared/                     code used by both api and mobile (empty for now)
src/api/
  Honu.Starter.Api.Model        server model: EF Core entities and AppDbContext (Entities/*.g.cs)
  Honu.Starter.Api              ASP.NET Core app, OData service "app" at http://localhost:5100/odata/app (SQLite app.db)
  Honu.Starter.Api.Tests        api tests and the contract test of the mobile model
src/mobile/
  Honu.Starter.Mobile.Model     client model: DTOs with INotifyPropertyChanged and IModelEntity (Entities/*.g.cs)
  Honu.Starter.Mobile           the .NET MAUI app (Honu.Maui.EntityFlow): list, detail and edit screens per entity
                                (Pages/*.g.*, ViewModels/*.g.cs), see src/mobile/README.md
  Honu.Starter.Mobile.Tests     domain contract test of the app: every entity wired, every page can be built

Directory.Packages.props        all package versions (Central Package Management)
.config/dotnet-tools.json       honu-blueprint, the generator (local tool)
.github/                        Dependabot and CI
```

Requirements: the .NET SDK from `global.json` (or newer), the .NET MAUI workload (`dotnet workload install maui`;
on Linux `maui-android`) and bash. On Windows bash comes with
[Git for Windows](https://gitforwindows.org/) (Git Bash); run the scripts there.

## Run

```bash
dotnet run --project src/api/Honu.Starter.Api
scripts/verify.sh
```

The mobile app (`src/mobile/Honu.Starter.Mobile`) talks to the running api: start it from your IDE, or
`dotnet build src/mobile/Honu.Starter.Mobile -t:Run -f net10.0-android` with an Android emulator running.

`http://localhost:5100/odata/app/$metadata` shows the service; sample requests are in
`src/api/Honu.Starter.Api/Honu.Starter.Api.http`. The database is created and filled with initial data
(`src/api/Honu.Starter.Api/Data/DatabaseInitializer.cs`) on the first start.

## Make it yours

1. fork the repository (or *Use this template* on GitHub)
2. `scripts/rename.sh Acme.Maintenance`: the projects, namespaces and the solution get your name
3. replace the content of `model.blueprint.yaml` with your model
   (format: `dotnet honu-blueprint --agent-help`, or the [Blueprint wiki](https://github.com/honu-dotnet/Honu.EntityBlueprint/wiki))
4. `scripts/generate.sh --reset-db`
5. rewrite the sample data (`Data/DatabaseInitializer.cs`), the sample requests (`.http`) and `ApiTests` for your entities
6. `scripts/verify.sh`, commit

The model name `App` gives `AppDbContext`, the OData service `app` and `app.db`; keep it, so changing the model
never means renaming them.

## Change the model

1. edit `model.blueprint.yaml`
2. `scripts/generate.sh --reset-db` (an existing database is not recreated)
3. `scripts/verify.sh`

Never edit `*.g.*`: put hand-written members in partial classes in their own files (e.g. `Entities/Machine.cs`,
`ViewModels/MachineEditViewModel.cs`). The mobile screens follow the model on their own: an entity added to the model
gets its list, detail and edit pages and a menu item (what they show, hints and how to customise:
[templates/README.md](templates/README.md)).

## Updates and CI

* Dependabot (`.github/dependabot.yml`) opens pull requests for the packages in `Directory.Packages.props`, for
  honu-blueprint in `.config/dotnet-tools.json`, for the SDK in `global.json` and for the GitHub actions.
  Honu packages, Microsoft packages and test packages each come in one grouped pull request.
* CI (`.github/workflows/ci.yml`) runs `scripts/verify.sh` on Linux for every push and pull request.
* When a new honu-blueprint generates different code, `verify.sh` fails with the list of changed files: run
  `scripts/generate.sh` on the pull request branch, review and commit the regenerated code.

## Notes

* Entity sets are the `DbSet` names (`Machines`, `Jobs`, `PreventiveJobs`, ...). The OData namespace is the
  service name, so derived types are `#app.PreventiveJob` / `#app.CorrectiveJob` in `@odata.type`.
* `Job` is abstract: `POST Jobs` needs `@odata.type`, or post to `PreventiveJobs` / `CorrectiveJobs`.
* `$ref`: `@odata.id` absolute, or relative together with `@odata.context` (`.../odata/app/$metadata#$ref`).
  A relative one without it is invalid OData and returns 400.
* Scripts keep LF line endings and generated files too (`.gitattributes`); after `git init` mark the scripts
  executable for Linux and macOS: `git add --chmod=+x scripts/*.sh`.
* Honu.Maui is not on nuget.org yet. The mobile projects build against a checkout of it next to this repository
  (`../Honu.Maui`, see `HonuMauiSrc` in `Directory.Build.props`); without one they need the packages
  `Honu.Maui.EntityFlow(.OData)` in the version of `Directory.Packages.props`, so CI fails until they are published.
