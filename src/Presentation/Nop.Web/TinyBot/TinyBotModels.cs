namespace Nop.Web.TinyBot;

public record TinyBotCard(int Id, string Name, string Price, decimal? PriceJod,
    string Image, string Url, string Availability, int[] CategoryIds, string[] Aliases,
    string Description, bool CanCart, bool CanWishlist, int MinimumQuantity);

public record TinyBotCategory(int Id, string Name, string[] Aliases, int Count, string Url);

public record TinyBotTopic(string Title, string Body);

public record TinyBotCatalogSnapshot(IReadOnlyList<TinyBotCard> Products, IReadOnlyList<TinyBotCategory> Categories,
    string StoreName, IReadOnlyList<TinyBotTopic> Topics);

public record TinyBotTurn(string Role, string Text);

public record TinyBotRequest(string Message, List<TinyBotTurn> History, int[] RecentProductIds = null);

public record TinyBotAnswer(string Message, int[] ProductIds, decimal? MaxBudgetJod);

public record TinyBotReply(string Message, int[] ProductIds = null, int[] CategoryIds = null,
    string Action = null, int Quantity = 1);

public record TinyBotWidgetModel(bool Rtl, Dictionary<string, string> Text);
