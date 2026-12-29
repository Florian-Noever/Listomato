"""Makes the fonts of the web version: Inter for most languages, and parts of the Noto fonts for scripts Inter does not have.

Needs fonttools. Run it after a change of the language files: python tools/fonts/subset.py
"""

import io
import json
import sys
import tempfile
import urllib.request
from pathlib import Path

from fontTools import merge, subset
from fontTools.ttLib import TTFont
from fontTools.varLib import instancer

ROOT = Path(__file__).parents[2]
LANGUAGES = ROOT / "languages"
OUTPUT = ROOT / "Listomato.Browser" / "wwwroot" / "fonts"
TEXT_OUTPUT = ROOT / "Listomato.Browser" / "Assets" / "Inter"
NAMES_OUTPUT = ROOT / "Listomato.Browser" / "Assets" / "LanguageNames" / "language-names.ttf"
NAMES_FAMILY = "Language Names"

GOOGLE_FONTS = "https://raw.githubusercontent.com/google/fonts/main/ofl/"
NOTO_CJK = "https://raw.githubusercontent.com/notofonts/noto-cjk/main/Sans/SubsetOTF/"

ASCII = {chr(code) for code in range(0x20, 0x7F)}
WIDE_SIGNS = {chr(code) for code in [*range(0x3000, 0x3040), *range(0xFF01, 0xFF5F)]}
KANA = {chr(code) for code in range(0x3041, 0x3100)}
BOPOMOFO = {chr(code) for code in range(0x3105, 0x3130)} | set("ˇˉˊˋ˙")
HANGUL = {chr(code) for code in [*range(0x3131, 0x318F), *range(0xAC00, 0xD7A4)]}


def decode_rows(encoding, first, last):
    """Lists the characters of the rows of an East Asian encoding, which has the common ones in front."""
    characters = set()
    for row in range(first, last + 1):
        for cell in range(0x40, 0xFF):
            characters.add(bytes([row, cell]).decode(encoding, errors="ignore"))
    return {character for character in characters if len(character) == 1}


TEXT_WEIGHTS = {"Regular": 400, "Medium": 500}
TEXT_FEATURES = ["ccmp", "kern", "locl", "mark", "mkmk"]
# Latin, Greek and Cyrillic letters, those of Vietnamese, punctuation, currencies, fractions, arrows and other signs
TEXT_RANGES = [(0x20, 0x52F), (0x1E00, 0x1EFF), (0x2000, 0x206F), (0x20A0, 0x20C0), (0x2100, 0x22FF), (0x25A0, 0x25FF)]


def google(folder, name):
    return f"{GOOGLE_FONTS}{folder}/{name}%5Bwdth,wght%5D.ttf"


ALPHABETS = {
    "arabic": google("notosansarabic", "NotoSansArabic"),
    "bengali": google("notosansbengali", "NotoSansBengali"),
    "devanagari": google("notosansdevanagari", "NotoSansDevanagari"),
    "hebrew": google("notosanshebrew", "NotoSansHebrew"),
    "thai": google("notosansthai", "NotoSansThai"),
}
EAST_ASIAN = {
    "japanese": (f"{NOTO_CJK}JP/NotoSansJP-Regular.otf", "ja", KANA | decode_rows("euc_jp", 0xB0, 0xF4)),
    "korean": (f"{NOTO_CJK}KR/NotoSansKR-Regular.otf", "ko", HANGUL),
    "simplified-chinese": (f"{NOTO_CJK}SC/NotoSansSC-Regular.otf", "zh-Hans", decode_rows("gb2312", 0xB0, 0xF7)),
    "traditional-chinese": (f"{NOTO_CJK}TC/NotoSansTC-Regular.otf", "zh-Hant", BOPOMOFO | decode_rows("big5", 0xA4, 0xC6)),
}
EAST_ASIAN_NAMES = {
    "ja": f"{GOOGLE_FONTS}notosansjp/NotoSansJP%5Bwght%5D.ttf",
    "ko": f"{GOOGLE_FONTS}notosanskr/NotoSansKR%5Bwght%5D.ttf",
    "zh-Hans": f"{GOOGLE_FONTS}notosanssc/NotoSansSC%5Bwght%5D.ttf",
    "zh-Hant": f"{GOOGLE_FONTS}notosanstc/NotoSansTC%5Bwght%5D.ttf",
}
ALPHABET_NAMES = {"ar": "arabic", "bn": "bengali", "he": "hebrew", "hi": "devanagari", "th": "thai"}


