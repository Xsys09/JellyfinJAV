#pragma warning disable SA1600

namespace Tests
{
    using System;
    using System.Net;
    using System.Net.Http;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using JellyfinJav.Api;
    using NUnit.Framework;

    public class FlareSolverrClientTest
    {
        private sealed class StubHandler : HttpMessageHandler
        {
            private readonly Func<HttpRequestMessage, HttpResponseMessage> respond;

            public StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) => this.respond = respond;

            public Uri? LastRequestUri { get; private set; }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                this.LastRequestUri = request.RequestUri;
                return Task.FromResult(this.respond(request));
            }
        }

        [Test]
        public void BuildRequestJson_UsesRequestGetAndEscapesUrl()
        {
            const string url = "https://r18.dev/videos/vod/movies/detail/-/dvd_id=NKKD-119/json?a=1&b=\"x\"";

            var json = FlareSolverrClient.BuildRequestJson(url);

            using var doc = JsonDocument.Parse(json);
            Assert.Multiple(() =>
            {
                Assert.That(doc.RootElement.GetProperty("cmd").GetString(), Is.EqualTo("request.get"));
                Assert.That(doc.RootElement.GetProperty("url").GetString(), Is.EqualTo(url));
                Assert.That(doc.RootElement.GetProperty("maxTimeout").GetInt32(), Is.EqualTo(60000));
            });
        }

        [Test]
        public void ParseResponse_ReturnsSolutionResponse()
        {
            const string json = "{\"status\":\"ok\",\"solution\":{\"response\":\"{\\\"content_id\\\":\\\"nkkd00119\\\"}\"}}";

            Assert.That(FlareSolverrClient.ParseResponse(json), Is.EqualTo("{\"content_id\":\"nkkd00119\"}"));
        }

        [Test]
        public void ParseResponse_ReturnsNullOnErrorStatus()
        {
            const string json = "{\"status\":\"error\",\"message\":\"Challenge not solved\"}";

            Assert.That(FlareSolverrClient.ParseResponse(json), Is.Null);
        }

        [Test]
        public void ParseResponse_ReturnsNullOnMalformedJson()
        {
            Assert.That(FlareSolverrClient.ParseResponse("<html>Just a moment...</html>"), Is.Null);
        }

        [Test]
        public void ParseResponse_ReturnsNullOnNonStringStatus()
        {
            Assert.That(FlareSolverrClient.ParseResponse("{\"status\":1,\"solution\":{\"response\":\"body\"}}"), Is.Null);
        }

        [Test]
        public void ParseResponse_ReturnsNullOnNonStringResponse()
        {
            Assert.That(FlareSolverrClient.ParseResponse("{\"status\":\"ok\",\"solution\":{\"response\":123}}"), Is.Null);
        }

        [Test]
        public async Task GetAsync_PostsToV1AndReturnsBody()
        {
            var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"status\":\"ok\",\"solution\":{\"response\":\"body\"}}"),
            });
            using var client = new HttpClient(handler);

            var result = await FlareSolverrClient.GetAsync("https://r18.dev/x", null, CancellationToken.None, "http://flare.test:8191/", client);

            Assert.Multiple(() =>
            {
                Assert.That(result, Is.EqualTo("body"));
                Assert.That(handler.LastRequestUri, Is.EqualTo(new Uri("http://flare.test:8191/v1")));
            });
        }

        [Test]
        public async Task GetAsync_NotConfigured_ReturnsNull()
        {
            using var client = new HttpClient(new StubHandler(_ => throw new AssertionException("must not send")));

            var result = await FlareSolverrClient.GetAsync("https://r18.dev/x", null, CancellationToken.None, null, client);

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GetAsync_MalformedBaseUrl_ReturnsNullWithoutThrowing()
        {
            using var client = new HttpClient(new StubHandler(_ => throw new AssertionException("must not send")));

            var result = await FlareSolverrClient.GetAsync("https://r18.dev/x", null, CancellationToken.None, "localhost:8191", client);

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GetAsync_FlareSolverrUnavailable_ReturnsNullWithoutThrowing()
        {
            using var client = new HttpClient(new StubHandler(_ => throw new HttpRequestException("connection refused")));

            var result = await FlareSolverrClient.GetAsync("https://r18.dev/x", null, CancellationToken.None, "http://flare.test:8191", client);

            Assert.That(result, Is.Null);
        }
    }
}
