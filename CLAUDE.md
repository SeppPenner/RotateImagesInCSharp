# Project rules for Claude

## What this is

RotateImagesInCSharp is a code example that rotates an image into the orientation it is meant to be
displayed in, based on the EXIF orientation tag (id 274) a camera writes into a JPEG file. The
rotation itself is done by `Image.RotateFlip` from `System.Drawing`, this repository only maps the
eight orientation values onto the matching `RotateFlipType`. The repository is a code example, it is
**not** published as a NuGet package and there is no installer: no `GeneratePackageOnBuild`, no push
script, no `.iss` file. Consumers copy the two files or reference the project.

One solution `src/RotateImagesInCSharp.sln` with exactly two projects:

- `src/RotateImagesInCSharp/RotateImagesInCSharp.csproj`, `OutputType` `WinExe`, `StartupObject`
  `RotateImagesInCSharp.Program`, the actual code plus a `Main` that serves as the usage sample.
- `src/RotateImagesInCSharp.Tests/RotateImagesInCSharp.Tests.csproj`, MSTest, added in version
  1.0.8.0.

Layout inside `src/RotateImagesInCSharp`:

- `AutoRotate.cs` plus `IAutoRotate.cs`: the public entry point. `AutorotateImage` reads the
  orientation tag, rotates the image in place and removes the tag, `AutorotateImages` runs that over
  a list. The private helper `SwitchImageRotation` holds the mapping table and does nothing else,
  keep new logic in that shape.
- `Program.cs`: the demo, three lines in `Main`.
- `GlobalUsings.cs`: all usings of the project.
- `License.txt`: a copy of the root license, copied next to the executable with
  `CopyToOutputDirectory=Always`.

Layout inside `src/RotateImagesInCSharp.Tests`:

- `AutoRotateTests.cs`: the roundtrip for all eight orientations, the removed tag, an image without
  any EXIF data, orientation values outside the standard, the list overload and the empty list.
- `TestDataProvider.cs`: builds the test images in memory. There is no binary fixture in the
  repository, see the "Known quirks" section for how that works and why.
- `GlobalUsings.cs`: all usings of the test project.

Repository root: `README.md` (the only user documentation, with the usage sample), `Changelog.md`,
`License.txt` (MIT), `.gitignore` and `.gitattributes`. The `.editorconfig` sits in `src`, not in the
root. There is no `Updating.md`, no `HowToUse.md` and no screenshots.

## Build

```powershell
dotnet build src/RotateImagesInCSharp.sln
```

```powershell
dotnet test src/RotateImagesInCSharp.sln
```

- Single target framework `net10.0-windows` in both projects, no multi-targeting. The `-windows`
  suffix is required, not cosmetic: `System.Drawing.Common` is Windows only, and without it every
  call into it raises `CA1416`, which is an error here.
- All build properties live directly in the two `.csproj` files and are duplicated there. There is
  **no** `Directory.Build.props` in this repository.
- `TreatWarningsAsErrors` is enabled in both projects, so every warning breaks the build, NuGet
  warnings (`NU****`) from restore included. A clean build reports zero warnings, keep it that way.
- `NU1803` (HTTP source usage during restore) is the one warning suppressed via `NoWarn`. Fix
  warnings instead of extending that list. `NuGetAudit` and `NuGetAuditMode=all` are on, so a
  vulnerable transitive package fails the build too. That is not theory: version 1.0.7.0 stopped
  building because `Microsoft.Windows.Compatibility` 9.0.0 pulled in a vulnerable
  `System.Security.Cryptography.Xml` 9.0.0 (`NU1903`, eight errors on restore).
- Versions come from GitVersion.MsBuild out of the git tags, for example `1.0.9-1` for the first
  commit after tag `1.0.8`. Never edit a version property or an assembly version by hand.
- Restore needs nuget.org. If a private feed is configured globally on the machine and answers 404
  for public packages, restore fails with `NU1301`. Then build with an explicit source:
  `dotnet build src/RotateImagesInCSharp.sln --source https://api.nuget.org/v3/index.json`.
