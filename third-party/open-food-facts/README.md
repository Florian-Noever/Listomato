# Words from Open Food Facts

These files are a database derived from the category and ingredient lists ("taxonomies") of [Open Food Facts](https://openfoodfacts.org), a free and open database of food products made by everyone. They let Listomato recognize names its own word lists do not have, such as "Reblochon" and "Sanddorn".

## Licence

Contains data from Open Food Facts, available under the [Open Database License](https://opendatacommons.org/licenses/odbl/1-0/) (ODbL). Its individual contents are available under the [Database Contents License](https://opendatacommons.org/licenses/dbcl/1-0/) (DbCL).

**Everything in this folder is available under the Open Database License, too**, whatever licence the rest of the repository has. Whoever passes these files on or changes them has to keep this notice and that licence. The word lists in `languages` do not come from Open Food Facts and must stay separate, so words from there never go into them.

## Files

- `articles.json`: the categories and ingredients that are used, each with the article of Listomato it belongs to. They were chosen by hand from those that products sold in German and English speaking countries have.
- `de.json`, `en.json`: their names and synonyms in the language, by article. Names that Listomato recognizes by itself are left out, and so are those in `tools/open-food-facts/left-out.json`, such as spelling mistakes.

## Update

`tools/open-food-facts` writes the word files from the current lists of Open Food Facts. Run it after a change of `articles.json`, of `left-out.json` or of the words in `languages`. It only writes files that exist, as the names have to be checked for each language: to use them for another one, add a file for it that holds `{}` first.

```bash
curl --create-dirs --output-dir artifacts/open-food-facts --remote-name-all "https://static.openfoodfacts.org/data/taxonomies/{categories,ingredients}.full.json"
```

```bash
dotnet run tools/open-food-facts/convert.cs -- artifacts/open-food-facts
```

The lists used last are from 28 December 2026.
