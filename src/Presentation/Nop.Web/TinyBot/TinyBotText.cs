using Nop.Services.Localization;

namespace Nop.Web.TinyBot;

public static class TinyBotText
{
    private static readonly (string Key, string En, string Ar)[] Entries =
    [
        ("Title", "Tiny AI Designer", "مصمم تيني الذكي"),
        ("Subtitle", "Your miniature shopping assistant", "مساعدك للتسوق في عالم المنمنمات"),
        ("Open", "Open Tiny Bot", "افتح تيني بوت"),
        ("Close", "Close chat", "إغلاق المحادثة"),
        ("Minimize", "Minimize chat", "تصغير المحادثة"),
        ("Welcome", "Hello! I’m Tiny Bot. How can I help you explore Tiny World?", "مرحبًا! أنا تيني بوت. كيف أساعدك في استكشاف تيني وورلد؟"),
        ("Placeholder", "Type your message…", "اكتب رسالتك…"),
        ("Send", "Send message", "إرسال الرسالة"),
        ("Privacy", "Please avoid sharing personal or payment details.", "يرجى تجنب مشاركة بيانات شخصية أو معلومات الدفع."),
        ("Room", "Help me design a miniature room.", "ساعدني في تصميم غرفة مصغرة."),
        ("Budget", "Find products under 10 JOD.", "ابحث عن منتجات بأقل من 10 دنانير."),
        ("Furniture", "Explore Mini Furniture.", "استكشف الأثاث المصغر."),
        ("Food", "Discover Mini Food.", "اكتشف الطعام المصغر."),
        ("WelcomeHint", "Hi! Need help finding a miniature? Ask Tiny Bot.", "أهلًا! تحتاج مساعدة في اختيار منمنمة؟ اسأل تيني بوت."),
        ("Dismiss", "Dismiss welcome", "إغلاق الترحيب"),
        ("AddCart", "Add to cart", "أضف للسلة"),
        ("AddWishlist", "Add to wishlist", "أضف للمفضلة"),
        ("SignIn", "Sign in", "تسجيل الدخول"),
        ("Register", "Create account", "إنشاء حساب"),
        ("Checkout", "Checkout", "إتمام الطلب"),
        ("CartPage", "Open cart", "افتح السلة"),
        ("WishlistPage", "Open wishlist", "افتح المفضلة"),
        ("Account", "My account", "حسابي"),
        ("Continue", "Continue on store", "تابع في المتجر"),
        ("AddedCart", "Added to your cart.", "تمت الإضافة إلى السلة."),
        ("AddedWishlist", "Added to your wishlist.", "تمت الإضافة إلى المفضلة."),
        ("ActionFailed", "The store could not complete that action. Open the product to check its options.", "تعذر إكمال الإجراء. افتح المنتج للتحقق من خياراته."),
        ("ActionUncertain", "I couldn’t confirm the result. Check your cart or wishlist before trying again.", "لم أتمكن من تأكيد النتيجة. تحقق من السلة أو المفضلة قبل المحاولة مجددًا."),
        ("ActionsStopped", "I stopped before processing the remaining products.", "توقفت قبل معالجة بقية المنتجات."),
        ("AiSuggestion", "AI suggestion", "اقتراح بالذكاء الاصطناعي"),
        ("StoreSuggestion", "Store suggestion", "اقتراح من المتجر"),
        ("LoginNeeded", "Please sign in or create an account to continue.", "سجّل الدخول أو أنشئ حسابًا للمتابعة."),
        ("Unavailable", "The assistant is unavailable right now. Please try again later.", "المساعد غير متاح حاليًا. يرجى المحاولة لاحقًا."),
        ("Quota", "The assistant has reached its request limit. Please try again later.", "وصل المساعد إلى حد الطلبات. يرجى المحاولة لاحقًا."),
        ("NotConfigured", "The assistant is not configured yet.", "لم يتم إعداد المساعد بعد."),
        ("Private", "Please remove personal or payment details and try again.", "يرجى إزالة البيانات الشخصية أو معلومات الدفع والمحاولة مجددًا."),
        ("Available", "Available", "متاح"),
        ("OutOfStock", "Out of stock", "غير متوفر"),
        ("Backorder", "Backorder", "متاح بالطلب المؤجل"),
        ("Preorder", "Pre-order", "طلب مسبق"),
        ("Thinking", "Looking through the collection…", "جارٍ البحث في المجموعة…")
    ];

    public static Dictionary<string, string> Defaults(bool rtl) =>
        Entries.ToDictionary(e => e.Key, e => rtl ? e.Ar : e.En);

    public static async Task<Dictionary<string, string>> GetAsync(ILocalizationService localization, int languageId, bool rtl)
    {
        var result = new Dictionary<string, string>();
        foreach (var (key, en, ar) in Entries)
            result[key] = await localization.GetResourceAsync("TinyWorld.TinyBot." + key, languageId, false, rtl ? ar : en);
        return result;
    }
}
