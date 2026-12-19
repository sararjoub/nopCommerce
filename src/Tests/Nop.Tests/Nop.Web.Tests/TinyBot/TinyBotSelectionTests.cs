using Nop.Web.TinyBot;
using NUnit.Framework;

namespace Nop.Tests.Nop.Web.Tests.TinyBot;

[TestFixture]
public class TinyBotSelectionTests
{
    private static TinyBotCatalogSnapshot Catalog() => new(
        [
            new(1, "Mini Sofa", "5 JOD", 5, "/sofa.jpg", "/sofa", "available",
                [10], ["Mini Sofa", "أريكة مصغرة"], "A pink two-seat sofa.", true, true, 1),
            new(2, "Mini Table", "2 JOD", 2, "/table.jpg", "/table", "available",
                [10], ["Mini Table", "طاولة مصغرة"], "", true, true, 1),
            new(3, "Mini Cake", "12 JOD", 12, "/cake.jpg", "/cake", "available",
                [20], ["Mini Cake", "كعكة مصغرة"], "", true, true, 1),
            new(4, "Mini Chair", "3 JOD", 3, "/chair.jpg", "/chair", "outofstock",
                [10], ["Mini Chair", "كرسي مصغر"], "", false, true, 1)
        ],
        [
            new(10, "Mini Furniture", ["Mini Furniture", "الأثاث المصغر"], 3, "/furniture"),
            new(20, "Mini Food", ["Mini Food", "الأطعمة المصغرة"], 1, "/food")
        ],
        "Tiny World", []);

    [TestCase("Find products under 5 JOD", false)]
    [TestCase("ابحث عن منتجات بأقل من ٥ دنانير", true)]
    public void StrictBudgetExcludesEqualPricesAndUnavailableProducts(string question, bool rtl)
    {
        var reply = TinyBotSelection.Resolve(Catalog(), question, [], rtl);
        Assert.That(reply.ProductIds, Is.EqualTo(new[] { 2 }));
    }

    [TestCase("My budget is 6 JOD", false)]
    [TestCase("أريد أثاث مصغر بميزانيتي ٦ دنانير", true)]
    public void BudgetIncludesOnlyAvailableProductsWithinLimit(string question, bool rtl)
    {
        var reply = TinyBotSelection.Resolve(Catalog(), question, [], rtl);
        Assert.That(reply.ProductIds, Is.EquivalentTo(new[] { 1, 2 }));
    }

    [Test]
    public void ArabicProductNameFindsEnglishCatalogItem()
    {
        var reply = TinyBotSelection.Resolve(Catalog(), "سعر الأريكة", [], true);
        Assert.That(reply.ProductIds, Is.EqualTo(new[] { 1 }));
        Assert.That(reply.Message, Does.Contain("5"));
    }

    [Test]
    public void RangeUsesAllPricesInTheRequestedCategory()
    {
        var reply = TinyBotSelection.Resolve(Catalog(), "What is the price range of Mini Furniture?", [], false);
        Assert.That(reply.Message, Does.Contain("2").And.Contain("5"));
        Assert.That(reply.ProductIds, Is.EquivalentTo(new[] { 1, 2, 4 }));
    }

    [Test]
    public void OrdinalResolvesAgainstPreviousCards()
    {
        var reply = TinyBotSelection.Resolve(Catalog(), "Add the first to cart", [2, 1], false);
        Assert.That(reply.Action, Is.EqualTo("cart"));
        Assert.That(reply.ProductIds, Is.EqualTo(new[] { 2 }));
    }

    [Test]
    public void ArabicWishlistRequestCarriesQuantity()
    {
        var reply = TinyBotSelection.Resolve(Catalog(), "أضف ٢ أريكة للمفضلة", [], true);
        Assert.That(reply.Action, Is.EqualTo("wishlist"));
        Assert.That(reply.Quantity, Is.EqualTo(2));
        Assert.That(reply.ProductIds, Is.EqualTo(new[] { 1 }));
    }

    [Test]
    public void ExplicitMultipleProductsCanBeAdded()
    {
        var reply = TinyBotSelection.Resolve(Catalog(), "Add sofa and table to cart", [], false);
        Assert.That(reply.Action, Is.EqualTo("cart"));
        Assert.That(reply.ProductIds, Is.EquivalentTo(new[] { 1, 2 }));
    }

    [Test]
    public void BothPreviousProductsCanBeAdded()
    {
        var reply = TinyBotSelection.Resolve(Catalog(), "Add both to wishlist", [1, 2], false);
        Assert.That(reply.Action, Is.EqualTo("wishlist"));
        Assert.That(reply.ProductIds, Is.EqualTo(new[] { 1, 2 }));
    }

    [Test]
    public void InvalidQuantityDoesNotTriggerAnAction()
    {
        var reply = TinyBotSelection.Resolve(Catalog(), "Add 100 sofas to cart", [], false);
        Assert.That(reply.Action, Is.Null);
    }

    [TestCase("How do I add sofa to cart")]
    [TestCase("Do not add sofa to cart")]
    public void QuestionsAndNegationsDoNotPerformActions(string question)
    {
        var reply = TinyBotSelection.Resolve(Catalog(), question, [], false);
        Assert.That(reply?.Action, Is.Null);
    }

    [Test]
    public void UnknownProductDoesNotReturnUnrelatedBudgetItems()
    {
        var reply = TinyBotSelection.Resolve(Catalog(), "Find unicorns under 5 JOD", [], false);
        Assert.That(reply.ProductIds, Is.Null.Or.Empty);
    }

    [Test]
    public void PartialProductNameDoesNotTriggerAnAction()
    {
        var reply = TinyBotSelection.Resolve(Catalog(), "Add blue sofa to cart", [], false);
        Assert.That(reply.Action, Is.Null);
    }

