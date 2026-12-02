# Catalog guide

The desktop app embeds three files at publish time. Run the catalog checker
and republish after editing them. The copies in `web/data` belong to the legacy
browser prototype.

| File | Contents |
| --- | --- |
| [data/catalog.json](../data/catalog.json) | Prompt blocks, character and scene variables, shared colors, and patterns |
| [data/prefabs.json](../data/prefabs.json) | Pose cards, pose text, and optional presets |
| [data/outfits.json](../data/outfits.json) | Outfit modes, garment slots, piece properties, and outfit phrasing |

## Prompt templates

The [prompt engine](../src/CatgirlStudio.Core/PromptEngine.cs) starts at
`blocks.prompt` and expands the pose, blocks, outfit provider, and selected
options. Variables reached during expansion determine which fields appear in
the editor.

- `{{name}}` expands a block, provider value, or selected option.
- `{{var.field}}` reads an auxiliary field from the selected option. Each
  option of that variable needs the field.
- `{{list:a,b,c}}` drops empty entries and joins the rest. Keep each list item
  free of commas so the join stays readable.
- Multi-select options with the same `slot` replace one another. A theme can
  introduce a detail field and make matching outfit pieces available.
- Empty option text removes adjacent joiners where applicable, such as
  `with {neckwear}` when no neckwear is selected.

Keep option IDs stable because favorites and image metadata store them.
Use `pt` for interface labels and `en` for prompt phrases.

An optional `group` field on an option, such as `"group": "Natureza"`, puts it
under that heading in the drop-down. The batch window uses the same groups.
Groups appear in the order of their first option, and options without a group
come first without a heading. Lists of twelve or more options also get a search
box.

The **Corpo** fields (`height`, `build`, `proportions`) default to `notset` and
add nothing to the prompt until a value is chosen. Each value is a complete,
neutral sentence about stature or drawing proportions. Keep new values in the
same tone. The face fields `eyeShape` and `faceMark` work the same way.

### Species and cat-only text

The `species` variable chooses a cat-girl or a human woman. Its `traits` field
lists what the species has; the cat-girl has `cat`. Wrap text that only fits a
cat-girl in `[cat: …]`, and give an alternative after `|` when the sentence
needs one:

```text
both hands loosely clasped behind her back[cat:, tail curling to the side]
tucking a strand of hair behind [cat:one of her cat ears|her ear] with one hand
```

The `[cat: …]` part is kept for a cat-girl and replaced by the alternative, or
removed, for a human woman. A species typed by hand has no traits, so its text
can describe its own ears or tail. Use the markup for her ears, her tail, and
cat-like body parts such as paw-like hands. Clothing with cat motifs, such as
a cat-ear hood or a paw print, suits both species and needs no markup. The
checker builds every pose, option, and outfit piece as a human woman and
reports any tail or cat ears left in the prompt. Older saved selections, which
have no species, load as cat-girls.

### Identity fields

`"identity": true` marks a variable as part of who the character is: species,
face, hair, and body. An NPC keeps these fields from her saved look in every
image, and **Abrir no estúdio** locks them. Identity fields must be
single-choice. A new face or body field that should stay the same across an
NPC's images needs the flag.

The NPC window builds her reference portrait from the `idle` pose with the
`neutral` pose variation and the `neutral` expression, on a transparent
background. Keep those ids. `blocks.referenceLead` opens the request for a new
scene with the reference attached. It may use `[cat: …]` like any other text.

## Outfit pieces

The [outfit engine](../src/CatgirlStudio.Core/OutfitEngine.cs) uses a mode to
decide which slots appear. Within each slot, a garment lists its selectable
properties and uses `{property}` in its English phrase.

- A piece inherits slot properties. It can override a `default`, limit options
  with `allow`, lock a choice with `fixed`, or remove a property with `null`.
- A default such as `"@accentColor"` follows the named catalog variable.
  Supported custom colors render as an English color name and the hex value.
- `covers` suppresses other garment slots. A nightgown can cover `bottom`,
  and the previous bottom becomes visible again when the nightgown is replaced.
  `legs` controls whether legwear is offered for the active silhouette.
- `theme` limits a piece to the matching style. `relaxed` selects the relaxed
  text for `{{outfitModesty}}`.
- In Pieces mode, selecting no top uses the basic cotton bra if no bra is
  specified. An explicitly selected bra is preserved.
- `group` puts a piece under a heading in its slot list. Use `Montar por partes`
  for the composable pieces, or `Do dia a dia`, `Em casa e pijamas`,
  `Temas e ofícios`, `Escola`, or `Em casa`. Style pieces are grouped
  automatically.
- Composable pieces such as `buildblouse` or `buildskirt` combine reusable
  properties: `fit`, `fabric`, `sleeve`, `neckline`, `trim`, `skirtShape`,
  `dressShape`, `pantsCut`, `pantsLength`, and `skirtLength`. Use `allow` to
  limit a property to options that suit the piece, such as knit fabrics for a
  sweater.
- Write `a` before a property in piece text, as in `a {fit} {color} blouse`.
  The engine changes it to `an` when the substituted text starts with a vowel,
  such as "an oversized" or "an olive green". The checker reports any remaining
  `a` before a vowel in a built prompt.

To add a nightgown for **Peças → Parte de cima**, add an entry to
`slots.top.pieces` in `data/outfits.json`. The following existing entry shows the
shape. Choose a new `id` and adapt the label and wording for a new piece.

```json
{
  "id": "nightgownjersey",
  "pt": "Camisola de malha macia",
  "relaxed": true,
  "legs": true,
  "covers": ["bottom"],
  "en": "a loose {color} {pattern} jersey nightgown with short sleeves"
}
```

`id`, `pt`, and `en` are required. This example inherits `color` and `pattern`
from the top slot. To add an entire outfit that appears in **Pronta**, put the
entry in `slots.full.pieces` and use that slot's properties such as `{main}`
and `{accent}`.

After checking and republishing, launch with `--fake`, select the new item in
its mode, and check that its English wording and customizations appear in the
prompt. For a piece that uses `covers`, verify that the covered field disappears
and returns when you switch back.

## Pose presets

Add an entry to `prefabs` with a stable `id`, interface name and description,
a category from the catalog, English pose text, and any applicable defaults.
Use `"outfit": "<id>"` to select a ready outfit. Leave character defaults out
of a pose that should keep the current character intact.

## Check changes

```powershell
dotnet run --project tools/CatalogCheck
```

The checker validates references, option and property combinations, formatted
prompt output, layering, custom color support, cat-only wording for a human
woman, and the identity fields and reference lead that NPCs use. Use `-- --show` for a sample
prompt, `-- --colors` to inspect color names, or `-- --compare-web` to compare
with the frozen browser catalog.
