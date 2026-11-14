# Quarantine Zone

SEN0416 Game Programming - team project (Unity 6, URP).

## First-time setup
1. Install **Unity 6000.4.10f1** from Unity Hub (use exactly this version).
2. Install **GitHub Desktop** and sign in.
3. Accept the repository invitation, then in GitHub Desktop: **File > Clone repository > QuarantineZone**.
4. Unity Hub > **Add > Add project from disk** > select the cloned `QuarantineZone` folder.
   The first opening takes 5-10 minutes (Unity rebuilds the Library folder).

## Every time you work
1. GitHub Desktop: **Fetch origin**, then **Pull origin** (get the latest changes).
2. Work in Unity. Save the scene (Ctrl+S).
3. GitHub Desktop: write a short summary, **Commit to main**, then **Push origin**.

## Team rules
- Only one person edits a scene at a time. Tell the group before you open a scene.
- Make your work as prefabs or in your own test scene, then add it to the main scene.
- Never commit the `Library`, `Temp` or `Logs` folders (the .gitignore already blocks them).
- Commit small and often, with a clear message ("Add zombie patrol AI", "Fix door trigger").
