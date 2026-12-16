namespace GreenGrocersApp.Alternatives;

public static class AlternativeFinder
{
    private const decimal MaxPriceDifference = 0.5m;

    private static readonly HashSet<string> StopWords = new() { "the", "and", "with", "from", "pack", "bag" };

    public static List<ProductInfo> Find(ProductInfo target, IEnumerable<ProductInfo> catalogue, int max = 3)
    {
        var targetWords = Words(target.Name);
        var scored = new List<(ProductInfo Product, double Score, decimal PriceGap)>();

        foreach (var candidate in catalogue)
        {
            if (candidate.Id == target.Id || !candidate.IsAvailable)
            {
                continue;
            }

            var gap = PriceGap(target.Price, candidate.Price);
            if (gap > MaxPriceDifference)
            {
                continue;
            }

            double score = 0;
            if (candidate.CategoryId == target.CategoryId)
            {
                score += 2;
            }

            foreach (var word in Words(candidate.Name))
            {
                if (targetWords.Contains(word))
                {
                    score += 1;
                }
            }

            score += 1 - (double)(gap / MaxPriceDifference);
            scored.Add((candidate, score, gap));
        }

        return scored
            .OrderByDescending(s => s.Score)
            .ThenBy(s => s.PriceGap)
            .ThenBy(s => s.Product.Name)
            .Take(max)
            .Select(s => s.Product)
            .ToList();
    }

    private static decimal PriceGap(decimal a, decimal b)
    {
        if (a == 0)
        {
            return b == 0 ? 0 : 1;
        }

        return Math.Abs(a - b) / a;
    }

    private static HashSet<string> Words(string name)
    {
        var words = new HashSet<string>();
        var parts = name.ToLowerInvariant().Split(new[] { ' ', ',', '-', '/', '(', ')', '.', '&' }, StringSplitOptions.RemoveEmptyEntries);
        foreach (var part in parts)
        {
            if (part.Length > 2 && !StopWords.Contains(part))
            {
                words.Add(part);
            }
        }

        return words;
    }
}
