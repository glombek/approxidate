using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;

namespace Umbraco.Community.ApproxiDate.Localization;

/// <summary>Makes formatted dates use Umbraco's language files, in templates as well as the Delivery API.</summary>
public sealed class CircaTranslationsComposer : IComposer
{
    /// <inheritdoc />
    public void Compose(IUmbracoBuilder builder) =>
        builder.AddNotificationHandler<UmbracoApplicationStartingNotification, UseCircaTranslations>();

    private sealed class UseCircaTranslations(ILocalizedTextService localizedTextService)
        : INotificationHandler<UmbracoApplicationStartingNotification>
    {
        public void Handle(UmbracoApplicationStartingNotification notification) =>
            PartialFormatOptions.FindApproximateFormat = new CircaTranslations(localizedTextService).Find;
    }
}
