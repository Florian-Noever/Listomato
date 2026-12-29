using Listomato.Core.Service.MatchingServ;

namespace Listomato.Core.Tests.Service.MatchingServ;

public sealed class AccentsTests
{
    [Theory]
    [InlineData("dứa", "dứa", AccentFit.Same)]
    [InlineData("dưa", "dứa", AccentFit.Open)]
    [InlineData("dua", "dứa", AccentFit.Open)]
    [InlineData("dừa", "dứa", AccentFit.Wrong)]
    [InlineData("dứ", "dưa hấu", AccentFit.Wrong)]
    [InlineData("nhỏ", "nho", AccentFit.Wrong)]
    [InlineData("톰", "토마토", AccentFit.Open)]
    [InlineData("strasse", "straße", AccentFit.Open)]
    internal void Compare_WhatWasTyped_WithAWord(string typed, string word, AccentFit expected) => Assert.Equal(expected, Accents.Compare(typed, word));
}
