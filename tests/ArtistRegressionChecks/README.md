# Artist profile checks

Run from OnGakiServer: `dotnet run --project tests/ArtistRegressionChecks`.

Checks cover decoded image output, aspect ratios, upload limits, field validation, validation-error handling and authorization attributes. No database connections are made.

Manual integration checks: save a profile with and without images; retry a duplicate slug; upload gallery images; add, edit and remove social links; verify a member without EditProfile cannot submit forms; verify a social-link ID belonging to another artist returns 404. Check files under the configured web root's uploads/artists directory. Existing image files are retained when replaced; failed saves clean up newly written files.
