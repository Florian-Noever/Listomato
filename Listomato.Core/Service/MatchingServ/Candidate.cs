using Listomato.Core.Data.Matching;

namespace Listomato.Core.Service.MatchingServ;

/// <summary>Something that could be suggested.</summary>
/// <param name="Suggestion">What to suggest.</param>
/// <param name="Identity">What only one suggestion may stand for.</param>
/// <param name="HasMistakes">Whether it fits only if the text has typing mistakes.</param>
/// <param name="Score">How well it fits.</param>
internal readonly record struct Candidate(Suggestion Suggestion, object Identity, bool HasMistakes, double Score);
