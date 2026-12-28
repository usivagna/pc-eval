using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PCEval.Models;
using PCEval.Services;

namespace PCEval.ViewModels;

/// <summary>One laptop in the list people choose from.</summary>
public record LaptopChoice(OemSystem Laptop)
{
    public string Name => Laptop.DisplayName;
    public string Summary { get; } = OemCatalogLogic.Summarize(Laptop);
    public string Price => $"${Laptop.PriceUsd:N0}";
    public int? Score { get; } = OemCatalogLogic.Score(Laptop).Score;
    public string ReadAloud => $"{Name}. {Price}. Score {Score} out of 10. {Summary}";
}

/// <summary>One answer in a filter, e.g. "Under $500".</summary>
public record FilterChoice(string Label, Func<LaptopSearch, LaptopSearch> Apply);

/// <summary>ViewModel for the "Choose a laptop" list.</summary>
public partial class LaptopPickerViewModel : ObservableObject
{
    private static readonly Dictionary<string, string> KindLabels = new()
    {
        ["Laptop"] = "Everyday laptops", ["2-in-1"] = "2-in-1s (laptop and tablet)", ["Gaming laptop"] = "Gaming laptops",
        ["Laptop for creators"] = "For creators", ["Business laptop"] = "Business laptops", ["Desktop"] = "Desktops (Mac only)",
    };

    private readonly IReadOnlyList<OemSystem> _laptops;
    private readonly Dictionary<OemSystem, LaptopChoice> _choices = [];

    [ObservableProperty] private string _words = "";
    [ObservableProperty] private FilterChoice _brand;
    [ObservableProperty] private FilterChoice _price;
    [ObservableProperty] private FilterChoice _kind;
    [ObservableProperty] private FilterChoice _order;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CountText), nameof(HasNoResults))]
    private IReadOnlyList<LaptopChoice> _results = [];

    public string Subtitle { get; }
    public IReadOnlyList<FilterChoice> Brands { get; }
    public IReadOnlyList<FilterChoice> Kinds { get; }

    public IReadOnlyList<FilterChoice> Prices { get; } =
    [
        new("Any price", s => s),
        new("Under $500",       s => s with { MaxPrice = 500 }),
        new("$500 to $800",     s => s with { MinPrice = 500, MaxPrice = 800 }),
        new("$800 to $1,200",   s => s with { MinPrice = 800, MaxPrice = 1200 }),
        new("$1,200 to $2,000", s => s with { MinPrice = 1200, MaxPrice = 2000 }),
        new("Over $2,000",      s => s with { MinPrice = 2000 }),
    ];

    public IReadOnlyList<FilterChoice> Orders { get; } =
    [
        new("Best score first",   s => s with { Order = LaptopOrder.BestScore }),
        new("Lowest price first", s => s with { Order = LaptopOrder.LowestPrice }),
        new("A to Z",             s => s with { Order = LaptopOrder.Name }),
    ];

    public string CountText => Results.Count switch
    {
        0 => "No matches",
        1 => "1 match",
        int n when n == _laptops.Count => $"{n} to choose from",
        int n => $"{n} matches",
    };
    public bool HasNoResults => Results.Count == 0;

    public LaptopPickerViewModel(IReadOnlyList<OemSystem> laptops, OemSystem? current)
    {
        _laptops = laptops;
        Subtitle = current is null ? "Pick one to compare with your PC." : $"It takes the place of the {current.DisplayName}.";
        Brands =
        [
            new("All brands", s => s),
            .. laptops.Select(l => l.Brand).Distinct().Order(StringComparer.OrdinalIgnoreCase)
                .Select(b => new FilterChoice(b == "Apple" ? "Apple (Macs)" : b, s => s with { Brand = b })),
        ];
        Kinds = [new("All kinds", s => s), .. OemCatalogLogic.Kinds.Select(k => new FilterChoice(KindLabels[k], s => s with { Kind = k }))];
        (_brand, _price, _kind, _order) = (Brands[0], Prices[0], Kinds[0], Orders[0]);
        Search();
    }

    partial void OnWordsChanged(string value) => Search();
    partial void OnBrandChanged(FilterChoice value) => Search();
    partial void OnPriceChanged(FilterChoice value) => Search();
    partial void OnKindChanged(FilterChoice value) => Search();
    partial void OnOrderChanged(FilterChoice value) => Search();

    [RelayCommand]
    private void Clear()
    {
        Words = "";
        (Brand, Price, Kind) = (Brands[0], Prices[0], Kinds[0]);
    }

    private void Search()
    {
        var search = new[] { Brand, Price, Kind, Order }.Aggregate(new LaptopSearch(Words ?? ""), (s, filter) => filter?.Apply(s) ?? s);
        Results = OemCatalogLogic.Find(_laptops, search).Select(ChoiceFor).ToList();
    }

    private LaptopChoice ChoiceFor(OemSystem laptop) =>
        _choices.TryGetValue(laptop, out var choice) ? choice : _choices[laptop] = new LaptopChoice(laptop);
}
