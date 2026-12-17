# templates

Targets of [honu-blueprint](https://github.com/honu-dotnet/Honu.EntityBlueprint/wiki/Writing-Templates) that live in
this repository; `scripts/generate.sh` passes them by path (`-t templates/<target>`). The built-in targets `ef` and
`mermaid` come with the tool.

| Target | Output | What |
| --- | --- | --- |
| `dto` | `src/mobile/Honu.Starter.Mobile.Model/Entities` | the built-in `dto` target of honu-blueprint 0.2.2 plus the option `entityFlow` |
| `mauiviewmodels` | `src/mobile/Honu.Starter.Mobile/ViewModels` | list, detail and edit view models per entity, the OData stores |
| `mauiviews` | `src/mobile/Honu.Starter.Mobile/Pages` | list, detail and edit pages (XAML), providers, the menu of list pages |

Together they generate what [Honu.Maui's `docs/ai/add-entity.md`](https://github.com/honu-dotnet/Honu.Maui/blob/main/docs/ai/add-entity.md)
describes for one entity, for every entity of the model. The two Maui targets are two calls of the generator because
they write to two folders: every call deletes the `*.g.*` files in its output folder that it did not produce.

## dto: option entityFlow

`targets: { dto: { entityFlow: true } }` makes the root classes implement `IModelEntity` and `IIntIdentifiedObject` of
Honu.Maui.EntityFlow, so the app's screens work on the DTOs directly. `IsNewObject` (`Id == 0`) is an explicit
interface member: it is not serialized and the api contract test does not see it. Without the option the output is the
same as the built-in target's. Keep the copy in step with new versions of honu-blueprint.

## Which entities get screens

Every entity that is not `abstract` and not owned (the dependent side of an `owned` relation). For the sample model:
no screens for `Job` (its derived `PreventiveJob` and `CorrectiveJob` have them) and for `PlanStep`, `JobCheck`,
`LaborEntry`, `PartUsage` (shown read-only on their owner's detail, read with `$expand`).

What the screens show:

| Model | List | Detail | Edit |
| --- | --- | --- | --- |
| display property (`Title`, `Name`, `FullName`, `Subject`, `Number`, `Code`, else the first required string) | bold line, first sort, search | page title | |
| subtitle (`Code`, `Number` or `Email`, other than the display property) | second line, second sort, search | | |
| `string(n)` / `string` | | value (tap to mail / call / open for `Email`, `Phone`, `Url`, `Web` in the name) | `Entry` with `MaxLength` / `Editor` |
| numbers | | value (`decimal(p,s)` with `s` decimals) | `Entry`, numeric keyboard |
| `bool` | | check box | `Switch` |
| enum | | value | `Picker` |
| `date` / `datetime` | | short date / date and time | `DatePicker` / `DatePicker` + `TimePicker`, *Clear* when nullable |
| reference to an entity with screens | | its display text, tap opens its detail | display text, *Select…* (list in select mode), *Clear* when optional |
| reference to an entity without screens | | id | id, numeric |
| owned collection | | read-only list (first three properties) | |
| other collections | | | |

Validation in the edit view model follows the model: required strings, string lengths, required references.
A new entity gets today / now in its required dates. Dates and times are saved as they are shown, without converting time zones.

## Hints

Optional, in the entity's `mauiviews:` mapping (both Maui targets read it):

```yaml
  Technician:
    mauiviews: { display: FullName, subtitle: Email }   # what names a technician in lists and pickers
  AuditRecord:
    mauiviews: { skip: true }                           # no screens
```

A run of another target (`-t ef`) warns that `mauiviews` is not a known target; the warning is harmless.

Options of the Maui targets (`targets: { mauiviews: {...}, mauiviewmodels: {...} }`), with their defaults:
`namespace` (`<model namespace>.Mobile`), `modelNamespace` (the `dto` target's namespace) and, for `mauiviews`,
`modelAssembly` (the model namespace).

## Your code next to the generated code

Never edit `*.g.*`. The classes are `partial`:

* validation: `partial void ValidatePartial(Machine model)` in `ViewModels/MachineEditViewModel.cs`, throw
  `ValidationException` with a message for the user;
* workflow: overrides of `EntityWorkflowProvider` (`ResolveAfterSave`, `CanOpenDetail`, `CreateEditContext`) in
  `Pages/MachineProvider.cs`;
* other members of the view models, as long as the generated code does not define them;
* a page of your own: `mauiviews: { skip: true }` takes the entity out of both Maui targets; write its view models,
  pages, provider and store registration by hand (follow Honu.Maui's `docs/ai/add-entity.md`) and register the provider
  next to `AddAppProviders()`.

Styles the pages use (`FieldCaption`) are in `src/mobile/Honu.Starter.Mobile/Resources/Styles/AppStyles.xaml`.

## Notes for template authors

* `_helpers.sbn` is the same in both Maui targets: change both.
* In Scriban functions variables need a `$` (`$list`); without it they are global and nested calls overwrite them.
* The model's namespace is imported inside the C# namespace, so `Location` (the entity) wins over
  `Microsoft.Maui.Devices.Sensors.Location` of the implicit MAUI usings.
