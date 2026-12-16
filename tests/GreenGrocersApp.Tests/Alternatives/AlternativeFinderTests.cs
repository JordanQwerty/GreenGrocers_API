using GreenGrocersApp.Alternatives;
using Xunit;

namespace GreenGrocersApp.Tests.Alternatives;

public class AlternativeFinderTests
{
    private const int Fruit = 1;
    private const int Veg = 2;
    private const int Drinks = 3;

    private static int _nextId = 1000;

    private static ProductInfo Product(
        string name,
        decimal price,
        int categoryId = Fruit,
        bool isAvailable = true,
        int? id = null) =>
        new(id ?? Interlocked.Increment(ref _nextId), name, categoryId, price, isAvailable);

    private static List<string> Names(IEnumerable<ProductInfo> products) =>
        products.Select(p => p.Name).ToList();

    // ---------- Basic behaviour ----------

    [Fact]
    public void Find_EmptyCatalogue_ReturnsEmptyList()
    {
        var target = Product("Gala Apples", 2.00m);

        var result = AlternativeFinder.Find(target, Array.Empty<ProductInfo>());

        Assert.NotNull(result);
        Assert.Empty(result);
    }

    [Fact]
    public void Find_ExcludesTargetItself()
    {
        var target = Product("Gala Apples", 2.00m, id: 1);
        var catalogue = new[] { target, Product("Pink Lady Apples", 2.00m) };

        var result = AlternativeFinder.Find(target, catalogue);

        Assert.DoesNotContain(result, p => p.Id == target.Id);
        Assert.Equal(new[] { "Pink Lady Apples" }, Names(result));
    }

    [Fact]
    public void Find_ExcludesProductWithSameIdEvenIfDifferentInstance()
    {
        var target = Product("Gala Apples", 2.00m, id: 1);
        var sameIdCopy = Product("Gala Apples (copy)", 2.00m, id: 1);

        var result = AlternativeFinder.Find(target, new[] { sameIdCopy });

        Assert.Empty(result);
    }

    [Fact]
    public void Find_ExcludesUnavailableProducts()
    {
        var target = Product("Gala Apples", 2.00m);
        var catalogue = new[]
        {
            Product("Pink Lady Apples", 2.00m, isAvailable: false),
            Product("Braeburn Apples", 2.00m)
        };

        var result = AlternativeFinder.Find(target, catalogue);

        Assert.Equal(new[] { "Braeburn Apples" }, Names(result));
    }

    // ---------- Price filtering ----------

    [Theory]
    [InlineData(3.00)] // exactly +50% -> kept (filter is "gap > 0.5")
    [InlineData(1.00)] // exactly -50% -> kept
    [InlineData(2.00)] // same price
    [InlineData(2.99)]
    [InlineData(1.01)]
    public void Find_KeepsCandidatesWithinFiftyPercentOfTargetPrice(double candidatePrice)
    {
        var target = Product("Gala Apples", 2.00m);
        var candidate = Product("Pink Lady Apples", (decimal)candidatePrice);

        var result = AlternativeFinder.Find(target, new[] { candidate });

        Assert.Single(result);
    }

    [Theory]
    [InlineData(3.01)]
    [InlineData(0.99)]
    [InlineData(10.00)]
    [InlineData(0.00)]
    public void Find_ExcludesCandidatesMoreThanFiftyPercentAwayFromTargetPrice(double candidatePrice)
    {
        var target = Product("Gala Apples", 2.00m);
        var candidate = Product("Pink Lady Apples", (decimal)candidatePrice);

        var result = AlternativeFinder.Find(target, new[] { candidate });

        Assert.Empty(result);
    }

    [Fact]
    public void Find_PriceGapIsRelativeToTargetPrice_NotCandidatePrice()
    {
        // Target 2.00, candidate 3.00: gap = 1.00 / 2.00 = 0.5 -> kept.
        // Reversed (target 3.00, candidate 2.00): gap = 1.00 / 3.00 = 0.33 -> also kept.
        // Target 1.00, candidate 2.00: gap = 1.00 / 1.00 = 1.0 -> excluded,
        // even though 1.00 is within 50% of 2.00 from the candidate's side.
        var cheapTarget = Product("Gala Apples", 1.00m);
        var dearCandidate = Product("Pink Lady Apples", 2.00m);

        Assert.Empty(AlternativeFinder.Find(cheapTarget, new[] { dearCandidate }));

        var dearTarget = Product("Gala Apples", 2.00m);
        var cheapCandidate = Product("Pink Lady Apples", 1.00m);

        Assert.Single(AlternativeFinder.Find(dearTarget, new[] { cheapCandidate }));
    }

