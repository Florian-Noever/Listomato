# Listomato

A shopping list that recognizes what you type: it completes the word, finds the matching symbol and sorts it into the right department.

> Not released yet: the first version is complete and being tried out, see [the plan](docs/plan.md).

- **Quick to fill**: "to" suggests tomatoes, toast and toilet paper, and what you buy often comes first. Typing mistakes are corrected, which you can undo.
- **Understands amounts**: "2 kg potatoes", "milk 3x" and "a can of corn" are split into the item and its amount, and "500 g flour" adds up with the kilo that is on the list already.
- **Symbols for everything**: "Kirschtomaten", "reife Tomaten" and "Tomtaen" all get the tomato, from [Noto Emoji](https://github.com/googlefonts/noto-emoji). Rarer food is recognized with the help of [Open Food Facts](https://openfoodfacts.org). You can choose another symbol, and the app remembers it.
- **Sorted like the shop**: fruit & vegetables, bakery, chilled and so on, with what is done at the end.
- **Several lists**: for the supermarket, the DIY store or the next party.
- **Shared with a link**: a link or a QR code holds everything that is still to buy, so sharing needs no account and no server. Known items show up in the language of whoever opens it. Lines of a message can be pasted or shared with the app as well.
- **Easy to change**: swipe an item to the left to delete it, with undo, and to the right to edit it. Holding or right-clicking it edits it, too.
- **German and English**, in the language of the device or the one you choose, with a light and a dark theme, compact or roomy.
- **Ready for the shop**: the screen can stay on while you walk through the aisles.
- **Android, web, Windows and Linux** from one code base.
- **No account, no server**: the list is stored on the device, and the web version works without a network once it was opened.

## Building

Requirements:

- .NET 11 SDK, with the `wasm-tools` workload for the web version and the `android` workload for the Android app.
- For the Android app, the Android SDK and NDK (r27 or later), found through `ANDROID_HOME` and `ANDROID_NDK_HOME` or in their usual places.
- Node.js, only to add symbols.

Run the tests, the desktop app or the web version:

```bash
dotnet test
```

```bash
dotnet run --project Listomato.Desktop
```

```bash
dotnet run --project Listomato.Browser
```

Run the Android app on a connected phone or a running emulator:

```bash
dotnet build Listomato.Android -t:Run
```

The desktop app is published as a native executable compiled ahead of time, with its `release` publish profile:

```bash
dotnet publish Listomato.Desktop -p:PublishProfile=release -r win-x64
```

The Android app is compiled ahead of time as well when it is published. Native AOT is still experimental on Android; `-p:PublishAot=false` goes back to the standard runtime:

```bash
dotnet publish Listomato.Android -c Release
```

[Releasing](docs/release.md) explains how a new version is published.

## Structure

| Folder | Content |
| --- | --- |
| `Listomato.Core` | Lists, storage, catalogue and word recognition, without any UI |
| `Listomato` | Views, view models and UI services shared by all platforms |
| `Listomato.Android`, `Listomato.Browser`, `Listomato.Desktop` | The platform heads |
| `catalog` | Articles with their department, symbol and popularity, and the numbers they have in share links |
| `languages` | One folder per language |
| `tools` | Converts the symbols the catalogue names and the words of Open Food Facts |
| `third-party/open-food-facts` | [Words from Open Food Facts](third-party/open-food-facts/README.md), under the Open Database License |
| `third-party/Snowball` | Word stemmers |

### Add an article

1. Add it to `catalog/articles.json`. The `icon` is a name from [Noto Emoji](https://icon-sets.iconify.design/noto/), the `popularity` a number from 1 to 9.
2. Add its words to `words.json` in every folder of `languages`, the usual word first.
3. If the icon is new, convert it:

```bash
npm --prefix tools/icons ci && npm --prefix tools/icons run build
```

### Add a language

Add a folder named after its two-letter code to `languages`:

- `words.json`: the usual words for every article, the most usual one first
- `extra-words.json`: rarer kinds, brands and regional words, which are recognized but suggested last
- `misspellings.json`: common mistakes that are more than a slip of the finger, such as "Majonäse"
- `other-words.json`: words that look like a mistyped or another form of an article but are none, such as "chair" next to "chai"
- `amounts.json`: units, numbers and other words for amounts; the ids of the units are the same in every language
- `texts.json`: the texts of the app
- `rules.json`: how the language forms words, such as its [Snowball](third-party/Snowball/README.md) stemmer and whether the first or the last word of "Chips Paprika" names the article

Then add the words of [Open Food Facts](third-party/open-food-facts/README.md#update). Tests check that no article or text is missing.

### Share links

A link holds the list behind `#list=`, which browsers do not send to the server. The usual word of an article goes in as its place in `catalog/share-numbers.json` and everything else as text, both packed into as few bits as possible. **That file and the code in `Listomato.Core/Service/ShareServ` must not change** once the first version is released, because links stay in chats for years. New articles are shared as text instead. A test guards both.

## Third-party licences

See [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
