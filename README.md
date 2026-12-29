# <img src="Listomato.Browser/wwwroot/icon.svg" alt="" height="48"/> Listomato

[![Release](https://img.shields.io/github/v/release/Florian-Noever/Listomato)](https://github.com/Florian-Noever/Listomato/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/Florian-Noever/Listomato/total)](https://github.com/Florian-Noever/Listomato/releases)
[![CI](https://github.com/Florian-Noever/Listomato/actions/workflows/ci.yml/badge.svg)](https://github.com/Florian-Noever/Listomato/actions/workflows/ci.yml)

Listomato is a shopping list that recognizes what you type. A few letters are enough to complete a word, typing mistakes are corrected, amounts are split off, and every item gets its symbol and its place in the supermarket. It speaks 32 languages, runs on Android, in the browser, on Windows and on Linux, and needs no account: your lists stay on your device, and you share them with a link that holds the whole list.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset=".github/previews/preview-dark.png">
  <img alt="Shows a shopping list in Listomato on a phone, sorted by department, with a symbol for each item" src=".github/previews/preview-light.png" width="360">
</picture>

### [Download Latest Release](https://github.com/Florian-Noever/Listomato/releases/latest)

### [Use Web Version](https://florian-noever.github.io/Listomato)

## Usage

Type what you need and press Enter, or pick a suggestion. Tap an item to check it off, swipe it to the left to delete it and to the right to edit it. Holding or right-clicking it edits it, too.

The name at the top opens your lists, and the button next to it shares the open one as a link or QR code. Paste several lines, such as a message with a shopping list, to add them all at once.

## Features

- Completes words after a few letters: "to" suggests tomatoes, toilet paper and toast, and what you buy often comes first
- Corrects typing mistakes, which you can undo
- Understands amounts: "2 kg potatoes", "milk x2", "a can of corn" and "a pound and a half of beef", and adds "500 g flour" to the kilo that is on the list already
- Shows a symbol for each item, which you can change, and sorts the list by the departments of a supermarket
- Several lists, for the supermarket, the DIY store or the next party
- Shares lists as a link or QR code without an account or a server; known items show up in the language of whoever opens it
- Keeps the screen on while you walk through the aisles, if you want
- Looks back on your shopping year, if you turn it on: numbers, favorites, 20 achievements and a picture to share
- Light and Dark Mode, roomy or compact
- Works offline, in the browser as well once it was opened

#### Packages

| Platform | File | Updates |
| -------- | ---- | ------- |
| Android 7.0 and later | `Listomato-android.apk` | Install the APK of a newer release over the old one. |
| Windows x64, installer | `Listomato-win-x64-Setup.exe` | Downloads a new version in the background and installs it when you close the app. Both can be turned off in the settings. |
| Windows x64, portable | `Listomato-win-x64-Portable.zip` | Tells you when a new version is out. |
| Linux x64 | `Listomato-linux-x64.AppImage` | Tells you when a new version is out. |
| [Web](https://florian-noever.github.io/Listomato) | Nothing to install | Always up to date. The browser can add it to the home screen as an app. |

#### Languages

Listomato uses the language of the device, or the one you choose in the settings:

Arabic, Bengali, Chinese (simplified and traditional), Czech, Danish, Dutch, English, Finnish, French, German, Greek, Hebrew, Hindi, Hungarian, Indonesian, Italian, Japanese, Korean, Malay, Norwegian, Polish, Portuguese (Brazil and Portugal), Romanian, Russian, Spanish, Swedish, Thai, Turkish, Ukrainian and Vietnamese.

German and English were tried out for longer than the others. If a word is missing or wrong in your language, please [tell me](https://github.com/Florian-Noever/Listomato/issues/new).

## Privacy Policy

Listomato does not collect or transmit any personal data.

- **Your lists:** They stay on your device, in the web version in the storage of your browser. If the backup of your phone is turned on, Android adds them to it. A shared link holds its list behind the `#`, a part that browsers do not send to the server.
- **Year in review:** The app remembers on your device what you checked off and when, so that the review does not start empty when you turn it on later. This history is never sent anywhere, and the backup of Android leaves it out. To clear it, turn on the review in the settings and open "Your shopping year". Only the picture you share leaves the device, to where you send it.
- **Update check:** The desktop apps ask the public GitHub Releases API (`https://api.github.com/repos/Florian-Noever/Listomato/releases/latest`) once at startup whether there is a newer version. The request sends only a `User-Agent` header with the name and version of the app - no personal data, telemetry, or analytics. You can turn it off in the settings. The Android app and the web version perform no update check.
- **No accounts or tracking:** The app has no user accounts, ads, or third-party analytics.

## Building

You need the .NET 11 SDK, with the `wasm-tools` workload for the web version and the `android` workload, the Android SDK and the NDK (r27 or later) for the Android app.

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

#### Structure

| Folder | Content |
| ------ | ------- |
| `Listomato.Core` | Lists, storage, catalogue and word recognition, without any UI |
| `Listomato` | Views, view models and UI services shared by all platforms |
| `Listomato.Android`, `Listomato.Browser`, `Listomato.Desktop` | The platform heads |
| `catalog` | Articles with their department, symbol and popularity, the numbers they have in share links, and the achievements |
| `languages` | One folder per language |
| `third-party/open-food-facts` | [Words from Open Food Facts](third-party/open-food-facts/README.md), under the Open Database License |
| `tools` | Scripts that convert the symbols, the fonts of the web version and the words of Open Food Facts |

#### Add an article

1. Add it to `catalog/articles.json`. The `icon` is a name from [Noto Emoji](https://icon-sets.iconify.design/noto/), the `popularity` a number from 1 to 9.
2. Add its words to `words.json` in every folder of `languages`, the usual word first.
3. If the icon is new, convert it with Node.js:

```bash
npm --prefix tools/icons ci && npm --prefix tools/icons run build
```

#### Add a language

Add it to `languages/languages.json` and create a folder with its code:

- `words.json`: the usual words for every article, the most usual one first
- `extra-words.json`: rarer kinds, brands and regional words, which are recognized but suggested last
- `popularity.json`: articles that are bought much more or less often than `catalog/articles.json` says (optional)
- `readings.json`: how words are typed or pronounced in other letters, such as "ぎゅうにゅう" for "牛乳" (optional)
- `misspellings.json`: common mistakes that are more than a slip of the finger, such as "Majonäse"
- `other-words.json`: words that look like a mistyped or another form of an article but are none, such as "chair" next to "chai"
- `amounts.json`: units, numbers and other words for amounts; the ids of the units are the same in every language, and `isForeign` keeps those nobody uses there out of the choice
- `rules.json`: how the language forms words, such as its endings and which word of "Chips Paprika" names the article
- `texts.json`: the texts of the app

Add test cases in `Listomato.Core.Tests/TestData`. Tests check that no article or text is missing.

#### Share links

The usual word of an article goes into a link as its place in `catalog/share-numbers.json` and everything else as text, both packed into as few bits as possible. **That file, `catalog/letter-codes.json` and the code in `Listomato.Core/Service/ShareServ` must never change**, because links stay in chats for years. New articles are shared as text instead. Tests guard all of them.

### If you found an error or want to submit an idea feel free to create an [Issue](https://github.com/Florian-Noever/Listomato/issues/new) or view all [Issues](https://github.com/Florian-Noever/Listomato/issues)

## 📜 License

Licensed under the [MIT License](LICENSE.txt). The words from Open Food Facts are available under the [Open Database License](https://opendatacommons.org/licenses/odbl/1-0/), and the symbols are from [Noto Emoji](https://github.com/googlefonts/noto-emoji); see the [third-party notices](THIRD-PARTY-NOTICES.md).

<br>
<br>

[!["Buy me a coffee"](https://raw.githubusercontent.com/Florian-Noever/Florian-Noever/main/_meta/BuyMeACoffee/Buttons%20%26%20Icons/orange-button-x180.png)](https://www.buymeacoffee.com/florian_noever)
