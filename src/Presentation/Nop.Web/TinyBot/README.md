# Tiny Bot local setup

Tiny Bot uses the Gemini Developer API from the server. Enter the key in nopCommerce Admin, Configuration → Settings → Catalog → Artificial Intelligence → Gemini API key. Tiny Bot reads `ArtificialIntelligenceSettings.GeminiApiKey` through the existing settings service and creates the request with `GeminiHttpClientHelper`. There is no separate Tiny Bot key setting. Keep the Google project on the Free tier if that is your intended usage.

The existing admin settings page can display its saved value to an administrator. The storefront widget and chat response do not include the key. Tiny Bot uses its own Gemini model and does not change the global AI provider or enable other AI features.

Run Nop.Web and open `https://localhost:59579/tiny-bot/preview`. The preview is independent of the storefront launcher. Test English and Arabic, a budget query, category queries, and product links. The development-only `tiny-bot/preview/catalog?maxJod=10` route displays the current guest catalog selection for comparison.

After real responses have been verified, Tiny Bot is shown by default on the Bloom storefront when the Gemini key is configured. The Bloom layout skips the Asyntai launcher while Tiny Bot is enabled. Asyntai remains installed with its saved settings. To return to Asyntai, set `TinyBot__Enabled` to `false` and restart the application.

Catalog questions, price ranges, budget filters, category links and product actions use the current nopCommerce data. The chat detects Arabic and English per message without changing the storefront language. Product actions use the native cart and wishlist endpoints. Guests are directed to sign in or register before adding to the cart or checking out. Checkout remains in the store.

Design and other open-ended questions can use Gemini. A response marked “AI suggestion” came from Gemini. A design marked “Store suggestion” uses a local fallback. The assistant limits Gemini requests to 12 per minute per process, keeps six prior messages, and caps output at 768 tokens. Up to 24 catalog products and six public topic pages are selected for Gemini, prioritizing matching terms and category variety. Password-protected and access-restricted topics are excluded. The Free tier has provider quotas and Google may use free-tier content to improve its products. Avoid personal and payment information in chat.

The welcome hint appears when visitors arrive at the storefront and stays quiet during navigation between its pages. It can be dismissed without opening the panel.
