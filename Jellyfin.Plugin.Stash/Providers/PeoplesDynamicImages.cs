#if !__EMBY__
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.Entities;
using Stash.Helpers;

namespace Stash.Providers
{
    public class PeoplesDynamicImages : IDynamicImageProvider
    {
        public string Name => Plugin.Instance.Name;

        public bool Supports(BaseItem item) => item is Person && PeoplesImages.DownloadWithAPIKeyHeader;

        public IEnumerable<ImageType> GetSupportedImages(BaseItem item)
            => new List<ImageType>
            {
                ImageType.Primary,
            };

        public async Task<DynamicImageResponse> GetImage(BaseItem item, ImageType type, CancellationToken cancellationToken)
        {
            var result = new DynamicImageResponse { HasImage = false };

            if (item == null || !item.ProviderIds.TryGetValue(Plugin.Instance.Name, out var curID))
            {
                return result;
            }

            try
            {
                var images = await StashAPI.PerformerImages(curID, cancellationToken).ConfigureAwait(false);
                var url = images.FirstOrDefault()?.Url;
                if (string.IsNullOrEmpty(url))
                {
                    return result;
                }

                using var response = await UGetImageResponse.SendAsync(url, cancellationToken).ConfigureAwait(false);
                var mimeType = response.Content.Headers.ContentType?.MediaType;

                if (!response.IsSuccessStatusCode || mimeType == null || !mimeType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
                {
                    Logger.Error($"GetImage error: \"{url}\" returned {(int)response.StatusCode} {mimeType}");
                    return result;
                }

                var stream = new MemoryStream();
                await response.Content.CopyToAsync(stream, cancellationToken).ConfigureAwait(false);
                stream.Position = 0;

                result.HasImage = true;
                result.Stream = stream;
                result.SetFormatFromMimeType(mimeType);
            }
            catch (Exception e)
            {
                Logger.Error($"GetImage error: \"{e}\"");
            }

            return result;
        }
    }
}
#endif
