#pragma warning disable SA1600

namespace Tests
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using JellyfinJav.Api;
    using NUnit.Framework;

    public class JavdatabaseClientTest
    {
        private const string MovieHtml = """
            <html>
            <head><meta property="og:image" content="https://example.test/fallback.jpg" /></head>
            <body>
            <div id="poster-container"><img src="https://example.test/cover.jpg" /></div>
            <p class="mb-1"><b>Title: </b>Dash Cam Cheating 6</p>
            <p class="mb-1"><b>DVD ID: </b>NKKD-119</p>
            <p class="mb-1"><b>Release Date: </b>2019-03-06</p>
            <p class="mb-1"><b>Studio: </b><span><a href="/studios/jet-eizo/" rel="tag">JET Eizo</a></span></p>
            <p class="mb-1"><b>Genre(s): </b><span><a href="/genres/big-asses/" rel="tag">Big Asses</a></span> <span><a href="/genres/cheating-wife/" rel="tag">Cheating Wife</a></span></p>
            <p class="mb-1"><b>Idol(s)/Actress(es): </b><span><a href="/idols/aika-yumeno/">Aika Yumeno</a></span></p>
            </body>
            </html>
            """;

        [TestCase("NKKD-119", "NKKD-119")]
        [TestCase("nkkd119", "NKKD-119")]
        [TestCase("abp200.mkv", "ABP-200")]
        [TestCase("some text SSIS-064 more text", "SSIS-064")]
        [TestCase("T28-123", "T28-123")]
        [TestCase("FC2-PPV-123", "FC2-PPV-123")]
        [TestCase("x264.abp200.mkv", "ABP-200")]
        public void NormalizeCode_ExtractsCode(string input, string expected)
        {
            Assert.That(JavdatabaseClient.NormalizeCode(input), Is.EqualTo(expected));
        }

        [Test]
        public void ParseDetail_ReadsEveryField()
        {
            var video = JavdatabaseClient.ParseDetail(MovieHtml, "NKKD-119");

            Assert.That(video, Is.Not.Null);
            var value = video!.Value;
            Assert.Multiple(() =>
            {
                Assert.That(value.Id, Is.EqualTo("NKKD-119"));
                Assert.That(value.Code, Is.EqualTo("NKKD-119"));
                Assert.That(value.Title, Is.EqualTo("Dash Cam Cheating 6"));
                Assert.That(value.Studio, Is.EqualTo("JET Eizo"));
                Assert.That(value.Genres, Is.EqualTo(new[] { "Big Asses", "Cheating Wife" }));
                Assert.That(value.Actresses, Is.EqualTo(new[] { "Aika Yumeno" }));
                Assert.That(value.Cover, Is.EqualTo("https://example.test/cover.jpg"));
                Assert.That(value.ReleaseDate, Is.EqualTo(new DateTime(2019, 3, 6)));
            });
        }

        [Test]
        public void ParseDetail_MissingOptionalFields_ReturnsPartialVideo()
        {
            const string html = "<html><body><p class=\"mb-1\"><b>Title: </b>Only A Title</p></body></html>";

            var video = JavdatabaseClient.ParseDetail(html, "ZZZZ-999");

            Assert.That(video, Is.Not.Null);
            Assert.Multiple(() =>
            {
                Assert.That(video!.Value.Title, Is.EqualTo("Only A Title"));
                Assert.That(video.Value.Code, Is.EqualTo("ZZZZ-999"));
                Assert.That(video.Value.Studio, Is.Null);
                Assert.That(video.Value.Actresses, Is.Empty);
                Assert.That(video.Value.ReleaseDate, Is.Null);
            });
        }

        [Test]
        public void ParseDetail_UsesOgImageWhenPosterMissing()
        {
            const string html = "<html><head><meta property=\"og:image\" content=\"https://example.test/og.jpg\" /></head><body><p class=\"mb-1\"><b>Title: </b>Only A Title</p></body></html>";

            var video = JavdatabaseClient.ParseDetail(html, "ABP-200");

            Assert.That(video!.Value.Cover, Is.EqualTo("https://example.test/og.jpg"));
        }

        [Test]
        public void ParseDetail_NoTitle_ReturnsNull()
        {
            Assert.That(JavdatabaseClient.ParseDetail("<html><body>Not found</body></html>", "ZZZZ-999"), Is.Null);
        }

        [Test]
        [Explicit("Hits javdatabase.com")]
        public async Task LoadVideo_Live()
        {
            var video = await JavdatabaseClient.LoadVideo("NKKD-119", CancellationToken.None);

            Assert.That(video, Is.Not.Null);
            Assert.That(video!.Value.Code, Is.EqualTo("NKKD-119"));
        }
    }
}
