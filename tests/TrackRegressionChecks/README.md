# Track regression checks

Run from `OnGakiServer`:

```sh
dotnet run --project tests/TrackRegressionChecks
```

These checks cover MP3/FLAC header validation, empty and oversized uploads, form validation, PostgreSQL query translation and authorization/anti-forgery attributes. They do not connect to a database or write audio files.

Header fixtures are synthetic. Passing these checks does not prove that an entire audio file decodes successfully. End-to-end uploads, PostgreSQL constraints, filesystem cleanup on database failure and browser behavior still require integration testing.

Manual smoke test:

1. Select an artist with edit-release permission, then open Tracks from the dashboard.
2. Upload a real MP3 and a real FLAC. Confirm each file is in the configured web root under `uploads/tracks/{trackId}/`, the track is a draft, and the source is OnGaki.
3. Open Manage, search for an artist and assign a role/position.
4. Create a contributor, return to the track and assign that contributor with a role/position.
5. Create a tag, return and assign it. Repeated submissions must not create duplicate relationships.
6. Try a track belonging to a different artist: management actions must reject it. The files themselves are public static files because they are stored under wwwroot.
7. Confirm previously uploaded App_Data audio remains playable through Tracks/Audio.
