# Honu.Starter

**One model. A service and an app.**

You describe your data in one file, `model.blueprint.yaml`. Honu generates an OData service and a mobile app from it.

[![Two terminals and the app on the phone after the change was saved](media/run.png)](media/run.mp4)

**[Watch the whole run, uncut](media/run.mp4)** (4 minutes): from the finished model to a change saved from the phone in
3:56. The first Android build takes 2:31 of that. The .NET SDK, the mobile tools and the packages were already downloaded.

**This is an early preview for .NET developers.** You get a service, a database and an app with lists, details and edit
forms. Business logic, design and authentication are yours to add.

This guide builds a small maintenance app, step by step. You need no knowledge of OData or .NET MAUI.

1. [Describe your app](#1-describe-your-app)
2. [Let AI draft the model](#2-let-ai-draft-the-model)
3. [Review it](#3-review-it)
4. [Generate both sides](#4-generate-both-sides)
5. [Run it](#5-run-it)
6. [Make it yours](#6-make-it-yours)

## Before you start

**Install these:**

| What | Why |
| --- | --- |
| [Git](https://git-scm.com/downloads) | Downloads the code. On Windows it also installs **Git Bash**. |
| [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0) | Builds and runs the service and the mobile app. |
| An Android emulator | Only if you want the app on Android. On Windows you can run it as a desktop app instead. |

**Open a terminal.** On Windows open **Git Bash** and use it for every command in this guide. PowerShell and `cmd`
do not run the scripts.

**Install the mobile tools.** This downloads a few GB. If it asks for administrator rights, open the terminal as
administrator and repeat it.

```bash
dotnet workload install maui
```

On Linux use `maui-android` instead of `maui`.

**Download the code:**

```bash
git clone https://github.com/honu-dotnet/Honu.Starter.git
cd Honu.Starter
```

**Install the generator.** It is called `honu-blueprint` and comes from
[Honu.EntityBlueprint](https://github.com/honu-dotnet/Honu.EntityBlueprint). This installs the version set in
`.config/dotnet-tools.json`, only for this folder:

```bash
dotnet tool restore
dotnet honu-blueprint model.blueprint.yaml --check
```

It works when the last line ends with `OK`.

Stay in the `Honu.Starter` folder. Every command below is run from there.

## 1. Describe your app

Say in one sentence what the app is for and what it keeps track of. Our example:

> A maintenance app for our machines: jobs, locations, technicians.

## 2. Let AI draft the model

Open the `Honu.Starter` folder in an AI coding agent that can run commands, and paste this. Replace the first
sentence with yours.

```text
A maintenance app for our machines: jobs, locations, technicians.

Draft the model for this app in model.blueprint.yaml and replace the sample entities there.
First run "dotnet honu-blueprint --agent-help" and follow the format it describes.
Keep model, namespace and targets as they are.
When you are done, run "dotnet honu-blueprint model.blueprint.yaml --check" and fix every error.
Do not change any other file and do not generate anything yet.
```

No AI? Skip this step and copy the finished model from step 3.

## 3. Review it

AI only suggests, you decide. Open `model.blueprint.yaml` and read the `relations` at the end. That is where a draft
is most often wrong.

| In the file | Meaning |
| --- | --- |
| `1--*` | One machine has many jobs. Every job must have a machine. |
| `0..1--*` | One location has many machines. A machine can be without a location. |
| `*--*` | A job has several technicians and a technician has several jobs. |

For example, the draft may say that a job has only one technician:

```yaml
  - Job.Technician *--0..1 Technician
```

But a job can have several technicians, so change the line to:

```yaml
  - Job.Technicians *--* Technician.Jobs
```

This is the whole finished model. To follow the example exactly, replace everything in `model.blueprint.yaml` with it:

```yaml
model: App
namespace: Honu.Starter
targets:
  ef: { namespace: Honu.Starter.Api.Model }
  dto:
    namespace: Honu.Starter.Mobile.Model
    entityFlow: true
entities:
  Location:
    properties: { Title: string(200) }
  Machine:
    properties:
      Code:  string(30) unique
      Title: string(200)
      InstalledOn: date?
  Job:
    properties: { Subject: string(200) }
  Technician:
    properties: { FullName: string(150) }
relations:
  - Location.Machines 0..1--* Machine.Location
  - Machine.Jobs 1--* Job.Machine
  - Job.Technicians *--* Technician.Jobs
```

Check the file for mistakes:

```bash
dotnet honu-blueprint model.blueprint.yaml --check
```

The output ends with `OK`. If there is an error, it tells you the line number.

## 4. Generate both sides

```bash
bash scripts/generate.sh --reset-db
```

The example model has 23 lines and gives you 44 generated files: 5 for the service and 39 for the mobile app.
`--reset-db` deletes the local database, so that the service creates a new one for the new model.

**Now replace the sample data.** The generator does not touch it, and the old data does not fit the new model, so the
service would not build. Replace everything in `src/api/Honu.Starter.Api/Data/DatabaseInitializer.cs` with:

```csharp
using Honu.Starter.Api.Model;

namespace Honu.Starter.Api.Data;

public static class DatabaseInitializer
{
    public static void Seed(AppDbContext db, bool databaseCreated)
    {
        if (!databaseCreated)
        {
            return;
        }

        var hall = new Location { Title = "Hall A" };
        var lathe = new Machine { Code = "M-001", Title = "CNC lathe", InstalledOn = new DateTime(2019, 5, 1), Location = hall };
        var technician = new Technician { FullName = "Jan Novák" };
        var job = new Job { Subject = "Replace the air filter", Machine = lathe, Technicians = { technician } };

        db.AddRange(hall, lathe, technician, job);
        db.SaveChanges();
    }
}
```

With a model of your own, ask the AI: *"Rewrite DatabaseInitializer.cs for the entities in model.blueprint.yaml."*

## 5. Run it

**Start the service** and leave it running:

```bash
dotnet run --project src/api/Honu.Starter.Api
```

It works when you see these two lines:

```text
OData service app: odata/app, database created: True.
Now listening on: http://localhost:5100
```

Open <http://localhost:5100/odata/app/Machines> in a browser. You see the machine `CNC lathe`.

**Start the app.** Open a second terminal in the same `Honu.Starter` folder. The first build takes a few minutes.

On Windows, as a desktop app:

```bash
dotnet run --project src/mobile/Honu.Starter.Mobile -f net11.0-windows10.0.19041.0
```

On Android, start the emulator first and then run:

```bash
dotnet build src/mobile/Honu.Starter.Mobile -t:Run -f net11.0-android
```

On Android 17 and newer the app asks on the first start whether it may connect to nearby devices. Choose *Allow*:
without it, the app cannot reach the service on your computer.

**Try it.** Open *Machines* from the menu, tap `CNC lathe`, choose *Edit*, change the title to `CNC lathe, line 2` and
save. Refresh the page in the browser: the new title is there.

To stop the service, press `Ctrl+C` in its terminal.

### When something goes wrong

| What you see | What to do |
| --- | --- |
| `NU1101` or `NU1102`, package `Honu...` not found | The packages come from nuget.org. Check your connection and that `dotnet nuget list source` lists it. |
| `NETSDK1147`, a workload must be installed | Run `dotnet workload install maui`. |
| `CS0246` or `CS0103` in `DatabaseInitializer.cs` | The sample data does not match the model. Replace it, see step 4. |
| `no such table` or `no such column` | The database is from an older model. Stop the service and run `bash scripts/generate.sh --reset-db`. |
| `address already in use` | The service is already running in another terminal. Stop it there with `Ctrl+C`. |
| The app starts but shows no data | The service is not running. Start it and keep its terminal open. On Android 17 and newer, also check that you allowed the app to connect to nearby devices. |
| A physical phone shows no data | The app is set up for the emulator. Change the Android `ServiceUrl` in `src/mobile/Honu.Starter.Mobile/appsettings.json` to your computer's address, and let the service listen on the network: start it with `-- --urls http://0.0.0.0:5100`. |

## 6. Make it yours

**Give it your name.** Do this once. It renames the projects, the namespaces and the solution:

```bash
bash scripts/rename.sh Acme.Maintenance
```

From then on, use your name instead of `Honu.Starter` in the paths in this guide.

**Change the model** whenever you need to:

1. Stop the service.
2. Edit `model.blueprint.yaml`.
3. Run `bash scripts/generate.sh --reset-db`. This deletes the data in the local database.
4. Fix `DatabaseInitializer.cs` if it uses something you changed.
5. Start the service and the app again.

**Never edit files with `.g.` in their name**, such as `Machine.g.cs`. The next generating overwrites them. Put your code
in a file of your own next to them, for example `Machine.cs` with a `partial class Machine`.

**To delete everything generated**, run `bash scripts/clean.sh`. Your model, your own code and the local database stay.
The solution does not build until you run `bash scripts/generate.sh` again.

**Before you commit**, rewrite `src/api/Honu.Starter.Api.Tests/ApiTests.cs` and the requests in `Honu.Starter.Api.http`
for your entities; both still use the sample model. Then check everything at once:

```bash
bash scripts/verify.sh
```

It generates, builds and tests the whole solution, and ends with `== OK`.

---

# Reference

You do not need this part to get started.

## What is where

```
model.blueprint.yaml            the model; everything generated (*.g.*, docs/) comes from it
scripts/
  generate.sh                   regenerates the generated code and docs/ (--reset-db also deletes the local database)
  clean.sh                      deletes everything generated: *.g.* in src/ and the diagram in docs/
  rename.sh                     renames the product
  verify.sh                     what CI runs: generated code up to date, build, tests
templates/                      generator targets of this repository: dto, mauiviewmodels, mauiviews
docs/App.md                     diagram of the model

src/shared/                     code used by both api and mobile (empty for now)
src/api/
  Honu.Starter.Api.Model        server model: EF Core entities and AppDbContext
  Honu.Starter.Api              ASP.NET Core app, OData service at http://localhost:5100/odata/app (SQLite app.db)
  Honu.Starter.Api.Tests        api tests and the contract test of the mobile model
src/mobile/
  Honu.Starter.Mobile.Model     client model: DTOs
  Honu.Starter.Mobile           the .NET MAUI app: list, detail and edit screens per entity
  Honu.Starter.Mobile.Tests     every entity is wired, every page can be built

Directory.Packages.props        all package versions
.config/dotnet-tools.json       honu-blueprint, the generator
.github/                        Dependabot and CI
```

More about the parts:

* model format: [Honu.EntityBlueprint wiki](https://github.com/honu-dotnet/Honu.EntityBlueprint/wiki)
* service: [Honu.OData wiki](https://github.com/honu-dotnet/Honu.OData/wiki)
* mobile app: [src/mobile/README.md](src/mobile/README.md)
* what the generated screens show and how to customise them: [templates/README.md](templates/README.md)

The model that comes with the repository is larger than the example above: machines, maintenance plans, service
requests, jobs and parts. It shows enums, mixins, inheritance and owned entities.

## Updates and CI

* Dependabot (`.github/dependabot.yml`) opens pull requests for the packages, honu-blueprint, the SDK in `global.json`
  and the GitHub actions. The repository is also the integration test of the Honu packages.
* CI (`.github/workflows/ci.yml`) runs `scripts/verify.sh` on Linux for every push and pull request.
* When a new honu-blueprint generates different code, `verify.sh` fails with the list of changed files: run
  `scripts/generate.sh` on the pull request branch, review and commit the regenerated code.

## Notes

* Keep the model name `App`. It gives `AppDbContext`, the OData service `app` and `app.db`, so changing the model never
  means renaming them.
* Entity sets are the `DbSet` names (`Machines`, `Jobs`, ...). `http://localhost:5100/odata/app/$metadata` lists them.
* The OData namespace is the service name, so derived types are `#app.PreventiveJob` in `@odata.type`. Creating an
  entity through the set of an abstract type (`Jobs` in the sample model) needs `@odata.type`.
* `$ref`: `@odata.id` absolute, or relative together with `@odata.context` (`.../odata/app/$metadata#$ref`).
  A relative one without it is invalid OData and returns 400.
* Scripts keep LF line endings and generated files too (`.gitattributes`); after `git init` mark the scripts
  executable for Linux and macOS: `git add --chmod=+x scripts/*.sh`.

## License

[MIT](LICENSE)
