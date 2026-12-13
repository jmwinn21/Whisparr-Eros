using System;
using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Blocklisting;
using NzbDrone.Core.Download;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Blocklisting
{
    [TestFixture]
    public class BlocklistServiceFixture : CoreTest<BlocklistService>
    {
        private DownloadFailedEvent _event;

        [SetUp]
        public void Setup()
        {
            _event = new DownloadFailedEvent
            {
                MovieId = 69,
                Quality = new QualityModel(),
                SourceTitle = "series.title.s01e01",
                DownloadClient = "SabnzbdClient",
                DownloadId = "Sabnzbd_nzo_2dfh73k"
            };

            _event.Data.Add("publishedDate", DateTime.UtcNow.ToString("s") + "Z");
            _event.Data.Add("size", "1000");
            _event.Data.Add("indexer", "nzbs.org");
            _event.Data.Add("protocol", "1");
            _event.Data.Add("message", "Marked as failed");
        }

        [Test]
        public void should_add_to_repository()
        {
            Subject.Handle(_event);

            Mocker.GetMock<IBlocklistRepository>()
                .Verify(v => v.Insert(It.Is<Blocklist>(b => b.MovieId == _event.MovieId)), Times.Once());
        }

        [Test]
        public void should_add_to_repository_missing_size_and_protocol()
        {
            Subject.Handle(_event);

            _event.Data.Remove("size");
            _event.Data.Remove("protocol");

            Mocker.GetMock<IBlocklistRepository>()
                .Verify(v => v.Insert(It.Is<Blocklist>(b => b.MovieId == _event.MovieId)), Times.Once());
        }

        [Test]
        public void BlocklistedAnyMovie_should_return_true_when_title_blocklisted_for_any_movie()
        {
            var release = new ReleaseInfo
            {
                Title = "Some.Movie.2020.1080p.WEB-DL",
                DownloadProtocol = DownloadProtocol.Usenet
            };

            Mocker.GetMock<IBlocklistRepository>()
                .Setup(s => s.BlocklistedByTitle(release.Title))
                .Returns(new List<Blocklist> { new Blocklist() });

            Subject.BlocklistedAnyMovie(release).Should().BeTrue();
        }

        [Test]
        public void BlocklistedAnyMovie_should_return_false_when_not_blocklisted()
        {
            var release = new ReleaseInfo
            {
                Title = "Some.Movie.2020.1080p.WEB-DL",
                DownloadProtocol = DownloadProtocol.Usenet
            };

            Mocker.GetMock<IBlocklistRepository>()
                .Setup(s => s.BlocklistedByTitle(release.Title))
                .Returns(new List<Blocklist>());

            Subject.BlocklistedAnyMovie(release).Should().BeFalse();
        }

        [Test]
        public void BlocklistedAnyMovie_should_match_torrent_by_infohash()
        {
            var release = new TorrentInfo
            {
                Title = "Some.Movie.2020.1080p.WEB-DL",
                InfoHash = "ABC123",
                DownloadProtocol = DownloadProtocol.Torrent
            };

            Mocker.GetMock<IBlocklistRepository>()
                .Setup(s => s.BlocklistedByTorrentInfoHash(release.InfoHash))
                .Returns(new List<Blocklist> { new Blocklist() });

            Subject.BlocklistedAnyMovie(release).Should().BeTrue();
        }

        [Test]
        public void BlocklistedAnyMovie_should_fall_back_to_title_when_torrent_has_no_infohash()
        {
            var release = new TorrentInfo
            {
                Title = "Some.Movie.2020.1080p.WEB-DL",
                DownloadProtocol = DownloadProtocol.Torrent
            };

            Mocker.GetMock<IBlocklistRepository>()
                .Setup(s => s.BlocklistedByTitle(release.Title))
                .Returns(new List<Blocklist> { new Blocklist() });

            Subject.BlocklistedAnyMovie(release).Should().BeTrue();
        }
    }
}