    [Fact]
    public void Find_ZeroPricedTarget_KeepsOnlyZeroPricedCandidates()
    {
        var target = Product("Free Sample Apple", 0m);
        var catalogue = new[]
        {
            Product("Free Sample Pear", 0m),
            Product("Pink Lady Apples", 0.01m)
        };

        var result = AlternativeFinder.Find(target, catalogue);

        Assert.Equal(new[] { "Free Sample Pear" }, Names(result));
    }

    // ---------- Scoring ----------

    [Fact]
    public void Find_SameCategoryOutranksCloserPrice()
    {
        // Same category, gap 0.5 -> score 2 + 0 = 2
        // Other category, gap 0   -> score 0 + 1 = 1
        var target = Product("Carrots", 2.00m, Veg);
        var catalogue = new[]
        {
            Product("Leeks", 2.00m, Drinks),
            Product("Parsnips", 3.00m, Veg)
        };

        var result = AlternativeFinder.Find(target, catalogue);

        Assert.Equal(new[] { "Parsnips", "Leeks" }, Names(result));
    }

    [Fact]
    public void Find_MoreSharedNameWordsRankHigher()
    {
        var target = Product("Organic Gala Apples", 2.00m);
        var catalogue = new[]
        {
            Product("Bananas", 2.00m),                  // 0 shared words
            Product("Pink Lady Apples", 2.00m),         // 1 shared word
            Product("Organic Braeburn Apples", 2.00m)   // 2 shared words
        };

        var result = AlternativeFinder.Find(target, catalogue);

        Assert.Equal(
            new[] { "Organic Braeburn Apples", "Pink Lady Apples", "Bananas" },
            Names(result));
    }

    [Fact]
    public void Find_CloserPriceRanksHigherWhenOtherwiseEqual()
    {
        var target = Product("Gala Apples", 2.00m);
        var catalogue = new[]
        {
            Product("Pink Lady Apples", 2.80m),
            Product("Braeburn Apples", 2.10m),
            Product("Jazz Apples", 1.50m)
        };

        var result = AlternativeFinder.Find(target, catalogue);

        Assert.Equal(
            new[] { "Braeburn Apples", "Jazz Apples", "Pink Lady Apples" },
            Names(result));
    }

    [Fact]
    public void Find_WordMatchingIsCaseInsensitive()
    {
        var target = Product("GALA APPLES", 2.00m);
        var catalogue = new[]
        {
            Product("pink lady apples", 2.00m, Drinks), // shares "apples" -> 1 + 1 = 2
            Product("Bananas", 2.00m, Drinks)           // no shared words -> 1
        };

        var result = AlternativeFinder.Find(target, catalogue);

        Assert.Equal("pink lady apples", result[0].Name);
    }

    [Fact]
    public void Find_SplitsNamesOnPunctuationSeparators()
    {
        var target = Product("Apples (Gala)", 2.00m);
        var catalogue = new[]
        {
            Product("Bananas", 2.00m, Drinks),            // score 1
            Product("Gala-Pink/Lady,Mix", 2.00m, Drinks)  // "gala" shared -> score 2
        };

        var result = AlternativeFinder.Find(target, catalogue);

        Assert.Equal("Gala-Pink/Lady,Mix", result[0].Name);
    }

    [Fact]
    public void Find_IgnoresStopWordsAndShortWords()
    {
        // Only words the two names share are stop words ("pack", "bag", "with", "the")
        // or short words ("of", "a"), so neither candidate gets a word bonus and
        // the tie is broken alphabetically.
        var target = Product("Pack of the Kiwis with a Bag", 2.00m);
        var catalogue = new[]
        {
            Product("Zesty Pack of the Bag with a Lime", 2.00m),
            Product("Mangoes", 2.00m)
        };

        var result = AlternativeFinder.Find(target, catalogue);

        Assert.Equal(new[] { "Mangoes", "Zesty Pack of the Bag with a Lime" }, Names(result));
    }

    [Fact]
    public void Find_RepeatedWordInCandidateNameCountsOnlyOnce()
    {
        // Different category, same price, so each scores (shared words) + 1.
        // If "apple" were counted three times, "Apple Apple Apple" would score 4 and win.
        // Counted once it scores 2, losing to "Crumble Apple" (2 shared words -> 3).
        var target = Product("Apple Crumble", 2.00m, Drinks);
        var catalogue = new[]
        {
            Product("Apple Apple Apple", 2.00m, Fruit),
            Product("Crumble Apple", 2.00m, Fruit)
        };

        var result = AlternativeFinder.Find(target, catalogue);

        Assert.Equal(new[] { "Crumble Apple", "Apple Apple Apple" }, Names(result));
    }

