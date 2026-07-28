# StS2ZhFont Steam Workshop workspace

`content/` is generated from `release/StS2ZhFont/` by `tools/build_release.py`.
`image.png` and every image in `previews/` are generated from the original artwork
in `assets/workshop/`; each generated upload image is kept below Steam's 1 MiB limit.

The first upload is configured as `public` in `workshop.json`, so it will be
visible to everyone as soon as the upload completes.

Published item: <https://steamcommunity.com/sharedfiles/filedetails/?id=3773102248>

`mod_id.txt` identifies this item for subsequent updates. Keep that file in this
directory; deleting it would cause the uploader to create a separate workshop item.

From the repository root, use the bundled official Slay the Spire 2 Mod Uploader:

```text
./tools/ModUploader/ModUploader upload \
  -w /Users/timel/Code/Mod/StS2ZhFont/workshop/StS2ZhFont
```
