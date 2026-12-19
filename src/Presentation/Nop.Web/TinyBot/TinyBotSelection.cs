using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Nop.Web.TinyBot;

public static class TinyBotSelection
{
    private static readonly Dictionary<string, string> Concepts = BuildConcepts();
    private static readonly HashSet<string> Stop = new(StringComparer.Ordinal)
    {
        "mini", "miniature", "مصغر", "مصغره", "مصغرات", "the", "a", "an", "of", "for", "to", "in",
        "me", "my", "i", "is", "are", "and", "or", "show", "find", "want", "please", "have", "has",
        "what", "which", "how", "much", "price", "prices", "cost", "range", "budget", "under", "below",
        "all", "both", "them", "the", "explore", "discover", "available", "availability", "stock", "link", "links", "url",
        "product", "products", "item", "items", "collection", "collections", "within", "is", "my", "around",
        "cheapest", "least", "most", "expensive", "many", "number", "count", "quantity", "qty",
        "image", "images", "picture", "pictures", "photo", "photos", "it", "this", "that", "these",
        "first", "second", "third", "fourth", "to", "up", "at", "most", "than", "between", "from",
        "jod", "dinar", "dinars", "add", "put", "save", "cart", "basket", "wishlist", "favorites", "pieces", "piece", "units", "unit",
        "do", "does", "you", "sell", "store", "shop", "here", "list", "selling", "website", "site", "on", "our",
        "description", "details", "information", "about", "tell", "describe", "specifications", "specs",
        "في", "من", "عن", "على", "الي", "لي", "عندكم", "عندك", "هل", "ما", "ماذا", "شو", "كم", "ايش",
        "هي", "هو", "و", "او", "اعرض", "ارني", "وريني", "ابحث", "عايز", "اريد", "ممكن", "رجاء",
        "عدد", "كمية", "ارخص", "الارخص", "اغلي", "الاغلي", "كلهم", "كلها", "الكل", "جميع", "كلاهما", "الاثنين",
        "سعر", "سعره", "سعرها", "اسعار", "الاسعار", "اسعاركم", "بكم", "نطاق", "ميزانيه", "بميزانيه", "ميزانيتي", "بميزانيتي",
        "اقل", "باقل", "اكتر", "اكثر", "تحت", "حتى", "بحدود", "عندي", "معي", "حد", "اقصي",
        "المتوفره", "المتاحه", "الموجوده", "متوفره", "متاحه", "المتوفر", "المتاح", "الموجود",
        "موجوده", "موجود", "بالموقع", "الموقع", "بالمتجر", "المتجر", "يلي", "اللي", "بتبيعوا", "بتبيعو", "عنا",
        "وصف", "تفاصيل", "معلومات", "احكيلي", "خبرني", "مواصفات", "واغلي", "وارخص", "ورابط", "الرابط", "رابط",
        "دينار", "دنانير", "دينا", "د", "ا", "اضف", "ضيف", "اضيف", "اضافه", "ضيفلي", "حط", "حطلي", "احفظ", "للسله",
        "السله", "المفضله", "للمفضله", "قائمه", "الرغبات", "قطع", "حبات", "السابق", "اول", "الاولى", "الاول", "الثاني", "الثانيه", "الثالث", "الثالثه", "الرابع", "الرابعه", "المنتج", "منتج", "منتجات", "المنتجات"
    };

    private const string AddVerb = "add|put|save|اضف|اضيف|اضيفلي|ضيف|ضيفلي|اضافه|حط|حطلي|احفظ|خلي|سجل";
    private const string CartDestination = @"(?:(?:shopping )?(?:cart|basket)|(?:للسله|ل?سله(?: (?:الشراء|التسوق|المشتريات|مشترياتي))?|السله|سلتي))";
    private const string WishlistDestination = @"(?:wish ?list|favou?rites?|(?:قايم(?:تي|ه) )?(?:مفضلتي|المفضله|مفضله|الرغبات)|للمفضله)";
    private const string ActionFiller = @"(?:please|now|for me|for later|(?:to|in|into|on)(?: my| the)?|(?:قم|قومي|اريد|بدي|عايز|عاوزه|ممكن|لو سمحت|من فضلك|ان تقوم|انك|ان|لي|الان|هلا|هسه|الى|الي|في|علي|على))";
    private const string ActionPrefix = @"(?:(?:" + ActionFiller + @"|can you|could you|would you|i want you to)\s+)*";
    private const string ActionCommand = @"^" + ActionPrefix + @"(?:" + AddVerb + @"|ب(?:اضافه|اضف)|(?:اضف|ضيف|حط)ها?)\b";
    private const string ActionDestination = @"\b(?:" + CartDestination + "|" + WishlistDestination + @")\b";

