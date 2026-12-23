using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;

namespace Umbraco.Community.ApproxiDate.Localization;

/// <summary>Makes formatted dates and ages use Umbraco's language files, in templates as well as the Delivery API.</summary>
public sealed class PackageTranslationsComposer : IComposer
{
    /// <inheritdoc />
    public void Compose(IUmbracoBuilder builder) =>
        builder.AddNotificationHandler<UmbracoApplicationStartingNotification, UseTranslations>();

    private sealed class UseTranslations(ILocalizedTextService localizedTextService)
        : INotificationHandler<UmbracoApplicationStartingNotification>
    {
        public void Handle(UmbracoApplicationStartingNotification notification)
        {
            var translations = new PackageTranslations(localizedTextService);
            PartialFormatOptions.FindApproximateFormat = translations.FindCircaFormat;
            AgeFormatOptions.FindFormat = translations.FindAgeFormat;
        }
    }
}
