using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Core.Domain.Orders;
using Nop.Core.Http;
using Nop.Services.Customers;
using Nop.Web.TinyBot;

namespace Nop.Web.Controllers;

[Route("tiny-bot")]
[AutoValidateAntiforgeryToken]
public class TinyBotController(TinyBotCatalog catalog, TinyBotGemini gemini, IWorkContext workContext,
    ICustomerService customers) : BasePublicController
{
    [HttpGet("preview")]
    public IActionResult Preview() => View("~/Views/TinyBot/Preview.cshtml");

    [HttpGet("preview/catalog")]
    public async Task<IActionResult> PreviewCatalog([FromQuery] decimal? maxJod)
    {
        if (!HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment()) return NotFound();
        var snapshot = await catalog.ReadAsync();
        var matches = snapshot.Products.Where(p => !maxJod.HasValue ||
            (p.PriceJod.HasValue && p.PriceJod.Value <= maxJod.Value));
        return Json(new { total = snapshot.Products.Count, categories = snapshot.Categories, matches = matches.ToArray() });
    }

    [HttpPost("chat")]
    public async Task<IActionResult> Chat([FromBody] TinyBotRequest request, CancellationToken cancellationToken)
    {
        var siteLanguage = await workContext.GetWorkingLanguageAsync();
        var rtl = TinyBotSelection.IsArabic(request?.Message);
        if (!rtl && !Regex.IsMatch(request?.Message ?? string.Empty, @"[A-Za-z]"))
            rtl = siteLanguage.Rtl;
        var labels = TinyBotText.Defaults(rtl);
        if (string.IsNullOrWhiteSpace(request?.Message) || request.Message.Length > 600)
            return BadRequest(new { error = labels["Unavailable"] });

        var history = (request.History ?? []).Where(t => t != null && t.Role is "user" or "assistant" &&
            !string.IsNullOrWhiteSpace(t.Text)).TakeLast(6)
            .Select(t => new TinyBotTurn(t.Role, t.Text[..Math.Min(t.Text.Length, 600)])).ToList();
        if (history.Select(t => t.Text).Append(request.Message).Any(ContainsPrivateData))
            return BadRequest(new { error = labels["Private"] });

        var snapshot = await catalog.ReadAsync(rtl);
        var reply = TinyBotSelection.Resolve(snapshot, request.Message, request.RecentProductIds, rtl);
        var source = "catalog";
        string providerStatus = null;
        var designQuestion = TinyBotSelection.IsDesignQuestion(request.Message);
        if (reply == null && !designQuestion)
            reply = TinyBotSelection.CatalogFallback(snapshot, request.Message, request.RecentProductIds, rtl);

        if (reply == null && designQuestion && await gemini.IsConfiguredAsync())
        {
            try
            {
                var selected = TinyBotSelection.ForQuestion(snapshot, request.Message);
                var answer = await gemini.ReplyAsync(request.Message.Trim(), history, selected, rtl, cancellationToken);
                var allowed = selected.Products.Select(p => p.Id).ToHashSet();
                reply = new TinyBotReply(answer.Message[..Math.Min(answer.Message.Length, 1600)],
                    answer.ProductIds.Where(allowed.Contains).Distinct().Take(4).ToArray());
                source = "gemini";
            }
            catch (TinyBotGeminiUnavailable ex)
            {
                providerStatus = ex.Message;
                reply = TinyBotSelection.DesignFallback(snapshot, request.Message, rtl);
                source = "fallback";
            }
        }
        if (reply == null && designQuestion)
        {
            reply = TinyBotSelection.DesignFallback(snapshot, request.Message, rtl);
            source = "fallback";
        }
        reply ??= new TinyBotReply(rtl
            ? "لم أجد معلومات مؤكدة عن ذلك. اسألني عن اسم منتج أو قسم أو ميزانية."
            : "I couldn’t find confirmed information about that. Try a product name, category, or budget.");

        var signedIn = await customers.IsRegisteredAsync(await workContext.GetCurrentCustomerAsync());
        var action = reply.Action;
        var message = reply.Message;
        var byId = snapshot.Products.ToDictionary(p => p.Id);
        var selectedProducts = (reply.ProductIds ?? []).Distinct().Where(byId.ContainsKey).Select(id => byId[id]).ToArray();
        var links = new List<object>();
        void Link(string key, string href)
        {
            if (!string.IsNullOrWhiteSpace(href)) links.Add(new { label = labels[key], url = href });
        }
        void AccountLinks(string returnUrl = null)
        {
            Link("SignIn", Url.RouteUrl(NopRouteNames.General.LOGIN, new { returnUrl }));
            Link("Register", Url.RouteUrl(NopRouteNames.Standard.REGISTER, new { returnUrl }));
        }
        string CartUrl(int id, ShoppingCartType type, int quantity) =>
            Url.RouteUrl(NopRouteNames.Ajax.ADD_PRODUCT_TO_CART_CATALOG,
                new { productId = id, shoppingCartTypeId = (int)type, quantity });

        if (action == "cart" && !signedIn)
        {
            action = null;
            message = labels["LoginNeeded"];
            AccountLinks(selectedProducts.FirstOrDefault()?.Url);
        }
        else if (action is "cart" or "wishlist")
        {
            if (selectedProducts.Length == 0 || selectedProducts.Any(p => action == "cart" ? !p.CanCart : !p.CanWishlist))
            {
                action = null;
                message = labels["ActionFailed"];
                Link("Continue", selectedProducts.FirstOrDefault()?.Url);
            }
        }
        else if (action == "checkout")
        {
            var checkout = Url.RouteUrl(NopRouteNames.Standard.CHECKOUT);
            if (signedIn) Link("Checkout", checkout);
            else
            {
                message = labels["LoginNeeded"];
                AccountLinks(checkout);
            }
            action = null;
        }
        else if (action == "account")
        {
            if (signedIn) Link("Account", Url.RouteUrl(NopRouteNames.General.CUSTOMER_INFO));
            else AccountLinks();
            action = null;
        }
        else if (action == "cartPage" || action == "wishlistPage")
        {
            Link(action == "cartPage" ? "CartPage" : "WishlistPage",
                Url.RouteUrl(action == "cartPage" ? NopRouteNames.General.CART : NopRouteNames.General.WISHLIST));
            action = null;
        }

        var categories = snapshot.Categories.ToDictionary(c => c.Id);
        foreach (var id in (reply.CategoryIds ?? []).Distinct().Where(categories.ContainsKey))
        {
            var category = categories[id];
            if (!string.IsNullOrWhiteSpace(category.Url))
                links.Add(new { label = category.Name, url = category.Url });
        }
        var cards = selectedProducts.Select(p => new
        {
            id = p.Id, name = p.Name, price = p.Price, image = p.Image, url = p.Url, availability = p.Availability,
            cartUrl = signedIn && p.CanCart ? CartUrl(p.Id, ShoppingCartType.ShoppingCart,
                action == "cart" ? reply.Quantity : p.MinimumQuantity) : null,
            wishlistUrl = p.CanWishlist ? CartUrl(p.Id, ShoppingCartType.Wishlist,
                action == "wishlist" ? reply.Quantity : p.MinimumQuantity) : null,
            loginUrl = !signedIn ? Url.RouteUrl(NopRouteNames.General.LOGIN, new { returnUrl = p.Url }) : null,
            registerUrl = !signedIn ? Url.RouteUrl(NopRouteNames.Standard.REGISTER, new { returnUrl = p.Url }) : null,
            cartPageUrl = signedIn ? Url.RouteUrl(NopRouteNames.General.CART) : null,
            wishlistPageUrl = Url.RouteUrl(NopRouteNames.General.WISHLIST),
            checkoutUrl = signedIn ? Url.RouteUrl(NopRouteNames.Standard.CHECKOUT) : null,
            canCart = p.CanCart, canWishlist = p.CanWishlist
        }).ToArray();
        var developmentStatus = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment()
            ? providerStatus : null;
        return Json(new { message, cards, links, action, rtl, labels, source, providerStatus = developmentStatus });
    }

    private static bool ContainsPrivateData(string value) => Regex.IsMatch(value,
        @"[\w.+-]+@[\w.-]+\.[A-Za-z]{2,}|(?:[\p{Nd}][\s().+-]*){7,}", RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));
}