    [Test]
    public void ExactProductNameWinsOverPartialMatchesDuringShoppingActions()
    {
        var catalog = Catalog();
        catalog = catalog with
        {
            Products = [.. catalog.Products, new(5, "Mini Side Table", "6 JOD", 6, "/side.jpg", "/side",
                "available", [10], ["Mini Side Table"], "", true, true, 1)]
        };
        var reply = TinyBotSelection.Resolve(catalog, "Add Mini Side Table to cart", [], false);
        Assert.That(reply.Action, Is.EqualTo("cart"));
        Assert.That(reply.ProductIds, Is.EqualTo(new[] { 5 }));
    }

    [Test]
    public void CategoryListReturnsActualCategoryIds()
    {
        var reply = TinyBotSelection.Resolve(Catalog(), "Show categories", [], false);
        Assert.That(reply.CategoryIds, Is.EquivalentTo(new[] { 10, 20 }));
    }

    [TestCase("What products do you sell?", false)]
    [TestCase("شو المنتجات يلي موجودة بالموقع؟", true)]
    public void GeneralCatalogQuestionsReturnRealProducts(string question, bool rtl)
    {
        var reply = TinyBotSelection.Resolve(Catalog(), question, [], rtl);
        Assert.That(reply.ProductIds, Is.Not.Empty);
        Assert.That(reply.ProductIds.All(id => id is 1 or 2 or 3 or 4), Is.True);
    }

    [Test]
    public void CheapestUsesPriceRatherThanCatalogOrder()
    {
        var reply = TinyBotSelection.Resolve(Catalog(), "Cheapest furniture", [], false);
        Assert.That(reply.ProductIds, Is.EqualTo(new[] { 2 }));
    }

    [TestCase("What is the most expensive product on the site?", false, 3)]
    [TestCase("شو أرخص منتج بالموقع؟", true, 2)]
    public void FindsTheExtremeAcrossTheStore(string question, bool rtl, int expectedId)
    {
        var reply = TinyBotSelection.Resolve(Catalog(), question, [], rtl);
        Assert.That(reply.ProductIds, Is.EqualTo(new[] { expectedId }));
    }

    [Test]
    public void GivesBothExtremesInOneReply()
    {
        var reply = TinyBotSelection.Resolve(Catalog(), "شو أرخص منتج وأغلى منتج بالموقع؟", [], true);
        Assert.That(reply.ProductIds, Is.EqualTo(new[] { 2, 3 }));
    }

    [Test]
    public void ProductDescriptionComesFromTheCatalog()
    {
        var reply = TinyBotSelection.Resolve(Catalog(), "Tell me about the mini sofa.", [], false);
        Assert.That(reply.Message, Is.EqualTo("A pink two-seat sofa."));
        Assert.That(reply.ProductIds, Is.EqualTo(new[] { 1 }));
    }

    [TestCase("قم باضافة البيتزا المصغرة الى سلة الشراء الان", "cart", 64)]
    [TestCase("اريد ان تقوم باضافه برغر مصغر الى قائمتي المفضله", "wishlist", 65)]
    [TestCase("Could you please save the Mini Burger to my favourites now?", "wishlist", 65)]
    public void NaturalLanguageShoppingCommandsUseTheExactProduct(string question, string action, int productId)
    {
        var catalog = Catalog();
        catalog = catalog with
        {
            Products = [.. catalog.Products,
                new(64, "Mini Pizza", "2.5 JOD", 2.5m, null, "/pizza", "available",
                    [20], ["Mini Pizza", "بيتزا مصغرة"], "", true, true, 1),
                new(65, "Mini Burger", "2 JOD", 2, null, "/burger", "available",
                    [20], ["Mini Burger", "برغر مصغر"], "", true, true, 1)]
        };
        var result = TinyBotSelection.Resolve(catalog, question, [], TinyBotSelection.IsArabic(question));
        Assert.That(result.Action, Is.EqualTo(action));
        Assert.That(result.ProductIds, Is.EqualTo(new[] { productId }));
    }

    [Test]
    public void UnknownShoppingTargetNeverUsesThePreviouslyShownProduct()
    {
        var reply = TinyBotSelection.Resolve(Catalog(), "Add Mini Unicorn to my wishlist now", [1], false);
        Assert.That(reply.Action, Is.Null);
        Assert.That(reply.ProductIds, Is.Empty);
    }

    [Test]
    public void ArabicPronounCanAddASinglePreviouslyShownProduct()
    {
        var reply = TinyBotSelection.Resolve(Catalog(), "ضيفها للسلة", [1], true);
        Assert.That(reply.Action, Is.EqualTo("cart"));
        Assert.That(reply.ProductIds, Is.EqualTo(new[] { 1 }));
    }

    [Test]
    public void AvailabilityAndPriceAreAnsweredTogether()
    {
        var reply = TinyBotSelection.Resolve(Catalog(), "هل الأريكة المصغرة متوفرة؟ وكم سعرها؟", [], true);
        Assert.That(reply.Message, Does.Contain("متاح").And.Contain("5"));
        Assert.That(reply.ProductIds, Is.EqualTo(new[] { 1 }));
    }

    [TestCase("Help me design a miniature room.", false)]
    [TestCase("ساعدني في تصميم غرفة مصغرة", true)]
    public void DesignRequestsReachDesignSupport(string question, bool rtl)
    {
        Assert.That(TinyBotSelection.IsDesignQuestion(question), Is.True);
        Assert.That(TinyBotSelection.Resolve(Catalog(), question, [], rtl), Is.Null);
        Assert.That(TinyBotSelection.DesignFallback(Catalog(), question, rtl).ProductIds, Does.Contain(1));
    }
}
