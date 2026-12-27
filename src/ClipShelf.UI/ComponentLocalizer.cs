using Microsoft.Extensions.Localization;
using MudBlazor;

namespace ClipShelf.UI;

internal sealed class ComponentLocalizer : MudLocalizer
{
    public override LocalizedString this[string key]
    {
        get
        {
            var text = key switch
            {
                "MudAlert_Close" or "MudChip_Close" or "MudDialog_Close" or "MudSnackbar_Close" => Texts.Close,
                "MudInput_Clear" => Texts.Clear,
                _ => null,
            };
            return new LocalizedString(key, text ?? key, resourceNotFound: text is null);
        }
    }
}
