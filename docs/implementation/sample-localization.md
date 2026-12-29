# Sample Localization (English / Spanish / French)

All samples now expose English, Spanish and French UI translations through the Alis language
extension (`Alis.Extension.Language.Translator`). `alis.sample.rogue` and
`alis.sample.ancient.wars.sparta` already used their own translator facades; the remaining samples,
including `alis.sample.empty`, use the shared `SampleLocalization` facade added to the translator
extension.

## Runtime behavior

- Each sample initializes `SampleLocalization` in a static constructor through the generated
  AOT-safe `Alis.Core.Aspect.Memory.Generator.ResourceAnchor.ReadText` accessor and installs
  `UiBatch.TextTranslator = SampleLocalization.Translate`. Game code no longer performs
  `Type.Assembly` or manifest-resource reflection directly.
- `SampleLocalization.Initialize(Assembly)` remains available for tests and compatibility; the
  sample delegates can be switched between assemblies or reader delegates deterministically.
- `UiBatch.Text` resolves every rendered string through the active translation table. Because
  titles, HUD labels, menu items, instructions and debug labels all flow through `UiBatch.Text`,
  changing language updates the whole UI immediately without rebuilding menus or game logic.
- **F8** cycles **English -> Español -> Français -> English** in every newly localized sample.
  Main menu titles show an `F8` hint. Existing Rogue (`L` / menu option) and Sparta controls keep
  their original language switching behavior.
- Exact string entries are used for static UI text. Phrase rules also translate dynamic HUD labels
  whose keys end or start with a separator/whitespace (for example `"SCORE "`, `"Wave "`, `" HP"`),
  preserving the dynamic numbers and values.

## Files and resources

- Shared facade: `1_Presentation/Extension/Language/Translator/src/SampleLocalization.cs`
- UI hook: `4_Operation/Graphic/src/Ui/UiBatch.cs` (`TextTranslator` static callback)
- Per-sample tables: `2_Application/Alis/samples/<sample>/src/Localization/strings-en.json`,
  `strings-es.json` and `strings-fr.json`.
- Sample and test projects reference `Alis.Extension.Language.Translator.csproj`; sample projects
  embed `Localization/strings-*.json` as manifest resources, keeping the embedded asset-pack counts
  and sample asset catalogs unchanged.
- The generated `ResourceAnchor` also exposes `LoadAsset()` for `Alis.Assets.assets.zip`
  (used by Rogue localization) and `ReadText(fileName)` for embedded localization documents.
  Both generated methods live in the sample assembly, so the reflection they encapsulate is
  trusted generated code and is skipped by the ALIS AOT analyzer.
- The assembly-based `SampleLocalization` path still falls back to reading the same files from
  `Alis.Assets.assets.zip`, matching the Rogue/Sparta asset-pack convention.

## Verification

Every newly localized sample has `LocalizationCompatibilityTests` verifying that:

- English, Spanish and French tables contain the same key set.
- At least one UI entry differs from English in both Spanish and French.
- `TranslateForLanguage` returns the localized text without changing the active language.

`Alis.Sample.Rogue.Test` and `Alis.Sample.Ancient.Wars.Sparta.Test` continue to verify their
existing three-language catalogs. The later UI polish pass documented in
`docs/implementation/sample-ui-polish.md` added labels and hints introduced by the redesigned
menus, HUDs, sliders, panels and language chips to the same English/Spanish/French tables without
breaking key parity.
