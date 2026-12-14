![CI](https://github.com/kiyote/Kiyote.Code/actions/workflows/ci.yml/badge.svg?branch=main)
![coverage](https://github.com/kiyote/Kiyote.Code/blob/badges/.badges/main/coverage.svg?raw=true)

# Kiyote.Code

One NuGet package for the .NET 10 Kiyote libraries: AWS, Buffers, Data, Files,
Geometry, Imaging, Mathematics, and Simulations. The package retains the
original library DLL names and namespaces. Tests, benchmarks, profilers, and
visualizers are in the solution but are not shipped.

Component documentation lives with
[AWS](src/Kiyote/AWS/README.md),
[Buffers](src/Kiyote/Buffers/README.md),
[Data](src/Kiyote/Data/README.md),
[Files](src/Kiyote/Files/README.md),
[Geometry](src/Kiyote/Geometry/README.md),
[Imaging](src/Kiyote/Imaging/README.md),
[Mathematics](src/Kiyote/Mathematics/README.md),
and [Simulations](src/Kiyote/Simulations/README.md).

To migrate a consumer, replace the individual Kiyote package references with
`Kiyote.Code`. Do not reference the old packages alongside it: both would
provide the same assembly names. The combined package brings in the third-party
dependencies for all its libraries.

## Build, test, and pack

```powershell
dotnet build Kiyote.Code.slnx -c Release
dotnet test Kiyote.Code.slnx -c Release --no-build
dotnet pack pack/Kiyote.Code.csproj -c Release -o artifacts/nuget
```

The SQL Server integration tests need a reachable SQL Server instance and a user
that can create and drop temporary databases. Set `KIYOTE__DATA__SQLSERVER__DATASOURCE`,
`KIYOTE__DATA__SQLSERVER__USERID`, `KIYOTE__DATA__SQLSERVER__PASSWORD`, and
`KIYOTE__DATA__SQLSERVER__CONNECTIONSTRINGPROVIDER` (`Builder`). Without SQL
Server, run the rest of the suite with `--filter
"FullyQualifiedName!~Kiyote.Data.SqlServer.IntegrationTests"`.

CI collects coverage from the full test suite, including the SQL Server tests.
On successful pushes to `main`, it combines the coverage reports and publishes
the line coverage badge to the `badges` branch at `.badges/main/coverage.svg`.
Pull request and release runs do not update the badge.

## Release

Run the **Release Kiyote.Code** workflow from `main` with the intended NuGet
version. Leave `publish` unchecked to run the tests and download the package
without pushing it. Before checking `publish`, configure NuGet.org trusted
publishing for `kiyote/Kiyote.Code` and `release.yml`, and verify the package
ID and version are available. The workflow publishes only `Kiyote.Code`.

## Clean up filemodes
```bash
find . -name .git -prune -o -type f ! -perm /111 ! -perm 0644 -exec chmod 644 {} +
find . -name .git -prune -o -type d ! -perm 0755 -exec chmod 755 {} +
```
