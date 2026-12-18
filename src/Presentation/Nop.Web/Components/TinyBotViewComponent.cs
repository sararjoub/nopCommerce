using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Services.Localization;
using Nop.Web.TinyBot;

namespace Nop.Web.Components;

public class TinyBotViewComponent(IWorkContext workContext, ILocalizationService localization) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(bool preview = false, bool enabled = false)
    {
        if (!preview && !enabled)
            return Content(string.Empty);

        var language = await workContext.GetWorkingLanguageAsync();
        var text = await TinyBotText.GetAsync(localization, language.Id, language.Rtl);
        return View("~/Views/TinyBot/Widget.cshtml", new TinyBotWidgetModel(language.Rtl, text));
    }
}
