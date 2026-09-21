# Album regression checks

Run from the OnGakiServer directory:

```sh
dotnet run --project tests/AlbumRegressionChecks/AlbumRegressionChecks.csproj
```

These checks validate form input, optional dates and track IDs, cover decoding and aspect ratio, preservation of publication state during editing, UTC conversion, and PostgreSQL translation of access/search queries.

They do not connect to a database, write production data, or test browser interaction. Full integration testing still requires a test database and an authenticated artist account.

The EF Core references match the application's 9.0.9 dependencies, including the relational package used by its private tooling dependency.