    [Fact]
    public void Find_DoesNotMatchPartialWords()
    {
        // "apple" and "apples" are different words to the matcher.
        var target = Product("Apples", 2.00m, Drinks);
        var catalogue = new[]
        {
            Product("Zapple Apple", 2.00m, Fruit), // no exact match -> score 1
            Product("Bananas", 2.00m, Fruit)       // score 1
        };

        var result = AlternativeFinder.Find(target, catalogue);

        // Equal scores and gaps -> alphabetical.
        Assert.Equal(new[] { "Bananas", "Zapple Apple" }, Names(result));
    }

    // ---------- Tie-breaking ----------

    [Fact]
    public void Find_EqualScores_SmallerPriceGapWinsBeforeName()
    {
        // "Apple Juice": shares "juice", gap 0.5 -> 1 + 0 = 1
        // "Zesty Lemonade": no shared words, gap 0 -> 0 + 1 = 1
        // Same score, so the smaller gap wins even though "Apple" sorts first.
        var target = Product("Orange Juice", 2.00m, Drinks);
        var catalogue = new[]
        {
            Product("Apple Juice", 3.00m, Fruit),
            Product("Zesty Lemonade", 2.00m, Fruit)
        };

        var result = AlternativeFinder.Find(target, catalogue);

        Assert.Equal(new[] { "Zesty Lemonade", "Apple Juice" }, Names(result));
    }

    [Fact]
    public void Find_EqualScoreAndGap_OrdersByName()
    {
        var target = Product("Carrots", 1.00m, Veg);
        var catalogue = new[]
        {
            Product("Zucchini", 1.00m, Veg),
            Product("Beetroot", 1.00m, Veg),
            Product("Leeks", 1.00m, Veg)
        };

        var result = AlternativeFinder.Find(target, catalogue);

        Assert.Equal(new[] { "Beetroot", "Leeks", "Zucchini" }, Names(result));
    }

    // ---------- Result size ----------

    [Fact]
    public void Find_ReturnsAtMostThreeByDefault()
    {
        var target = Product("Carrots", 1.00m, Veg);
        var catalogue = new[]
        {
            Product("Beetroot", 1.00m, Veg),
            Product("Leeks", 1.00m, Veg),
            Product("Parsnips", 1.00m, Veg),
            Product("Turnips", 1.00m, Veg),
            Product("Zucchini", 1.00m, Veg)
        };

        var result = AlternativeFinder.Find(target, catalogue);

        Assert.Equal(new[] { "Beetroot", "Leeks", "Parsnips" }, Names(result));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(4, 4)]
    [InlineData(10, 5)] // capped by the number of eligible candidates
    public void Find_RespectsMaxParameter(int max, int expectedCount)
    {
        var target = Product("Carrots", 1.00m, Veg);
        var catalogue = new[]
        {
            Product("Beetroot", 1.00m, Veg),
            Product("Leeks", 1.00m, Veg),
            Product("Parsnips", 1.00m, Veg),
            Product("Turnips", 1.00m, Veg),
            Product("Zucchini", 1.00m, Veg)
        };

        var result = AlternativeFinder.Find(target, catalogue, max);

        Assert.Equal(expectedCount, result.Count);
    }

    [Fact]
    public void Find_ReturnsTopRankedWhenTruncating()
    {
        var target = Product("Organic Gala Apples", 2.00m);
        var catalogue = new[]
        {
            Product("Bananas", 2.00m),
            Product("Pears", 2.00m),
            Product("Organic Braeburn Apples", 2.00m),
            Product("Kiwis", 2.00m)
        };

        var result = AlternativeFinder.Find(target, catalogue, max: 1);

        Assert.Equal(new[] { "Organic Braeburn Apples" }, Names(result));
    }

    // ---------- Combined scenario ----------

    [Fact]
    public void Find_RealisticCatalogue_ReturnsExpectedAlternatives()
    {
        var target = Product("Gala Apples 6 Pack", 2.50m, Fruit, id: 1);
        var catalogue = new[]
        {
            target,
            Product("Pink Lady Apples 4 Pack", 2.75m, Fruit),   // cat + "apples" + close
            Product("Braeburn Apples", 2.50m, Fruit),           // cat + "apples" + exact
            Product("Gala Apples Loose", 2.40m, Fruit, isAvailable: false), // unavailable
            Product("Granny Smith Apples", 5.00m, Fruit),       // too expensive
            Product("Conference Pears", 2.50m, Fruit),          // cat + exact, no words
            Product("Apple Juice", 2.50m, Drinks)               // "apple" != "apples"
        };

        var result = AlternativeFinder.Find(target, catalogue);

        Assert.Equal(
            new[] { "Braeburn Apples", "Pink Lady Apples 4 Pack", "Conference Pears" },
            Names(result));
    }
}