---
name: add-language
description: Add a game language — its locale/<code>.po translation, the registration in project.godot and the entry in the settings' language list. Use when asked to add or support another language, or to translate the game into one.
---

# Add a language

Texts are English in code; every other language is a Godot translation file `locale/<code>.po`
(see "Texts and translation" in [src/Game/README.md](../../../src/Game/README.md)). English and
Russian are built in. Ask for the language if not given, then — e.g. German, `de`:

1. **Offer it** — append `new("de", "Deutsch", ",")` to `SettingsService.Languages` in
   [SettingsService.cs](../../../src/Game/Settings/Service/SettingsService.cs): the locale code (as
   Godot names locales: `de`, `pt_BR`), the name in that language, which is shown untranslated, and the
   decimal separator of its numbers ("0,5").
   English stays first — the default and the language of the code.

2. **Translate** — copy [locale/ru.po](../../../locale/ru.po) to `locale/de.po`, set its header line
   to `"Language: de\n"` (Godot takes the translation's locale from it, not from the file name), the
   first comment to `# German translation. … msgstr = German.`, and translate every `msgstr` from
   the English `msgid`. Keep every `{0}` / `{1:HH:mm:ss}`, one line per msgid / msgstr, the module
   comments; no plural forms (counts are written `Items: {0}`). Keep it about as short as the
   English — it must fit the same place. A word that changes its form by the sentence has an entry
   per form already ("North" / "to the north") — translate each in the form its English names.
   Speak to the player the way the Russian does («ты»: informal, singular) and keep it through the
   whole file. Prose (the texts of `TranslationTests.Prose()`) stays plain: only words, commas and
   periods. Use no glyph the game's font lacks.

3. **Register** it in `project.godot`:
   `locale/translations=PackedStringArray("res://locale/ru.po", "res://locale/de.po")`.

4. **Tests** — [TranslationTests](../../../tests/Game.Tests/Locale/TranslationTests.cs) take the
   languages from `SettingsService.Languages`: the file, its header and its registration, every text
   translated once, the placeholders, the data texts, the same texts as the other translations.
   `RussianSpeaksToThePlayerAsTy` and `ProseIsPlainInEnglishAndRussian` know only these two
   languages: add the new one's formal forms and letters there if they can be checked the same way.
   Update the expected codes and separators in `SettingsServiceTests.Languages_AreEnglishByDefaultAndRussian`
   (and its name); its unoffered / unknown language is `xx`, which no real one uses.

5. **Docs** — the language list in [Settings/README.md](../../../src/Game/Settings/README.md),
   [src/Game/README.md](../../../src/Game/README.md) ("Texts and translation"), the root
   [README.md](../../../README.md) and the `Texts` rule in [CLAUDE.md](../../../CLAUDE.md).

6. Run `verify`, then `qa-shots` with the new code (`QA_LANGS="de" tools/qa/shots.sh smoke`, and a
   scenario through the game's own screens) to see every screen in the new language — no English
   left, nothing cut off.

From then on every new text goes to every `locale/*.po` — the tests fail on a translation that
lacks one.
