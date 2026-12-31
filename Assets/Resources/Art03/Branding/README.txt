PROJECT GENESIS 0.3.0 — Brand Identity, Sunrise Emblem & Accent Cyrillic Display Font
=====================================================================================

Origin & License
----------------
100% original procedural artwork and display typography authored specifically for
PROJECT GENESIS 0.3.0 (`feat/0.3-art-direction`). Zero third-party font files, zero
copied glyphs, zero Latin-for-Cyrillic character substitution.

Files in this Folder
--------------------
- BuildBrandingAssets.py  : Reproducible Python 3 generator (Pillow only) defining
                            every glyph with pure geometric vector primitives,
                            calligraphic stroke contrast, and wedge serifs.
- SunriseEmblem.svg       : 48x28 stepped voxel golden sunrise disc with 7 symmetric
                            stepped rays, sparkle accents, and dual horizon lines.
- GlyphTable.txt          : Runtime-loaded 4x-supersampled 16-level alpha glyph table
                            for 152 explicit Unicode codepoints:
                              * Cyrillic uppercase (А-Я + Ё, 33 glyphs: CYR_*)
                              * Cyrillic lowercase (а-я + ё, 33 glyphs: CYR_*)
                              * Latin uppercase & lowercase (A-Z, a-z, 52 glyphs: LAT_*)
                              * Tabular digits (0-9, 10 glyphs, fixed advance 16px)
                              * Punctuation & symbols (space, «»—–•.,:;/!?()+-−×#'"%№)
- Kerning.txt             : 74 optical pair-kerning rules for Latin and Cyrillic pairs.
- AccentFontSpec.json     : Machine-readable font metrics, sunrise grid, glyph table
                            metadata, and kerning table for automated verification.

Typography Metrics
------------------
- Cell height : 40 px (supersampled 4x4 before quantizing to 4-bit alpha)
- Cap top     : 7 px   (cap height = 24 px)
- X-height    : 17 px  (x top = 14 px)
- Baseline    : 31 px
- Descender   : 37 px  (for Д, Ц, Щ, д, ц, щ, р, у, ф, g, j, p, q, y)
- Diacritics  : 1..6 px above cap top (unmistakable Ё dieresis & Й cradle breve)
- Digits      : Tabular advance width = 16 px (zero jitter in clocks & counters)

How to Rebuild from Source
--------------------------
From the repository root:

  python Assets/Resources/Art03/Branding/BuildBrandingAssets.py

To also regenerate high-resolution PNG inspection sheets outside Assets/:

  python Assets/Resources/Art03/Branding/BuildBrandingAssets.py --export-refs <output_dir>

Runtime Integration
-------------------
Loaded once at runtime by `Assets/View/Art03/Art03Branding.cs` via `Resources.Load<TextAsset>`
(`Art03/Branding/GlyphTable`, `Art03/Branding/Kerning`) with cached `Texture2D` rendering
and clean disposal on `GenesisGame.OnDestroy()`.
