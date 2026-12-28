# Code and resource notices

The HUNGER Buddy Community License 1.0 grant covers Wigbolt's original program code and build scripts. The following resources are tracked separately for provenance. Inclusion in this repository does not establish a right to redistribute third-party content.

| Input | Origin and use |
| --- | --- |
| `work/Source/crafting.json` | Local recipe, profession and ingredient lookup derived from the English [HUNGER Companion](https://hunger-companion.com/) items and recipes exports. |
| `docs/crafting.gif`, `docs/quick-setup.gif`, `work/Source/guide.dat` | Gameplay recorded or supplied by the author, with tracker overlays, recipe illustrations and setup screens. The setup preview uses sample values. |
| `work/Source/skins.json` | Optional local catalog of cosmetic schema names and sell values from the English [HUNGER Companion](https://hunger-companion.com/items/ascensio-longsword) export dated 17 December 2026, with four shared T_UI_Rec_Cos icons from the same site. |
| `work/Source/catalog.dat` | Item names, prices, stack limits and low-resolution matching descriptors derived from the [MetaForge HUNGER database](https://metaforge.app/hunger/database/all), snapshot dated 14 December 2026. |
| `work/Source/finds.dat` | Item thumbnails packed for report previews from the local game icon collection. The archive maps names to PNG data. |
| `work/Source/currency.dat` | Display icons adapted from a user-supplied screenshot of World of Warcraft currency. World of Warcraft is a trademark of Blizzard Entertainment. |
| `work/Source/coins.png`, `digits.dat`, `eyes.dat` | Coin sprites and recognition samples derived from game screenshots. |
| `work/Source/CharacterPortraits/*.jpg` | Eva, Gabriel, Hugo, Marie, Otto and Serine default portraits from the [HUNGER Companion character roster](https://hunger-companion.com/characters), cropped and reduced to 216 × 288 pixels for the character picker. Otto is listed as Abel in the source filename. The character artwork belongs to the HUNGER rights holders. |
| `work/Source/chateau.png`, `chateau.jpg` | Generated château illustration and its compact JPEG for the launcher and reports. |
| `work/Source/Tracker.ico` | Skull emblem adapted from a supplied image for the Windows icon. |
| `work/Source/wordmark.dat` | HUNGER Buddy lettering rendered in [Manrope](https://fonts.google.com/specimen/Manrope) by Mikhail Sharanda. Only the rendered artwork is embedded. |
| `work/Source/maps.dat` | Sarlat Farm, Jacques Bridge and Sombre Forest artwork from the supplied HUNGER map overview, packed for dashboard cards and raid thumbnails. |
| `docs/trading-post-ceramic.png` | RC139 Trading Post rendered locally with sample orders for the Ceramic Armour Plate recipe. |
| `docs/trading-post-hover.png` | RC139 shortcut and bid overlays rendered over a maintainer-supplied HUNGER stash capture with the same sample bid. |
| `docs/overview-139.png`, `docs/recipe-139.png`, `docs/setup-139.png`, `docs/match-139.png`, `docs/match-found.png`, `docs/session.png`, `docs/launcher.png`, `docs/report.png`, `docs/customize.png` | Demonstration renders of the tracker. They include embedded artwork. |
| `docs/container.png`, `docs/hover.png`, `docs/player-loot.png`, `docs/gains.gif` | Tracker overlays rendered over supplied HUNGER gameplay screenshots. The animation uses sample gains. |
| `work/Source/notification.wav` | [UI Sound 24 by juniorsoundays](https://pixabay.com/sound-effects/ui-sound-24-527861/) from Pixabay, converted to PCM for in-app alerts. The [Pixabay Content License](https://pixabay.com/service/license-summary/) applies separately. Do not redistribute the sound on a standalone basis. |
| `work/Source/BuddySans.dat` | Buddy Sans uses static 400, 600, and 700 TrueType faces derived from [Inter 4.1](https://github.com/rsms/inter/releases/tag/v4.1). The subset keeps Latin UI text and uses tabular decimal digits. Windows supplies fallback glyphs. The font has its own SIL Open Font License below. |
| Friz Quadrata Std Medium | Optional user-provided desktop font. Neither the font nor an installer is included. System fonts use the user's Windows installation. |

[HUNGER](https://playhunger.com/) and its imagery belong to their respective rights holders. This project has no official affiliation. The maintainer has confirmed redistribution permission for the materials in RC139. Third-party resources remain subject to their own terms.

## Buddy Sans font license

`scripts/Build-UiFont.py` regenerates the resource from a local copy of `Inter-4.1.zip` with FontTools 4.61.1 and Brotli 1.2.0. The regular launcher build uses the bundled binary.

```text
Copyright (c) 2016 The Inter Project Authors (https://github.com/rsms/inter)

This Font Software is licensed under the SIL Open Font License, Version 1.1.
This license is copied below, and is also available with a FAQ at:
http://scripts.sil.org/OFL

-----------------------------------------------------------
SIL OPEN FONT LICENSE Version 1.1 - 26 February 2007
-----------------------------------------------------------

PREAMBLE
The goals of the Open Font License (OFL) are to stimulate worldwide
development of collaborative font projects, to support the font creation
efforts of academic and linguistic communities, and to provide a free and
open framework in which fonts may be shared and improved in partnership
with others.

The OFL allows the licensed fonts to be used, studied, modified and
redistributed freely as long as they are not sold by themselves. The
fonts, including any derivative works, can be bundled, embedded,
redistributed and/or sold with any software provided that any reserved
names are not used by derivative works. The fonts and derivatives,
however, cannot be released under any other type of license. The
requirement for fonts to remain under this license does not apply
to any document created using the fonts or their derivatives.

DEFINITIONS
"Font Software" refers to the set of files released by the Copyright
Holder(s) under this license and clearly marked as such. This may
include source files, build scripts and documentation.

"Reserved Font Name" refers to any names specified as such after the
copyright statement(s).

"Original Version" refers to the collection of Font Software components as
distributed by the Copyright Holder(s).

"Modified Version" refers to any derivative made by adding to, deleting,
or substituting -- in part or in whole -- any of the components of the
Original Version, by changing formats or by porting the Font Software to a
new environment.

"Author" refers to any designer, engineer, programmer, technical
writer or other person who contributed to the Font Software.

PERMISSION AND CONDITIONS
Permission is hereby granted, free of charge, to any person obtaining
a copy of the Font Software, to use, study, copy, merge, embed, modify,
redistribute, and sell modified and unmodified copies of the Font
Software, subject to the following conditions:

1) Neither the Font Software nor any of its individual components,
in Original or Modified Versions, may be sold by itself.

2) Original or Modified Versions of the Font Software may be bundled,
redistributed and/or sold with any software, provided that each copy
contains the above copyright notice and this license. These can be
included either as stand-alone text files, human-readable headers or
in the appropriate machine-readable metadata fields within text or
binary files as long as those fields can be easily viewed by the user.

3) No Modified Version of the Font Software may use the Reserved Font
Name(s) unless explicit written permission is granted by the corresponding
Copyright Holder. This restriction only applies to the primary font name as
presented to the users.

4) The name(s) of the Copyright Holder(s) or the Author(s) of the Font
Software shall not be used to promote, endorse or advertise any
Modified Version, except to acknowledge the contribution(s) of the
Copyright Holder(s) and the Author(s) or with their explicit written
permission.

5) The Font Software, modified or unmodified, in part or in whole,
must be distributed entirely under this license, and must not be
distributed under any other license. The requirement for fonts to
remain under this license does not apply to any document created
using the Font Software.

TERMINATION
This license becomes null and void if any of the above conditions are
not met.

DISCLAIMER
THE FONT SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND,
EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO ANY WARRANTIES OF
MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT
OF COPYRIGHT, PATENT, TRADEMARK, OR OTHER RIGHT. IN NO EVENT SHALL THE
COPYRIGHT HOLDER BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY,
INCLUDING ANY GENERAL, SPECIAL, INDIRECT, INCIDENTAL, OR CONSEQUENTIAL
DAMAGES, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING
FROM, OUT OF THE USE OR INABILITY TO USE THE FONT SOFTWARE OR FROM
OTHER DEALINGS IN THE FONT SOFTWARE.
```
