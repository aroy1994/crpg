# Meshy pipeline scripts

`MeshyCharacter.ps1` runs the Meshy API v2 steps for one character: Remesh, Resize, Rigging. The whole pipeline
(download, API, Blender, Unity) and what we learned from Rook are in [docs/art/meshy-pipeline.md](../../docs/art/meshy-pipeline.md).

Files go to `Tools/Meshy/` (git-ignored): the owner's downloads in `Tools/Meshy/_incoming/<slug>.glb`, and everything
a run makes in `Tools/Meshy/npc/<slug>/`. The API key comes from the `MESHY_API_KEY` environment variable; the script
never prints or saves it.
