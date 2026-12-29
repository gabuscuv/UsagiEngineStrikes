# Building the bundled NukedOPL3Sharp 1.3.1 source

Corresponding source: `third_party/NukedOPL3Sharp-c6171530c68403fa05ec659e155b8f382bb979d0-source.zip`
(upstream GitHub archive of commit `c6171530c68403fa05ec659e155b8f382bb979d0`,
which is the commit recorded in the `NukedOPL3Sharp` 1.3.1 NuGet package).

The package's compiled `NukedOPL3Sharp.dll` is the unmodified upstream binary.
If you need to rebuild it from the bundled source:

```sh
# .NET SDK 10 is required for the net10.0 target used by the modern host.
unzip NukedOPL3Sharp-c6171530c68403fa05ec659e155b8f382bb979d0-source.zip
cd NukedOPL3Sharp-c6171530c68403fa05ec659e155b8f382bb979d0
dotnet build NukedOPL3Sharp/NukedOPL3Sharp.csproj -c Release -f net10.0
# Output: NukedOPL3Sharp/bin/Release/net10.0/NukedOPL3Sharp.dll
```

`NukedOPL3Sharp.dll` is licensed **LGPL-2.1-only** (see
`LICENSES/LGPL-2.1.txt`, upstream `LICENSE`, and `THIRD_PARTY_NOTICES.md`).
It is shipped only with the modern `net10.0` host as an unmodified, separate,
replaceable assembly; see [RELINKING.md](../RELINKING.md).
