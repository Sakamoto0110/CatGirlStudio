# CatGirlStudio

CatGirlStudio is a Windows character studio and image creation pipeline. It
focuses first on original adult feminine characters, including human waifus
and cat-girls. Its OutfitEngine builds outfits from garments, layers, and
piece-specific options.

Start with a pose, customize the character and outfit, then review and
edit the English prompt. Copy it into another tool or generate and edit
images through the OpenAI Images API.

The desktop catalog starts from a cat-girl template, and a character can also
be a human woman. Reusable NPC identities keep one character across a set of
expressions, outfits, and scenes with the same face, body, and personality.

The desktop interface is in Brazilian Portuguese. Prompt building, favorites,
and the image library are local. Generating or editing an image in the app sends
the prompt to OpenAI. Image edits also send the selected source image.

[Product direction](PRODUCT.md) · [Roadmap](ROADMAP.md) · [Catalog guide](docs/catalog.md)

## Build and run

Published Windows x64 packages are available on [GitHub Releases](https://github.com/Sakamoto0110/CatGirlStudio/releases).
Extract a ZIP and run `CatgirlStudio.exe`. Each ZIP has a matching SHA-256 file.

- `CatGirlStudio-win-x64-complete.zip` includes the .NET Desktop Runtime and
  Real-ESRGAN for 2×, 3×, and 4× upscaling. Extract the entire ZIP.
- `CatGirlStudio-win-x64-self-contained.zip` includes the .NET Desktop Runtime.
- `CatGirlStudio-win-x64.zip` is smaller and uses the installed .NET 10 Desktop Runtime.

Build on Windows with the .NET 10 SDK. Both variants include the catalogs and app icon.

```powershell
dotnet publish src/CatgirlStudio.App -c Release
.\publish\CatgirlStudio.exe
```

To build the self-contained variant locally:

```powershell
dotnet publish src/CatgirlStudio.App -c Release --self-contained true -o publish/self-contained
```

Close any running instance from the publish folder before rebuilding it. To try
the app with simulated local images and no API credentials, run:

```powershell
.\publish\CatgirlStudio.exe --fake
```

For live generation, configure a user environment variable named
`OpenAI_CatGirl_API` with your own API key and open the app. Keep the key out of
the repository, prompts, and screenshots. Without a key, the prompt editor and
copy action are still available.

## Working in the studio

1. Pick a pose and customize the character, outfit, background, and framing.
   Lock the fields you want to keep when switching poses or rolling new options.
2. Review the prompt. You can edit it directly before copying or generating.
   After a manual edit, later field changes leave your text in place and show a
   warning. **Voltar ao gerado** restores the generated prompt.
3. Click **Gerar imagem** when the prompt is ready. The button displays a cost
   estimate. The gallery saves a PNG and a JSON sidecar with the submitted prompt,
   selection, and generation details.
4. Select a recent image to restore its settings, including any hand-edited
   generation prompt. Change the fields and review **Ajuste rápido** before
   applying the edit to the selected image. Favorites save reusable setups.

### Image batches

Click **Lote** next to **Gerar imagem** to create several variations at once.
Choose how to create them:

- **Imagens novas** builds a new prompt for each variation from the current fields.
- **Ajustes da imagem escolhida** edits the image selected in the studio and
  changes only the chosen option. Use it to keep the same face across an
  expression set.

Choose what changes: expression, pose, background, ready outfit, or repeated
copies of the same prompt. Select the options and add them to the queue. Pose
variations apply pose defaults the same way as selecting a pose, so lock any
fields you want to keep. Before you generate, the queue shows each variation,
its prompt or edit request, and the estimated total cost.

The batch sends two requests at a time and saves each image as soon as it
arrives. A failed item keeps its error message and can be retried on its own.
Each image's JSON sidecar records the batch ID, item number, and label. Closing
the batch window only hides it, so the batch keeps running.

### Character and wardrobe

Use **Roupa → Peças** to combine garments, underlayers, and accessories. Nightgowns
appear under **Parte de cima** and replace the separate bottom while selected.
The pieces marked **(montar)** under **Montar por partes** are built from
parts. For example, **Blusa (montar)** lets you choose its fit, fabric,
sleeves, collar, and trim. **Saia (montar)**, **Calça (montar)**, and
**Vestido (montar)** add a cut and a length.

**Espécie** switches between a cat-girl and a human woman. A human woman has
no cat ears or tail, and poses and outfits describe her without them. **Sortear
campos** keeps the species; use the field's own dice to roll it.

To build a hairstyle, set **Penteado** to **Montar por partes**. You can then
choose the cut, length, texture, bangs, and finish (**Finalização**). The other
**Penteado** options are ready-made shortcuts. **Formato dos olhos** and
**Marca no rosto** add defining facial features. The **Corpo** group sets
height, build, and drawing proportions. These fields add nothing to the prompt
until you choose a value.

Long lists, such as backgrounds, hair, colors, and outfit pieces, are split into
groups. When one of these lists opens, a search box appears. Matching ignores
case and accents, and searching for a group name shows the whole group. Press
Enter to select the first match.

### NPCs

Click **NPCs** at the top of the studio to keep a character for reuse. **Nova
NPC** saves who she is from the fields on screen: species, face, hair, and
body. Her current outfit becomes her usual outfit. Give her a name, a role,
and a personality. The window saves them as you type.

1. **Retrato de referência** generates a neutral portrait: facing the viewer,
   with a calm expression, on a transparent background, in her usual outfit.
   Choose a framing first. The first portrait becomes her reference. You can
   also use the image chosen in the studio.
2. **Variações** start from the reference. Expressions and outfits are targeted
   edits of it, so only that one thing changes. **Cenas** creates a new image
   with a new pose, framing, and background, and attaches the reference so she
   stays the same character. Add the variations to the queue, check the
   estimated cost, and click **Gerar**.

Each image enters her set for review. Click an image, or click **Revisar**, to
compare it with the reference side by side. Approve it, or mark what drifted:
**Rosto**, **Silhueta**, or **Proporções**. For an expression or outfit edit on
a transparent background, the app compares the outline with the reference and
suggests a silhouette or proportion change. **Refazer** generates a variation
again, and **Usar como referência** makes the next variations start from that
image. When no image remains to review, **Aceitar conjunto** copies the
approved images to `npcs\<name>` in the image folder, with an `npc.json` that
lists them.

**Abrir no estúdio** opens her reference portrait in the studio and locks her
species, face, hair, and body fields. Each NPC image's JSON sidecar names the
NPC and what the image shows. NPCs are saved in `npcs.json` with the
favorites.

### Colors, layout, and files

Use **Outra cor…** on a supported color field to enter a custom hex color.
Drag the panel dividers to resize them, or double-click one to reset it.

By default, state, favorites, and NPCs live in `%AppData%\CatgirlStudio`, and images
live in the Windows Pictures folder under `Catgirls\api`. Wallpaper presets crop
to 2560×1080, 1920×1080, or 1080×1920 on save.

## Optional upscaling

The app can upscale PNGs locally by 2×, 3×, or 4× using Real-ESRGAN and its
`realesr-animevideov3` models. The complete ZIP includes the upscaler in the
`realesrgan\` folder and its [third-party notices](third-party/realesrgan/NOTICE.md).
For the smaller app packages, use the optional
[Real-ESRGAN Windows Vulkan ZIP](https://github.com/xinntao/Real-ESRGAN/releases/download/v0.2.5.0/realesrgan-ncnn-vulkan-20220424-windows.zip)
as a separate download. Extract it into a `realesrgan\` folder beside
`CatgirlStudio.exe`, with `realesrgan-ncnn-vulkan.exe` and the `models\` folder
directly inside. Upscaling requires a Vulkan-capable GPU and driver. In a
development checkout, the app also looks in `tools\bin\realesrgan-ncnn-vulkan\`.

Upscaling processes color and transparency separately before merging them. TTA
uses additional passes and takes longer. Results go in folders such as `2x` or
`4x-tta` beside the original images.

## Development

The planned architecture divides responsibilities among **Character** (the
reusable definition), **Composition** (the choices for an image), **Generation**
(prompt building and image processing), and **Assets** (the resulting images and
variants). See the [responsibility map](ROADMAP.md#planned-responsibilities).

| Path | Purpose |
| --- | --- |
| [src/CatgirlStudio.App](src/CatgirlStudio.App) | WPF workspace, local state, image library, and API client |
| [src/CatgirlStudio.Core](src/CatgirlStudio.Core) | Catalog, prompt and outfit engines, and image operations |
| [data](data) | Desktop catalogs for prompt options, poses, and outfits |
| [tools/CatalogCheck](tools/CatalogCheck) | Catalog validation and prompt inspection |
| [web](web) | Legacy browser prototype with its own frozen catalog |

```powershell
dotnet build CatgirlStudio.slnx -c Release
dotnet run --project tools/CatalogCheck
```

For a desktop smoke test, publish the app and run the following with disposable
folders for settings and images. The test writes its findings to the specified
report and creates screenshots beside it.

```powershell
$smoke = Join-Path ([System.IO.Path]::GetTempPath()) ("CatgirlStudio-" + [guid]::NewGuid())
New-Item -ItemType Directory -Path $smoke | Out-Null
Start-Process -FilePath .\publish\CatgirlStudio.exe -ArgumentList @(
    '--fake', '--data', ('"{0}"' -f (Join-Path $smoke 'state')),
    '--out', ('"{0}"' -f (Join-Path $smoke 'images')),
    '--selftest', ('"{0}"' -f (Join-Path $smoke 'report.txt'))
) -Wait
Get-Content (Join-Path $smoke 'report.txt')
```

| Option | Purpose |
| --- | --- |
| `--fake` | Use simulated images without sending requests or incurring charges. |
| `--data DIR` | Use a different directory for settings and favorites. |
| `--out DIR` | Use a different directory for images and their metadata. |
| `--accent "#RRGGBB"` | Preview another interface accent color. |
| `--screenshot FILE.png` | Capture the app window and exit. |
| `--fake --selftest FILE` | Exercise the main desktop workflow and write a report. |

## Releases

GitHub Actions builds the Windows app and checks the catalogs for pushes to
`main` and pull requests. A successful run provides the two smaller Windows
x64 packages. Push a version tag such as `v0.1.0-preview.3` to also build the
complete package and publish all three with their checksums as a GitHub
Release. Tags with a suffix create prereleases.

The bundled Neko app icon comes from the project's shared vD-Resources asset
collection.
