using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Blocklisting;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Delay;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.IndexerTests
{
    [TestFixture]
    public class BrowseReleasesServiceFixture : CoreTest<BrowseReleasesService>
    {
        private List<ReleaseInfo> _reports;
        private DelayProfile _delayProfile;

        [SetUp]
        public void Setup()
        {
            _reports = new List<ReleaseInfo>
            {
                GivenRelease("Movie Title 2020 1080p WEB-DL x264-GROUP", DownloadProtocol.Usenet, DateTime.UtcNow.AddDays(-2)),
                GivenRelease("Other Movie 2021 720p WEB-DL x264-GROUP", DownloadProtocol.Torrent, DateTime.UtcNow.AddDays(-1))
            };

            _delayProfile = new DelayProfile { EnableUsenet = true, EnableTorrent = true };

            Mocker.GetMock<IFetchAndParseRss>()
                  .Setup(s => s.Fetch())
                  .ReturnsAsync(() => _reports);

            Mocker.GetMock<IDelayProfileService>()
                  .Setup(s => s.BestForTags(It.IsAny<HashSet<int>>()))
                  .Returns(() => _delayProfile);

            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.Retention)
                  .Returns(0);

            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.MinimumAge)
                  .Returns(0);
        }

        private static ReleaseInfo GivenRelease(string title, DownloadProtocol protocol, DateTime publishDate)
        {
            var release = protocol == DownloadProtocol.Torrent ? new TorrentInfo() : new ReleaseInfo();

            release.Guid = Guid.NewGuid().ToString();
            release.Title = title;
            release.Indexer = "TestIndexer";
            release.IndexerId = 1;
            release.DownloadProtocol = protocol;
            release.PublishDate = publishDate;
            release.Size = 1000000000;

            return release;
        }

        [Test]
        public async Task should_return_decisions_for_all_reports()
        {
            var decisions = await Subject.Fetch();

            decisions.Should().HaveCount(2);
            decisions.Should().OnlyContain(d => d.Approved);
            decisions.Should().OnlyContain(d => d.RemoteMovie.ParsedMovieInfo != null);
            decisions.Should().OnlyContain(d => d.RemoteMovie.Movie == null);
            decisions.Should().OnlyContain(d => d.RemoteMovie.ReleaseSource == ReleaseSourceType.Rss);
        }

        [Test]
        public async Task should_sort_by_publish_date_descending()
        {
            var decisions = await Subject.Fetch();

            decisions.First().RemoteMovie.Release.Title.Should().Be("Other Movie 2021 720p WEB-DL x264-GROUP");
        }

        [Test]
        public async Task should_reject_usenet_release_older_than_retention()
        {
            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.Retention)
                  .Returns(1);

            var decisions = await Subject.Fetch();

            var decision = decisions.Single(d => d.RemoteMovie.Release.DownloadProtocol == DownloadProtocol.Usenet);
            decision.Rejections.Should().Contain(r => r.Reason == DownloadRejectionReason.MaximumAge);
            decision.Rejected.Should().BeTrue();
        }

        [Test]
        public async Task should_temporarily_reject_usenet_release_younger_than_minimum_age()
        {
            _reports[0].PublishDate = DateTime.UtcNow;

            Mocker.GetMock<IConfigService>()
                  .SetupGet(s => s.MinimumAge)
                  .Returns(60);

            var decisions = await Subject.Fetch();

            var decision = decisions.Single(d => d.RemoteMovie.Release.DownloadProtocol == DownloadProtocol.Usenet);
            decision.Rejections.Should().Contain(r => r.Reason == DownloadRejectionReason.MinimumAge && r.Type == RejectionType.Temporary);
            decision.TemporarilyRejected.Should().BeTrue();
        }

        [Test]
        public async Task should_reject_torrent_release_when_torrent_protocol_is_disabled()
        {
            _delayProfile.EnableTorrent = false;

            var decisions = await Subject.Fetch();

            var decision = decisions.Single(d => d.RemoteMovie.Release.DownloadProtocol == DownloadProtocol.Torrent);
            decision.Rejections.Should().Contain(r => r.Reason == DownloadRejectionReason.ProtocolDisabled);
        }

        [Test]
        public async Task should_reject_usenet_release_when_usenet_protocol_is_disabled()
        {
            _delayProfile.EnableUsenet = false;

            var decisions = await Subject.Fetch();

            var decision = decisions.Single(d => d.RemoteMovie.Release.DownloadProtocol == DownloadProtocol.Usenet);
            decision.Rejections.Should().Contain(r => r.Reason == DownloadRejectionReason.ProtocolDisabled);
        }

        [Test]
        public async Task should_reject_blocklisted_release()
        {
            Mocker.GetMock<IBlocklistService>()
                  .Setup(s => s.BlocklistedAnyMovie(It.IsAny<ReleaseInfo>()))
                  .Returns(true);

            var decisions = await Subject.Fetch();

            decisions.Should().OnlyContain(d => d.Rejections.Any(r => r.Reason == DownloadRejectionReason.Blocklisted));
        }

        [Test]
        public async Task should_cache_decisions_between_fetches()
        {
            await Subject.Fetch();
            await Subject.Fetch();

            Mocker.GetMock<IFetchAndParseRss>().Verify(s => s.Fetch(), Times.Once);
        }

        [Test]
        public async Task should_fetch_again_when_force_refresh()
        {
            await Subject.Fetch();
            await Subject.Fetch(true);

            Mocker.GetMock<IFetchAndParseRss>().Verify(s => s.Fetch(), Times.Exactly(2));
        }

        [Test]
        public async Task should_still_return_decision_when_title_cannot_be_parsed()
        {
            _reports = new List<ReleaseInfo>
            {
                GivenRelease("!!!", DownloadProtocol.Usenet, DateTime.UtcNow)
            };

            var decisions = await Subject.Fetch();

            decisions.Should().HaveCount(1);
            decisions.First().RemoteMovie.ParsedMovieInfo.Should().NotBeNull();
            decisions.First().RemoteMovie.ParsedMovieInfo.Quality.Should().NotBeNull();
        }
    }
}