- Tests are MSTest, in the single test project `src/RotateImagesInCSharp.Tests`, which follows the
  same package set as the sibling repositories: `Microsoft.NET.Test.Sdk`, `MSTest.TestAdapter`,
  `MSTest.TestFramework`, `coverlet.collector` and `GitVersion.MsBuild`. `dotnet test` runs 14 tests,
  they need no network and no fixture outside the repository, and they write nothing to disk. Never
  claim a test run happened without running it.
- Running the demo project is **not** a way to verify a change, see the "Known quirks" section.

## Code conventions

Follow the surrounding code, it is consistent throughout every file:

- File header comment block with `<copyright file="..." company="Hämmer Electronics">` and a
  `<summary>`, then the file-scoped namespace.
- XML doc comments on every type and every member, private members included, no exceptions.
  Implementations of an interface member additionally carry `<inheritdoc cref="..."/>` and
  `<seealso cref="..."/>` pointing at that interface.
- `Nullable`, `ImplicitUsings` and `LangVersion latest` are enabled.
- New `using` directives go into the `GlobalUsings.cs` of the respective project, inside the
  existing `#pragma warning disable IDE0065` block, never at the top of a file. The editorconfig
  requires usings inside the namespace (`csharp_using_directive_placement=inside_namespace:warning`),
  which global usings cannot satisfy, that is what the pragma is for. Do not add other pragmas. The
  comment text in that block is German because Visual Studio generated it, leave it alone.
- Fields, properties, methods and events are always accessed with `this.` qualification
  (`dotnet_style_qualification_for_*` at severity `warning`).
- `src/.editorconfig` also enforces braces everywhere, no multiple blank lines, four spaces, CRLF,
  UTF-8 without BOM, file scoped namespaces, `System` usings sorted first and `IDE0005` as warning.
  Analyzer warnings are fixed, not silenced.

## Known quirks

Do not silently "clean up" these, they are existing behaviour:

- **`OutputType` is `WinExe` although the README calls this a library.** There is no window and no
  message loop, `WinExe` only keeps the console from appearing. Everything worth using sits in
  `AutoRotate`, the executable exists so that the example can be started at all. A test project may
  reference the executable project, that is allowed and is what `RotateImagesInCSharp.Tests` does.
- **The demo cannot run anywhere.** `Program.Main` loads
  `C:\Users\whatever\Desktop\abc.jpg`, a placeholder path that exists on no machine, so a run ends
  in an exception before it reaches `AutorotateImage`. The same snippet is the usage sample in the
  README, which is where the path comes from. Judge a change by `dotnet test`, not by running the
  demo, and do not "fix" the path by pointing it at a file of your own.
- **The EXIF tag id 274 is a magic number, three times.** Once in the `Array.IndexOf` check, once in
  `GetPropertyItem` and once in `RemovePropertyItem`. `System.Drawing` offers no constant for it.
- **Only the low byte of the orientation is read.** The tag is stored as a SHORT, so its value spans
  two bytes, and `AutorotateImage` looks at `value[0]` alone. That is correct on every little endian
  machine and for every value the standard defines (1 to 8), which is why it was never a problem.
- **The `switch` has no `default` branch on purpose.** An orientation outside 1 to 8 leaves the image
  untouched, and the tag is removed all the same. `AutorotateImageWithAnUnknownOrientationLeavesTheImageUntouched`
  pins that behaviour down, so a `default` branch that throws would break a test.
- **The tag is removed even for orientation 1**, where nothing was rotated. That is intentional and
  harmless: after the call the pixels are in display orientation, so a tag that says anything at all
  would make the next viewer rotate the image a second time.
- **Nothing is ever saved.** `AutorotateImage` changes the `Image` object in place and returns
  `void`. Writing the result back to disk is the job of the caller, which is also why the removed
  tag only matters once the caller saves.
