#pragma warning disable SA1600

namespace Tests
{
    using System;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using JellyfinJav.Api;
    using NUnit.Framework;

    public class R18ClientFetchTest
    {
        private sealed class StubHandler : HttpMessageHandler
        {
            private readonly Func<HttpRequestMessage, HttpResponseMessage> respond;

            public StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) => this.respond = respond;

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
                => Task.FromResult(this.respond(request));
        }

        [Test]
        public async Task GetStringAsync_CloudflareChallenge_ReturnsNull()
        {
            using var client = new HttpClient(new StubHandler(_ =>
            {
                var response = new HttpResponseMessage(HttpStatusCode.Forbidden)
                {
                    Content = new StringContent("<html>Just a moment...</html>"),
                };
                response.Headers.Add("CF-Mitigated", "challenge");
                return response;
            }));

            var result = await R18Client.GetStringAsync("https://r18.dev/x/json", client, null, CancellationToken.None);

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GetStringAsync_FlareSolverrConfigured_RoutesThroughFlareSolverr()
        {
            var handler = new StubHandler(request =>
            {
                Assert.That(request.RequestUri, Is.EqualTo(new Uri("http://flare.test:8191/v1")));
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("{\"status\":\"ok\",\"solution\":{\"response\":\"solved-body\"}}"),
                };
            });
            using var client = new HttpClient(handler);

            var result = await R18Client.GetStringAsync("https://r18.dev/x/json", client, null, CancellationToken.None, "http://flare.test:8191");

            Assert.That(result, Is.EqualTo("solved-body"));
        }

        [Test]
        public async Task GetStringAsync_Success_ReturnsBody()
        {
            using var client = new HttpClient(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"content_id\":\"x\"}"),
            }));

            var result = await R18Client.GetStringAsync("https://r18.dev/x/json", client, null, CancellationToken.None);

            Assert.That(result, Is.EqualTo("{\"content_id\":\"x\"}"));
        }
    }
}
