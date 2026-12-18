using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Services.Catalog;
using Nop.Services.Directory;
using Nop.Services.Html;
using Nop.Services.Localization;
using Nop.Services.Seo;
using Nop.Services.Topics;
using Nop.Web.Factories;
using Nop.Web.Framework.Mvc.Routing;

namespace Nop.Web.TinyBot;

public class TinyBotCatalog(
    IProductService products, ICategoryService categories, IProductModelFactory productModels,
    IStoreContext storeContext, IWorkContext workContext, ICurrencyService currencies,
    ILocalizationService localization, IUrlHelperFactory urlHelpers, IHttpContextAccessor httpContext,
    ITopicService topics, IHtmlFormatter html, ILanguageService languages, IUrlRecordService urlRecords)
{
    public async Task<TinyBotCatalogSnapshot> ReadAsync(bool? rtl = null)
    {
        var store = await storeContext.GetCurrentStoreAsync();
        var workingLanguage = await workContext.GetWorkingLanguageAsync();
        var currency = await workContext.GetWorkingCurrencyAsync();
        var jod = await currencies.GetCurrencyByCodeAsync("JOD");
        var publishedLanguages = await languages.GetAllLanguagesAsync(storeId: store.Id);
        var ar = publishedLanguages.FirstOrDefault(l => l.Rtl);
        var en = publishedLanguages.FirstOrDefault(l => l.LanguageCulture?.StartsWith("en", StringComparison.OrdinalIgnoreCase) == true);
        var target = (rtl ?? workingLanguage.Rtl) ? ar : en;
        var targetId = target?.Id ?? workingLanguage.Id;
        var url = urlHelpers.GetUrlHelper(new ActionContext(httpContext.HttpContext,
            httpContext.HttpContext.GetRouteData(), new Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor()));

        async Task<string[]> AliasesAsync<T>(T entity, System.Linq.Expressions.Expression<Func<T, string>> name)
            where T : Nop.Core.BaseEntity, Nop.Core.Domain.Localization.ILocalizedEntity
        {
            var names = new List<string> { await localization.GetLocalizedAsync(entity, name, 0) };
            foreach (var language in new[] { ar, en }.Where(l => l != null))
                names.Add(await localization.GetLocalizedAsync(entity, name, language.Id));
            return names.Where(n => !string.IsNullOrWhiteSpace(n)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        }

        var publicTopics = new List<TinyBotTopic>();
        foreach (var topic in (await topics.GetAllTopicsAsync(store.Id)).Where(t => !t.IsPasswordProtected && !t.SubjectToAcl))
        {
            var title = await localization.GetLocalizedAsync(topic, x => x.Title, targetId);
            var body = await localization.GetLocalizedAsync(topic, x => x.Body, targetId);
            if (!string.IsNullOrWhiteSpace(title) && !string.IsNullOrWhiteSpace(body))
                publicTopics.Add(new TinyBotTopic(title, PlainText(body)));
        }

        var categoryList = new List<TinyBotCategory>();
        foreach (var category in await categories.GetAllCategoriesAsync(store.Id))
        {
            var name = await localization.GetLocalizedAsync(category, x => x.Name, targetId);
            var slug = await urlRecords.GetSeNameAsync(category);
            var link = url.RouteUrl(NopRoutingDefaults.RouteName.Generic.Category, new { SeName = slug });
            categoryList.Add(new TinyBotCategory(category.Id, name, await AliasesAsync(category, x => x.Name), 0, link));
        }

        var all = new List<Product>();
        for (var page = 0; ; page++)
        {
            var batch = await products.SearchProductsAsync(pageIndex: page, pageSize: 100,
                storeId: store.Id, visibleIndividuallyOnly: true, languageId: workingLanguage.Id);
            all.AddRange(batch);
            if (batch.Count < 100) break;
        }

        var models = (await productModels.PrepareProductOverviewModelsAsync(all, productThumbPictureSize: 180)).ToDictionary(x => x.Id);
        var cards = new List<TinyBotCard>();
        var counts = categoryList.ToDictionary(c => c.Id, _ => 0);
        foreach (var product in all)
        {
            var model = models[product.Id];
            var price = model.ProductPrice;
            decimal? priceJod = null;
            if (!price.HidePrices && !price.CallForPrice && price.PriceValue.HasValue && jod != null)
                priceJod = await currencies.ConvertCurrencyAsync(price.PriceValue.Value, currency, jod);

            var ids = (await categories.GetProductCategoriesByProductIdAsync(product.Id))
                .Select(x => x.CategoryId).Where(counts.ContainsKey).Distinct().ToArray();
            foreach (var id in ids) counts[id]++;

            var availability = "available";
            if (price.AvailableForPreOrder) availability = "preorder";
            else if (product.ManageInventoryMethod != ManageInventoryMethod.DontManageStock &&
                     await products.GetTotalStockQuantityAsync(product) <= 0)
                availability = product.BackorderMode == BackorderMode.NoBackorders ? "outofstock" : "backorder";

            var link = url.RouteUrl(NopRoutingDefaults.RouteName.Generic.Product, new { SeName = model.SeName });
            if (string.IsNullOrEmpty(link)) continue;
            var description = await localization.GetLocalizedAsync(product, x => x.FullDescription, targetId);
            if (string.IsNullOrWhiteSpace(description))
                description = await localization.GetLocalizedAsync(product, x => x.ShortDescription, targetId);
            description = PlainText(description);
            var simple = product.ProductType == ProductType.SimpleProduct && !product.CustomerEntersPrice && !product.IsRental;
            cards.Add(new TinyBotCard(product.Id, await localization.GetLocalizedAsync(product, x => x.Name, targetId),
                price.HidePrices ? null : price.Price, priceJod, model.PictureModels.FirstOrDefault()?.ImageUrl,
                link, availability, ids, await AliasesAsync(product, x => x.Name), description,
                simple && !price.DisableBuyButton && availability != "outofstock",
                simple && !price.DisableWishlistButton, Math.Max(1, product.OrderMinimumQuantity)));
        }
        return new TinyBotCatalogSnapshot(cards, categoryList.Select(c => c with { Count = counts[c.Id] }).ToArray(),
            store.Name, publicTopics);
    }

    private string PlainText(string value)
    {
        var text = html.ConvertHtmlToPlainText(value, decode: true, replaceAnchorTags: true);
        text = Regex.Replace(text, @"</(?:p|div|li|h[1-6])\s*>", "\n", RegexOptions.IgnoreCase);
        return html.StripTags(text).Trim();
    }
}
