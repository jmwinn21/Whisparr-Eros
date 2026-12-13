using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NLog;
using NzbDrone.Common.Cache;
using NzbDrone.Core.Blocklisting;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Delay;

namespace NzbDrone.Core.Indexers
{
    public interface IBrowseReleases
    {
        Task<List<DownloadDecision>> Fetch(bool forceRefresh = false);
    }

    /// <summary>
    /// Fetches the recent RSS feed from every enabled indexer and parses each
    /// release without matching it against the library. Only lightweight,
    /// movie-independent checks (retention, minimum age, protocol, blocklist)
    /// are evaluated so the result can drive a "browse all releases" view.
    /// </summary>
    public class BrowseReleasesService : IBrowseReleases
    {
        private const string CACHE_KEY = "all";

        private readonly IFetchAndParseRss _rssFetcherAndParser;
        private readonly IConfigService _configService;
        private readonly IDelayProfileService _delayProfileService;
        private readonly IBlocklistService _blocklistService;
        private readonly ICached<List<DownloadDecision>> _cache;
        private readonly Logger _logger;

        public BrowseReleasesService(IFetchAndParseRss rssFetcherAndParser,
                                     IConfigService configService,
                                     IDelayProfileService delayProfileService,
                                     IBlocklistService blocklistService,
                                     ICacheManager cacheManager,
                                     Logger logger)
        {
            _rssFetcherAndParser = rssFetcherAndParser;
            _configService = configService;
            _delayProfileService = delayProfileService;
            _blocklistService = blocklistService;
            _cache = cacheManager.GetCache<List<DownloadDecision>>(GetType());
            _logger = logger;
        }

        public async Task<List<DownloadDecision>> Fetch(bool forceRefresh = false)
        {
            if (!forceRefresh)
            {
                var cached = _cache.Find(CACHE_KEY);

                if (cached != null)
                {
                    return cached;
                }
            }

            var reports = await _rssFetcherAndParser.Fetch();
            var delayProfile = _delayProfileService.BestForTags(new HashSet<int>());

            var decisions = reports.Select(report => GetDecision(report, delayProfile))
                                   .OrderByDescending(d => d.RemoteMovie.Release.PublishDate)
                                   .ToList();

            _cache.Set(CACHE_KEY, decisions, TimeSpan.FromMinutes(5));

            return decisions;
        }

        private DownloadDecision GetDecision(ReleaseInfo report, DelayProfile delayProfile)
        {
            ParsedMovieInfo parsedMovieInfo;

            try
            {
                parsedMovieInfo = Parser.Parser.ParseMovieTitle(report.Title);
            }
            catch (Exception e)
            {
                _logger.Debug(e, "Unable to parse release title '{0}'", report.Title);
                parsedMovieInfo = null;
            }

            parsedMovieInfo ??= new ParsedMovieInfo
            {
                Languages = LanguageParser.ParseLanguages(report.Title),
                Quality = QualityParser.ParseQuality(report.Title)
            };

            var remoteMovie = new RemoteMovie
            {
                Release = report,
                ParsedMovieInfo = parsedMovieInfo,
                Languages = parsedMovieInfo.Languages ?? new List<Language>(),
                ReleaseSource = ReleaseSourceType.Rss
            };

            return new DownloadDecision(remoteMovie, GetRejections(report, delayProfile).ToArray());
        }

        private IEnumerable<DownloadRejection> GetRejections(ReleaseInfo report, DelayProfile delayProfile)
        {
            if (report.DownloadProtocol == DownloadProtocol.Usenet)
            {
                var retention = _configService.Retention;

                if (retention > 0 && report.Age > retention)
                {
                    yield return new DownloadRejection(DownloadRejectionReason.MaximumAge, "Older than configured retention");
                }

                var minimumAge = _configService.MinimumAge;

                if (minimumAge > 0 && report.AgeMinutes < minimumAge)
                {
                    yield return new DownloadRejection(DownloadRejectionReason.MinimumAge,
                        string.Format("Only {0} minutes old, minimum age is {1} minutes", Math.Round(report.AgeMinutes, 1), minimumAge),
                        RejectionType.Temporary);
                }

                if (!delayProfile.EnableUsenet)
                {
                    yield return new DownloadRejection(DownloadRejectionReason.ProtocolDisabled, "Usenet is not enabled for this movie");
                }
            }

            if (report.DownloadProtocol == DownloadProtocol.Torrent && !delayProfile.EnableTorrent)
            {
                yield return new DownloadRejection(DownloadRejectionReason.ProtocolDisabled, "Torrent is not enabled for this movie");
            }

            if (_blocklistService.BlocklistedAnyMovie(report))
            {
                yield return new DownloadRejection(DownloadRejectionReason.Blocklisted, "Release is blocklisted");
            }
        }
    }
}