def download(url, weight=400):
    with urllib.request.urlopen(url) as response:
        font = TTFont(io.BytesIO(response.read()))
    if "fvar" not in font:
        return font

    axes = {axis.axisTag for axis in font["fvar"].axes}
    values = {"wght": weight, "wdth": 100, "opsz": 14}
    return instancer.instantiateVariableFont(font, {axis: value for axis, value in values.items() if axis in axes}, updateFontNames=True)


def cut(font, characters, features):
    options = subset.Options(layout_features=features, hinting=False, notdef_outline=True, name_IDs=[0, 1, 2, 3, 4, 5, 6, 13, 14, 16, 17])
    options.drop_tables += ["vhea", "vmtx", "VORG", "BASE"]
    subsetter = subset.Subsetter(options)
    subsetter.populate(text="".join(characters))
    subsetter.subset(font)
    return font


def read_characters(language):
    return {character for file in (LANGUAGES / language).glob("*.json") for character in file.read_text(encoding="utf-8")}


def save(font, path):
    path.parent.mkdir(parents=True, exist_ok=True)
    font.save(path)
    print(f"{path.relative_to(ROOT)}: {path.stat().st_size // 1024} KB")


def make_text_fonts():
    for name, weight in TEXT_WEIGHTS.items():
        font = download(f"{GOOGLE_FONTS}inter/Inter%5Bopsz,wght%5D.ttf", weight)
        characters = {chr(code) for code in font.getBestCmap() if any(first <= code <= last for first, last in TEXT_RANGES)}
        save(cut(font, characters, TEXT_FEATURES), TEXT_OUTPUT / f"inter-{name.lower()}.ttf")


def make_language_names():
    """Puts the names the settings list for all languages into one small font, as they would need every other font otherwise."""
    names = {language["code"]: language["name"] for language in json.loads((LANGUAGES / "languages.json").read_text(encoding="utf-8"))}
    with tempfile.TemporaryDirectory() as folder:
        parts = []
        for code, name in names.items():
            url = ALPHABETS.get(ALPHABET_NAMES.get(code)) or EAST_ASIAN_NAMES.get(code)
            if url is None:
                continue
            part = Path(folder) / f"{code}.ttf"
            cut(download(url), set(name) - ASCII, ["*"]).save(part)
            parts.append(str(part))
        font = merge.Merger(merge.Options(drop_tables=["vhea", "vmtx", "STAT", "DSIG", "meta"])).merge(parts)
    for record in font["name"].names:
        if record.nameID in (1, 4, 16):
            record.string = NAMES_FAMILY
        elif record.nameID == 6:
            record.string = NAMES_FAMILY.replace(" ", "")
    save(font, NAMES_OUTPUT)


def main():
    wanted = sys.argv[1:]
    if not wanted or "text" in wanted:
        make_text_fonts()
    for name, url in ALPHABETS.items():
        if not wanted or name in wanted:
            font = download(url)
            save(cut(font, {chr(code) for code in font.getBestCmap()} - ASCII, ["*"]), OUTPUT / f"{name}.ttf")
    for name, (url, language, characters) in EAST_ASIAN.items():
        if not wanted or name in wanted:
            save(cut(download(url), (characters | WIDE_SIGNS | read_characters(language)) - ASCII, []), OUTPUT / f"{name}.otf")
    if not wanted or "names" in wanted:
        make_language_names()


main()