    private static string ActionTarget(string question)
    {
        var target = Regex.Replace(question, ActionCommand, string.Empty);
        target = Regex.Replace(target, ActionDestination, " ");
        target = Regex.Replace(target, @"\b" + ActionFiller + @"\b", " ");
        return target.Trim();
    }

    private static Dictionary<string, string> BuildConcepts()
    {
        var groups = new (string Key, string Words)[]
        {
            ("furniture", "furniture|furnishings|اثاث|الاثاث"),
            ("garden", "garden|gardens|gardening|حديقه|حدائق|الحدائق|الحديقه|بستان"),
            ("building", "building|buildings|architecture|مبني|مباني|المباني|بناء"),
            ("food", "food|foods|meal|meals|طعام|اطعمه|الاطعمه|اكل|اكلات"),
            ("sofa", "sofa|sofas|couch|couches|settee|اريكه|اريكته|ارائك|الارائك|كنبه|كنبات|صالون"),
            ("table", "table|tables|طاوله|طاولات|الطاولات|مائده|موائد"),
            ("chair", "chair|chairs|كرسي|كراسي|الكراسي"),
            ("bed", "bed|beds|سرير|اسره|الاسره"),
            ("shelf", "shelf|shelves|shelving|رف|رفوف|الرفوف"),
            ("cabinet", "cabinet|cabinets|wardrobe|wardrobes|خزانه|خزائن|دولاب"),
            ("lamp", "lamp|lamps|light|lights|مصباح|مصابيح|اباجوره"),
            ("plant", "plant|plants|نبات|نباتات|النباتات"),
            ("flower", "flower|flowers|floral|زهره|زهور|ازهار|الازهار"),
            ("house", "house|houses|home|homes|بيت|بيوت|منزل|منازل"),
            ("cake", "cake|cakes|كيك|كعكه|كعكات"),
            ("burger", "burger|burgers|برغر|برجر"),
            ("icecream", "icecream|ايسكريم"),
            ("shipping", "shipping|delivery|شحن|الشحن|توصيل|التوصيل"),
            ("returns", "return|returns|refund|refunds|ارجاع|الارجاع|استرجاع|الاسترجاع"),
            ("contact", "contact|support|اتصال|التواصل|الدعم"),
            ("privacy", "privacy|خصوصيه|الخصوصيه"),
            ("payment", "payment|payments|pay|دفع|الدفع")
        };
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (key, words) in groups)
        {
            result[key] = key;
            foreach (var word in words.Split('|'))
                result[Fold(word)] = key;
        }
        return result;
    }

    public static string Fold(string value)
    {
        var result = new StringBuilder();
        foreach (var c in (value ?? string.Empty).ToLowerInvariant().Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark || c == 'ـ') continue;
            if (char.GetUnicodeCategory(c) == UnicodeCategory.DecimalDigitNumber)
                result.Append(((int)char.GetNumericValue(c)).ToString(CultureInfo.InvariantCulture));
            else
                result.Append(c switch { 'أ' or 'إ' or 'آ' or 'ٱ' => 'ا', 'ى' => 'ي', 'ة' => 'ه', _ => c });
        }
        return result.ToString();
    }

    public static bool IsArabic(string value) => Regex.IsMatch(value ?? string.Empty, @"[\u0600-\u06ff]");

    private static string Canonical(string word)
    {
        if (Concepts.TryGetValue(word, out var concept)) return concept;
        if (word.StartsWith("و", StringComparison.Ordinal) && word.Length > 3)
        {
            var rest = word[1..];
            if (Concepts.TryGetValue(rest, out concept)) return concept;
            if (rest.StartsWith("ال", StringComparison.Ordinal) && Concepts.TryGetValue(rest[2..], out concept)) return concept;
        }
        if (word.StartsWith("ال", StringComparison.Ordinal) && word.Length > 3)
            return Concepts.GetValueOrDefault(word[2..], word[2..]);
        return word;
    }

    private static HashSet<string> Terms(string value)
    {
        var folded = Fold(value).Replace("ice cream", "icecream").Replace("ايس كريم", "ايسكريم");
        return Regex.Split(folded, @"[^\p{L}\p{N}]+")
            .Where(w => w.Length > 1 && !w.All(char.IsDigit) && !Stop.Contains(w) && !Stop.Contains(Canonical(w)))
            .Select(Canonical).ToHashSet(StringComparer.Ordinal);
    }

    private static bool Has(string folded, params string[] phrases)
    {
        var words = " " + Regex.Replace(folded, @"[^\p{L}\p{N}]+", " ").Trim() + " ";
        return phrases.Any(p => words.Contains(" " + Fold(p) + " ", StringComparison.Ordinal));
    }

    private static decimal? Number(string value) =>
        decimal.TryParse(value?.Replace('٫', '.').Replace(',', '.'), NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out var n) && n >= 0 ? n : null;

    public static (decimal? Min, decimal? Max, bool StrictMax) Budget(string question)
    {
        var q = Fold(question).Replace('٫', '.').Replace("٬", string.Empty);
        const string number = @"(\d{1,7}(?:[.,]\d{1,3})?)";
        var range = Regex.Match(q, @"(?:between|from|بين|من)\s+" + number +
            @"\s*(?:and|to|الى|الي|و)\s*" + number, RegexOptions.CultureInvariant);
        if (range.Success)
        {
            var a = Number(range.Groups[1].Value);
            var b = Number(range.Groups[2].Value);
            if (a.HasValue && b.HasValue) return (Math.Min(a.Value, b.Value), Math.Max(a.Value, b.Value), false);
        }
        var upper = Regex.Match(q,
            @"(?:under|below|less than|up to|at most|no more than|budget(?: is| of)?|اقل من|تحت|حتي|حد اقصي|ميزانيه(?: قدرها)?|بميزانيه|ميزانيتي|بميزانيتي|بحدود|عندي|معي|لا يتجاوز)\s*[:=]?\s*" + number,
            RegexOptions.CultureInvariant);
        if (upper.Success)
        {
            var strict = Regex.IsMatch(upper.Value, @"^(?:under|below|less than|اقل من|تحت)");
            return (null, Number(upper.Groups[1].Value), strict);
        }
        var lower = Regex.Match(q, @"(?:over|more than|اكثر من|فوق)\s*" + number);
        return lower.Success ? (Number(lower.Groups[1].Value), null, false) : (null, null, false);
    }

    public static TinyBotCatalogSnapshot ForQuestion(TinyBotCatalogSnapshot catalog, string question)
    {
        var terms = Terms(question);
        var ranked = catalog.Products.Select(p => (Product: p,
                Score: p.Aliases.Select(a => Terms(a).Count(terms.Contains)).DefaultIfEmpty().Max()))
            .OrderByDescending(p => p.Score).ThenBy(p => p.Product.Id).ToArray();
        var chosen = ranked.Where(p => p.Score > 0).Take(12).Select(p => p.Product).ToList();
        var used = chosen.Select(p => p.Id).ToHashSet();
        var groups = catalog.Categories.Select(c => new Queue<TinyBotCard>(ranked.Select(p => p.Product)
            .Where(p => p.CategoryIds.Contains(c.Id) && !used.Contains(p.Id)))).ToArray();
        while (chosen.Count < 24 && groups.Any(g => g.Count > 0))
        {
            foreach (var group in groups)
            {
                while (group.Count > 0 && used.Contains(group.Peek().Id)) group.Dequeue();
                if (group.Count == 0 || chosen.Count >= 24) continue;
                var product = group.Dequeue();
                used.Add(product.Id);
                chosen.Add(product);
            }
        }
        var products = chosen.Select(p => p with
            {
                Description = Shorten(p.Description, 240),
                Aliases = p.Aliases.Take(3).Select(a => Shorten(a, 120)).ToArray()
            }).ToArray();
        var topics = catalog.Topics.OrderByDescending(t => Terms(t.Title).Count(terms.Contains))
            .Take(6).Select(t => new TinyBotTopic(Shorten(t.Title, 100), Shorten(t.Body, 700))).ToArray();
        return new TinyBotCatalogSnapshot(products, catalog.Categories.Take(80).ToArray(), catalog.StoreName, topics);
    }

    public static bool IsDesignQuestion(string question)
    {
        var q = Fold(question);
        return Has(q, "design", "decorate", "decorating", "arrange", "تصميم", "صمم", "تنسيق", "رتب", "اقترح") &&
            Has(q, "room", "garden", "cafe", "café", "غرفه", "الغرفه", "غرفتي", "حديقه", "الحديقه", "مقهى", "مقهي");
    }

    public static TinyBotReply DesignFallback(TinyBotCatalogSnapshot catalog, string question, bool rtl)
    {
        var garden = Has(Fold(question), "garden", "حديقه");
        var concepts = garden ? new[] { "plant", "flower", "garden" } : new[] { "sofa", "table", "lamp", "plant" };
        var ids = new List<int>();
        foreach (var concept in concepts)
        {
            var product = catalog.Products.FirstOrDefault(p => p.Availability != "outofstock" &&
                !ids.Contains(p.Id) && p.Aliases.Append(p.Name).Any(a => Terms(a).Contains(concept)));
            if (product != null) ids.Add(product.Id);
        }
        var message = garden
            ? (rtl ? "ابدأ بتوزيع النباتات في الخلفية، ثم أضف الزهور أو قطع الحديقة الصغيرة على الأطراف." :
                "Arrange plants toward the back, then place flowers or small garden accents around the edges.")
            : (rtl ? "ابدأ بقطعة جلوس، وضع طاولة صغيرة بجانبها، ثم أضف إضاءة أو نبتة لتكملة المشهد." :
                "Start with a seating piece, place a small table beside it, then add a lamp or plant to complete the scene.");
        return new TinyBotReply(message, ids.Take(4).ToArray());
    }

    public static TinyBotReply Resolve(TinyBotCatalogSnapshot catalog, string question, int[] recentIds, bool rtl)
    {
        string Say(string en, string ar) => rtl ? ar : en;
        var q = Fold(question);
        var clean = Regex.Replace(q, @"[^\p{L}\p{N}]+", " ").Trim();
        var add = Regex.IsMatch(clean, ActionCommand);
        var wishlist = Regex.IsMatch(clean, @"\b" + WishlistDestination + @"\b");
        var cart = Regex.IsMatch(clean, @"\b" + CartDestination + @"\b");
        var how = Has(q, "how", "can i", "could i", "كيف", "كيفيه", "هل يمكنني", "هل استطيع", "هل اقدر");
        var negated = Has(q, "do not", "don't", "dont", "لا", "ما تضيف", "ما تضف", "without", "بدون");
        var action = add && !how && !negated && wishlist != cart ? (wishlist ? "wishlist" : "cart") : null;
        var target = action != null ? ActionTarget(clean) : question;
        var terms = Terms(target);
        var recent = (recentIds ?? []).Distinct().Take(4)
            .Select(id => catalog.Products.FirstOrDefault(p => p.Id == id)).Where(p => p != null).ToArray();
        var categoryMatches = catalog.Categories.Where(c => c.Aliases.Append(c.Name).Any(a =>
        {
            var nameTerms = Terms(a);
            return nameTerms.Count > 0 && nameTerms.All(terms.Contains);
        })).ToArray();
        var categoryTerms = categoryMatches.SelectMany(c => c.Aliases.Append(c.Name)).SelectMany(Terms).ToHashSet();
        var specific = action != null ? terms : terms.Where(t => !categoryTerms.Contains(t)).ToHashSet();
        var pool = categoryMatches.Length == 0 ? catalog.Products :
            catalog.Products.Where(p => p.CategoryIds.Intersect(categoryMatches.Select(c => c.Id)).Any()).ToArray();
        var ranked = pool.Select(p => (Product: p, Score: p.Aliases.Append(p.Name)
                .Select(a => Terms(a).Count(specific.Contains)).DefaultIfEmpty().Max()))
            .Where(x => specific.Count == 0 ? categoryMatches.Length > 0 : x.Score > 0)
            .OrderByDescending(x => x.Score).ThenBy(x => x.Product.Id).Select(x => x.Product).ToArray();

        var ordinal = Has(q, "first", "الاول", "الاولى", "اول") ? 0 :
            Has(q, "second", "الثاني", "الثانيه") ? 1 :
            Has(q, "third", "الثالث", "الثالثه") ? 2 :
            Has(q, "fourth", "الرابع", "الرابعه") ? 3 : -1;
        var refers = ordinal >= 0 || Has(q, "this", "that", "it", "these", "them", "هذا", "هذه", "هاي", "هدا", "منهم", "منها") ||
            Has(q, "اضفه", "ضيفه", "ضيفها", "اضفها", "حطه", "حطها");

        var links = Has(q, "link", "links", "url", "رابط", "الرابط", "روابط", "الروابط");
        var images = Has(q, "image", "images", "picture", "pictures", "photo", "photos", "صوره", "الصوره", "صور", "الصور");
        var cheapest = Has(q, "cheapest", "least expensive", "lowest priced", "ارخص", "الارخص", "وارخص", "اقل سعر");
        var expensive = Has(q, "most expensive", "highest priced", "اغلى", "الاغلى", "واغلى", "اعلى سعر");
        var price = cheapest || expensive || Has(q, "price", "prices", "cost", "how much", "range",
            "سعر", "سعره", "سعرها", "اسعار", "الاسعار", "اسعاركم", "بكم", "نطاق", "تكلفه");
        var stock = Has(q, "available", "availability", "stock", "available now", "متوفر", "متوفره", "متاح", "متاحه", "مخزون");
        var details = Has(q, "description", "details", "information about", "tell me about", "describe", "specifications",
            "وصف", "تفاصيل", "معلومات", "احكيلي عن", "خبرني عن", "مواصفات");
        var listCategories = Has(q, "categories", "category list", "الاقسام", "اقسام", "الفئات", "كاتجوري");
        var browse = Has(q, "products", "items", "collection", "منتجات", "المنتجات", "مجموعه", "تشكيله");
        var (min, max, strictMax) = Budget(question);
        var budget = min.HasValue || max.HasValue;

        if (action == null && !budget && !price && IsDesignQuestion(question))
            return null;
        if (Has(q, "checkout", "check out", "complete order", "place order", "اتمام الطلب", "اكمال الطلب", "اكمل الطلب") && action != "cart")
            return new TinyBotReply(Say("Continue to checkout to complete your order.", "تابع إلى صفحة إتمام الطلب لإكمال طلبك."), Action: "checkout");
        if (!add && Has(q, "log in", "login", "sign in", "تسجيل الدخول", "سجل الدخول"))
            return new TinyBotReply(Say("You can sign in or create an account here.", "يمكنك تسجيل الدخول أو إنشاء حساب من هنا."), Action: "account");
        if (add && !how && !negated && cart == wishlist)
            return new TinyBotReply(Say("Should I add the product to your cart or wishlist?",
                "هل تريد إضافة المنتج للسلة أم للمفضلة؟"));

        if (!add && (cart || wishlist) && !how && !price && !budget && !refers && ranked.Length == 0)
            return new TinyBotReply(wishlist ? Say("Open your wishlist here.", "افتح قائمة المفضلة من هنا.") :
                Say("Open your shopping cart here.", "افتح سلة التسوق من هنا."), Action: wishlist ? "wishlistPage" : "cartPage");
        if ((how || negated) && (cart || wishlist) &&
            Regex.IsMatch(clean, @"\b(?:" + AddVerb + @")\b"))
            return new TinyBotReply(Say("Open a product or use its button here to add it.", "افتح المنتج أو استخدم الزر الموجود على بطاقته لإضافته."),
                (recent.Length > 0 ? recent : ranked).Take(4).Select(p => p.Id).ToArray());

        // Prefer products matching all requested name terms over partial search hits.
        // Keep partial matches for an explicit request naming multiple separate products.
        var fullMatches = specific.Count == 0 ? [] : ranked.Where(p => p.Aliases.Append(p.Name)
            .Any(a => specific.All(Terms(a).Contains))).ToArray();
        var candidates = fullMatches.Length > 0 ? fullMatches : ranked;
        if (ordinal >= 0 && ordinal < recent.Length) candidates = [recent[ordinal]];
        else if (candidates.Length == 0 && recent.Length > 0 &&
                 (specific.Count == 0 && (refers || links || images || stock || price || details) || refers && action == null))
            candidates = recent;
        if (action != null)
        {
            var quantityMatch = Regex.Match(target, @"(?:^|\b(?:quantity|qty|عدد)\s+)(\d+)(?=\s|$)");
            if (!quantityMatch.Success)
                quantityMatch = Regex.Match(target, @"\b(\d+)\s+(?:pieces?|units?|قطع|حبات)\b");
            var quantity = 1;
            if (quantityMatch.Success && (!int.TryParse(quantityMatch.Groups[1].Value, out quantity) || quantity < 1 || quantity > 99))
                return new TinyBotReply(Say("Please specify a quantity from 1 to 99.", "يرجى تحديد كمية من ١ إلى ٩٩."));

            var all = Has(q, "all", "both", "الكل", "كلهم", "كلها", "جميع", "كلاهما", "الاثنين");
            var conjunction = Has(q, "and", "و", "مع") || Regex.IsMatch(q, @"(?:^|\s)وال\p{L}+");
            var alternative = Has(q, "or", "او");
            var namedMultiple = candidates.Length is > 1 and <= 4 && specific.Count > 1 && conjunction && !alternative &&
                specific.All(term => candidates.Count(p => p.Aliases.Append(p.Name).Any(a => Terms(a).Contains(term))) == 1);
            var referencedMultiple = all && (refers || Has(q, "both", "كلاهما", "الاثنين", "كلهم", "كلها")) &&
                specific.Count == 0 && ranked.Length == 0 && recent.Length is > 1 and <= 4;
            if (quantity == 1 && (namedMultiple || referencedMultiple))
                return new TinyBotReply(Say("I’ll use the store actions for these products.", "سأستخدم إجراءات المتجر لهذه المنتجات."),
                    (referencedMultiple ? recent : candidates).Select(p => p.Id).ToArray(), Action: action);

            var isReference = ordinal >= 0 ? specific.Count == 0 && ordinal < recent.Length :
                refers && specific.Count == 0 && recent.Length == 1;
            var exactName = ordinal < 0 && fullMatches.Length == 1 && candidates.Length == 1;
            if (!quantityMatch.Success && candidates.Length == 1 && (exactName || isReference))
                quantity = Math.Max(1, candidates[0].MinimumQuantity);
            if (candidates.Length != 1 || (!isReference && !exactName))
                return new TinyBotReply(candidates.Length == 0
                    ? Say("I couldn’t find that product. Please enter its name as listed in the store.", "لم أجد هذا المنتج. اكتب اسمه كما يظهر في المتجر.")
                    : Say("Which product should I add? Choose a product card below.", "أي منتج تريد إضافته؟ اختر المنتج من البطاقات أدناه."),
                    candidates.Take(4).Select(p => p.Id).ToArray());
            return new TinyBotReply(Say("I’ll use the product’s store action.", "سأستخدم إجراء المتجر الخاص بهذا المنتج."),
                [candidates[0].Id], Action: action, Quantity: quantity);
        }
        if (listCategories && categoryMatches.Length == 0 && !budget && !price)
            return new TinyBotReply(Say("These are the store categories.", "هذه أقسام المتجر."),
                CategoryIds: catalog.Categories.Select(c => c.Id).ToArray());

        var relevant = candidates;
        if (relevant.Length == 0 && specific.Count == 0 && (categoryMatches.Length > 0 || budget || price))
            relevant = pool.ToArray();
        if (relevant.Length == 0 && browse && specific.Count == 0) relevant = catalog.Products.ToArray();

        if (Has(q, "how many", "number of products", "product count", "كم عدد", "عدد المنتجات", "كم منتج") &&
            (categoryMatches.Length > 0 || specific.Count == 0 || ranked.Length > 0))
        {
            var count = relevant.Length > 0 ? relevant.Length : pool.Count;
            return new TinyBotReply(Say($"There are {count} listed products in this selection.",
                $"يوجد {count} منتجًا منشورًا في هذه المجموعة."), relevant.Take(4).Select(p => p.Id).ToArray());
        }

        if (budget)
            relevant = relevant.Where(p => p.PriceJod.HasValue &&
                (!min.HasValue || p.PriceJod.Value >= min.Value) &&
                (!max.HasValue || (strictMax ? p.PriceJod.Value < max.Value : p.PriceJod.Value <= max.Value)) &&
                p.Availability != "outofstock").ToArray();

        if (relevant.Length == 1 && stock && price && !budget && !cheapest && !expensive)
        {
            var product = relevant[0];
            var availability = Availability(product, rtl);
            var listedPrice = product.PriceJod is decimal jod
                ? Say($"The listed price is {Format(jod)} JOD.", $"السعر المعروض هو {Format(jod)} د.أ.")
                : Say("The store does not list a price.", "السعر غير معروض في المتجر.");
            return new TinyBotReply($"{availability} {listedPrice}", [product.Id]);
        }

        if (price && !budget)
        {
            var priced = relevant.Where(p => p.PriceJod.HasValue).ToArray();
            if (priced.Length > 0)
            {
                if (cheapest && expensive)
                {
                    var lowest = priced.MinBy(p => p.PriceJod.Value);
                    var highest = priced.MaxBy(p => p.PriceJod.Value);
                    return new TinyBotReply(Say(
                        $"The lowest listed price is {Format(lowest.PriceJod.Value)} JOD and the highest is {Format(highest.PriceJod.Value)} JOD.",
                        $"أقل سعر معروض هو {Format(lowest.PriceJod.Value)} د.أ. وأعلى سعر هو {Format(highest.PriceJod.Value)} د.أ."),
                        new[] { lowest.Id, highest.Id }.Distinct().ToArray());
                }
                if (cheapest || expensive)
                {
                    var chosen = cheapest ? priced.MinBy(p => p.PriceJod.Value) : priced.MaxBy(p => p.PriceJod.Value);
                    return new TinyBotReply(Say($"The listed price is {Format(chosen.PriceJod.Value)} JOD.",
                        $"السعر المعروض هو {Format(chosen.PriceJod.Value)} د.أ."), [chosen.Id]);
                }
                var low = Format(priced.Min(p => p.PriceJod.Value));
                var high = Format(priced.Max(p => p.PriceJod.Value));
                var message = low == high
                    ? Say($"The listed price is {low} JOD.", $"السعر المعروض هو {low} د.أ.")
                    : Say($"Listed prices range from {low} to {high} JOD.", $"تتراوح الأسعار المعروضة بين {low} و{high} د.أ.");
                return new TinyBotReply(message, priced.Take(4).Select(p => p.Id).ToArray());
            }
            if (categoryMatches.Length > 0 || browse || specific.Count == 0)
                return new TinyBotReply(Say("There are no published prices to report for this selection.", "لا توجد أسعار منشورة يمكن عرضها لهذه المجموعة."));
        }
        if (budget && relevant.Length == 0)
            return new TinyBotReply(Say("I couldn’t find an available product within that budget.", "لم أجد منتجًا متاحًا ضمن هذه الميزانية."));
        if (!budget && relevant.Length == 1 && (details || stock))
        {
            var product = relevant[0];
            var message = details && !string.IsNullOrWhiteSpace(product.Description)
                ? Shorten(product.Description, 850)
                : stock ? Availability(product, rtl)
                : Say("The store does not list a description for this product.", "لا يوجد وصف منشور لهذا المنتج في المتجر.");
            return new TinyBotReply(message, [product.Id]);
        }
        if (!budget && !price && !links && !images && !stock && !browse && ranked.Length > 0 &&
            specific.Any(term => !ranked.Any(p => p.Aliases.Append(p.Name).Any(a => Terms(a).Contains(term)))))
            return null;
        if (relevant.Length > 0 && (budget || categoryMatches.Length > 0 || ranked.Length > 0 || links || images || stock || browse))
        {
            var message = budget
                ? Say("These available products fit your budget.", "هذه المنتجات المتاحة تناسب ميزانيتك.")
                : Say("Here are matching products from the store.", "هذه منتجات مطابقة من المتجر.");
            return new TinyBotReply(message, relevant.Take(4).Select(p => p.Id).ToArray());
        }
        if (categoryMatches.Length > 0)
            return new TinyBotReply(Say("This category currently has no matching products.", "لا توجد منتجات مطابقة في هذا القسم حاليًا."),
                CategoryIds: categoryMatches.Select(c => c.Id).ToArray());
        if (links || images || refers)
            return new TinyBotReply(Say("Please tell me which product you mean.", "أخبرني باسم المنتج الذي تقصده من فضلك."));
        if (Has(q, "hello", "hi", "hey", "مرحبا", "اهلا", "السلام عليكم"))
            return new TinyBotReply(Say("Hello! Ask me about products, categories, prices or your budget.", "أهلًا! اسألني عن المنتجات أو الأقسام أو الأسعار أو ميزانيتك."));
        if (q.Trim() is "help" or "مساعده" || Has(q, "what can you do", "شو بتقدر", "ماذا تستطيع"))
            return new TinyBotReply(Say("I can find products, compare listed prices and help with your cart or wishlist.", "أستطيع البحث عن المنتجات ومقارنة أسعارها ومساعدتك في السلة والمفضلة."));

        return null;
    }

    public static TinyBotReply CatalogFallback(TinyBotCatalogSnapshot catalog, string question, int[] recentIds, bool rtl)
    {
        var terms = Terms(question);
        var matches = catalog.Products.Select(p => (Product: p,
                Score: p.Aliases.Append(p.Name).Max(a => Terms(a).Count(terms.Contains))))
            .Where(match => match.Score > 0).OrderByDescending(match => match.Score).ToArray();
        var matched = matches.Length == 0
            ? []
            : matches.Where(match => match.Score == matches[0].Score).Select(match => match.Product).ToArray();
        if (matched.Length == 0 && recentIds?.Length == 1 &&
            Has(Fold(question), "it", "this", "its", "هذا", "هذه", "منه", "منها"))
            matched = catalog.Products.Where(p => p.Id == recentIds[0]).ToArray();

        if (matched.Length == 0)
        {
            var topicMatches = catalog.Topics.Select(t => (Topic: t,
                    Score: Terms(t.Title).Count(terms.Contains)))
                .Where(t => t.Score > 0).OrderByDescending(t => t.Score).Take(2).ToArray();
            return topicMatches.Length > 0 && (topicMatches.Length == 1 || topicMatches[0].Score > topicMatches[1].Score)
                ? new TinyBotReply(Shorten(topicMatches[0].Topic.Body, 850))
                : null;
        }
        if (matched.Length > 1)
            return new TinyBotReply(rtl ? "أي منتج من هذه المنتجات تقصد؟" : "Which of these products do you mean?",
                matched.Take(4).Select(p => p.Id).ToArray());

        var product = matched[0];
        var nameTerms = product.Aliases.Append(product.Name).SelectMany(Terms).ToHashSet();
        var detailTerms = terms.Except(nameTerms).ToHashSet();
        var excerpts = Regex.Split(product.Description ?? string.Empty, @"(?<=[.!?؟])\s+|[\r\n]+")
            .Where(sentence => Terms(sentence).Overlaps(detailTerms)).Take(3).ToArray();
        var message = excerpts.Length > 0
            ? (rtl ? "بحسب الوصف المنشور للمنتج:" : "From the published product description:") + "\n" +
              Shorten(string.Join(" ", excerpts), 750)
            : rtl ? "ما لقيت هالتفصيل في بيانات المنتج المنشورة. تقدر تفتح صفحة المنتج من البطاقة."
                : "I couldn’t confirm that detail from the information published for this product. You can open its listing below.";
        return new TinyBotReply(message, [product.Id]);
    }

    private static string Availability(TinyBotCard product, bool rtl) => product.Availability switch
    {
        "outofstock" => rtl ? "هذا المنتج غير متوفر حاليًا." : "This product is out of stock.",
        "backorder" => rtl ? "هذا المنتج متاح بالطلب المؤجل." : "This product can be placed on backorder.",
        "preorder" => rtl ? "هذا المنتج متاح للطلب المسبق." : "This product is available for pre-order.",
        _ => rtl ? "هذا المنتج متاح." : "This product is available."
    };

    private static string Format(decimal value) => value.ToString("0.###", CultureInfo.InvariantCulture);

    private static string Shorten(string value, int length) =>
        string.IsNullOrEmpty(value) ? string.Empty : value[..Math.Min(value.Length, length)];
}
