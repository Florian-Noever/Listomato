# Snowball stemmers

The stemmers that reduce words to their stem, such as "Tomaten" and "Tomate" to "tomat". They come from [Snowball](https://github.com/snowballstem/snowball) 3.2.1 and are under its BSD licence, see [LICENSE.txt](LICENSE.txt).

- `Among.cs` and `Stemmer.cs` are the C# runtime, copied from `csharp/Snowball`.
- `*Stemmer.generated.cs` are generated. To add a language, build the compiler in a clone of Snowball with `make snowball` and run it for the algorithm of that language:

```bash
./snowball algorithms/french.sbl -csharp -o FrenchStemmer.generated -P Snowball -n FrenchStemmer
```