- **The tests build their own JPEG files at runtime.** `TestDataProvider` draws a 64 by 32 image
  with four differently colored quadrants, applies the transformation a camera with the given
  orientation would have applied, saves that as JPEG and splices a hand written EXIF APP1 segment in
  behind the start of image marker. Two consequences: there is no binary test fixture to keep in
  sync, and the byte table in `InsertOrientationTag` is load bearing, the offsets in it are the EXIF
  layout. The four quadrant colors are needed because width and height alone cannot tell a rotation
  by 90 degrees from one by 270 degrees, and cannot see a mirroring at all. The comparison maps the
  read pixel onto the nearest of the four colors, because JPEG does not store colors exactly.
- **`TestDataProvider.LoadJpeg` deliberately leaks its `MemoryStream`.** GDI+ reads from the stream
  for as long as the image lives, so the stream must not be disposed. It holds managed memory only
  and is collected together with the image.
- **`RuntimeIdentifiers` is set to `win-x64`** in the main project. It has no effect on an ordinary
  build, it only makes `dotnet publish -r win-x64` work without further arguments. Note the plural
  property name with a single value.
- **The README describes the wrong technology.** It says ".Net with WPF", but nothing here uses WPF
  or WinForms, only `System.Drawing`. The linked MSDN page is about the GDI+ property tags, which is
  the part that is actually true.
- **The changelog skips version 1.0.1.0.** Tag `1.0.1` exists, an entry for it does not, and the two
  oldest entries both carry the version 1.0.0.0 with different dates. Do not renumber the history to
  repair that.
- **AppVeyor badge without CI in the repository.** `README.md` links an AppVeyor build that is
  configured outside of this repository. There is no `.github` folder and no pipeline file here.
- **`src/RotateImagesInCSharp.sln.DotSettings`** is tracked and holds nothing but a ReSharper user
  dictionary with the single word `H_00E4mmer`. Leave it alone.
- **`License.txt` exists twice**, in the repository root and in `src/RotateImagesInCSharp`. The
  second one is the one that ends up next to the executable. Change both or neither.
- **`.gitattributes` sets `* text=auto`** and every rule of the Visual Studio template below it is
  commented out. Any binary file added to this repository needs its own rule, otherwise git decides
  by heuristic whether its line endings get normalized.
- **The solution only knows `Any CPU`.** `dotnet sln add` wants to add `x64` and `x86`
  configurations, they were removed again by hand when the test project was added. Do not let a
  tool put them back.

## Releasing

1. Make the change.
2. Add an entry at the top of `Changelog.md` in the existing format:
   `* **Version 1.0.8.0 (2026-08-17)** : Short description.`
3. Commit that.
4. Tag the commit with the plain version number, no `v` prefix (`1.0.8`, `1.0.7`, ...). The existing
   tags are lightweight tags, create new ones the same way.
5. Push the commits and the tag.

The version in the `Changelog.md` has four parts (`1.0.8.0`), the tag has three (`1.0.8`).
GitVersion turns the tag into the assembly version, so an untagged commit produces something like
`1.0.9-1+Branch.master.Sha...`. There is no installer to build and no package to push, so the
release ends with the push.

## Git

- **Never amend a commit.** No `git commit --amend`, not for a typo in the message, not to add a
  forgotten file, not even when the commit is still local. Write a follow-up commit instead. The
  release versions come from tags on exact commits, an amended commit leaves its tag pointing at a
  commit that no longer exists in the branch.

## Writing style

- Commit messages are written **in English only**: short, precise subject line, explanatory body
  when needed.
- Code comments and comments in project files such as `.csproj` are **always English**, regardless
  of the language used in the conversation.
- **No em dashes or en dashes** (`—`, `–`), neither in prose, commit messages, code comments nor
  documentation. Use a regular hyphen, comma, colon, parentheses or a separate sentence.
- German texts (documentation, chat replies) always use real umlauts and ß, never ASCII
  transliterations such as `ae`, `oe`, `ue` or `ss`. Identifiers, file names and configuration keys
  stay unchanged where umlauts are technically undesirable.
