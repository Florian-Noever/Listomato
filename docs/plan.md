# Plan

## Decisions

| Topic | Decision | Why |
| --- | --- | --- |
| Platforms | Android and web first; Windows x64 and Linux x64 for development and in releases | |
| Runtime | .NET 11, Avalonia 12.2, Material 3 through `Material3.Avalonia` | |
| Android | Native AOT, although it is still experimental there; `PublishAot=false` goes back to CoreCLR | The app is a third smaller |
| Web | Interpreted, not compiled ahead of time | Half the download: about 6 MB instead of 12 MB |
| Symbols | Noto Emoji, converted to plain drawing data | No SVG library needed, and the same look everywhere |
| Word recognition | Own code with Snowball stemmers | As accurate as SymSpell on mistyped words, and it also completes words and understands compounds |
| Word data | Own catalogue for everyday words, Open Food Facts for rarer food | The lists of Open Food Facts lack words such as "Klopapier" but know hundreds of cheeses, fruits and fish. They are under the Open Database License, so the words taken from them stay in a folder of their own |
| Installers and updates | Desktop only, with the mechanism of Cubiomes-Viewer: Velopack installs what the app has rebuilt from the portable zip of a GitHub release | Google Play and the browser update the other apps, and a release needs no files for the updates |
| Texts in links | Own code with short codes for frequent letters | About five bits per letter without a compression library, and the same on every platform |
| QR codes | `Net.Codecrete.QrCodeGenerator` | Small, MIT, no dependencies |
| Sharing | Only by link in version 1, live sync later | Works without a server |

### The share link

- The most common articles go in as numbers, everything else as compressed text next to them. A typical list of 40 items takes about 140 characters that way instead of 450.
- An article goes in as a number only when its name is exactly the one of the catalogue, so nothing the user typed is lost.
- It holds what is still open, not what is done.
- The table of numbers is frozen with the first release. New articles go in as text, so an older app can read every link.
- Known articles show up in the language of whoever opens the link.

## Stages

1. **Foundation** (done): all platforms, storage, catalogue, word recognition, symbols, list with check marks and suggestions.
2. **List** (done): delete with undo, edit, clear what is done, hint for items that are on the list already.
3. **Catalogue** (done): 750 articles with 3,400 words and 1,000 more from Open Food Facts, common misspellings such as "Majonäse", own symbol and department for an item.
4. **Input** (done): amounts such as "2 kg potatoes", automatic correction with undo, what is bought often first.
5. **Several lists and sharing** (done): lists, share link with QR code, settings, screen stays on while shopping.
6. **Release** (prepared, see [Releasing](release.md)): offline web app, installers, updates, signing.

Later: live sync, Android widget, reminders, barcodes, recipes, prices.

## To test on real devices

- Android: time to start with Native AOT and with CoreCLR, typing with the on-screen keyboard.
- Web on Android and iPhone: the text box stays above the keyboard, and suggestions show up while typing.
- Windows: how it looks and feels. CI starts it, types an item and takes a picture.
