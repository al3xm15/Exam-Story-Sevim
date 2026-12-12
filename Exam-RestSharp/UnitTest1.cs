using Exam_RestSharp.DTO;
using RestSharp;
using RestSharp.Authenticators;
using System.Text.Json;

namespace Exam_RestSharp
{
    public class Tests
    {
        private const string BaseUrl = "http://144.91.123.158:100";

        private const string UserName = "sevimtest";

        private const string Password = "Sevim1234";

        private static RestClient client = null;

        private static string? StoryId { get; set; }

        [OneTimeSetUp]
        public async Task Authenticate()
        {
            var loginClient = new RestClient(BaseUrl);
            var loginRequest = new RestRequest("/api/User/Authentication", Method.Post);
            loginRequest.AddJsonBody(new
            {
                userName = UserName,
                password = Password,
            });
            RestResponse loginResponse = await loginClient.ExecuteAsync(loginRequest);

            Assert.That(loginResponse.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.OK), "Authentication failed");
            Assert.That(loginResponse.Content, Is.Not.Null.And.Not.Empty, "Authentication response is null or empty");

            using JsonDocument document = JsonDocument.Parse(loginResponse.Content);
            string token = document.RootElement.GetProperty("accessToken").GetString();

            Assert.That(token, Is.Not.Null.And.Not.Empty, "Access token is null or empty");

            client = new RestClient(new RestClientOptions
            {
                BaseUrl = new Uri(BaseUrl),
                Authenticator = new JwtAuthenticator(token)
            });
        }
        [OneTimeTearDown]
        public void DisposeClient()
        {
            client?.Dispose();
        }

        [Test, Order(1)]
        public async Task CreateStorySpoiler_WithRequiredFields_ShouldSucceed()
        {
            var request = new RestRequest("/api/Story/Create", Method.Post);
            request.AddJsonBody(new StoryDTO
            {
                Title = "Test story",
                Description = "Story created",
                Url = null
            });

            RestResponse<ApiResponseDTO> response = await client.ExecuteAsync<ApiResponseDTO>(request);

            Assert.That(response.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.Created));
            Assert.That(response.Content, Is.Not.Null.And.Not.Empty);

            ApiResponseDTO? apiResponse = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content!);

            Assert.That(apiResponse, Is.Not.Null);
            Assert.That(apiResponse!.StoryId, Is.Not.Null.And.Not.Empty);
            Assert.That(apiResponse.Msg, Is.EqualTo("Successfully created!"));

            StoryId = apiResponse.StoryId;
        }

        [Test, Order(2)]
        public async Task EditStorySpoiler_ShouldReturnOk()
        {
            Assert.That(StoryId, Is.Not.Null.And.Not.Empty, "StoryId from create test is missing");

            var request = new RestRequest($"/api/Story/Edit/{StoryId}", Method.Put);
            request.AddJsonBody(new StoryDTO
            {
                Title = "Edited test story",
                Description = "Story edited",
                Url = null
            });

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.OK));
            Assert.That(response.Content, Is.Not.Null.And.Not.Empty);

            ApiResponseDTO? apiResponse = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content!);

            Assert.That(apiResponse, Is.Not.Null);
            Assert.That(apiResponse!.Msg, Is.EqualTo("Successfully edited"));
        }

        [Test, Order(3)]
        public async Task GetAllStorySpoilers_ShouldReturnNonEmptyArray()
        {
            var request = new RestRequest("/api/Story/All", Method.Get);

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.OK));
            Assert.That(response.Content, Is.Not.Null.And.Not.Empty);

            List<StoryDTO>? stories = JsonSerializer.Deserialize<List<StoryDTO>>(response.Content!);

            Assert.That(stories, Is.Not.Null.And.Not.Empty);
        }
        [Test, Order(4)]
        public async Task DeleteStorySpoiler_ShouldReturnOk()
        {
            Assert.That(StoryId, Is.Not.Null.And.Not.Empty, "StoryId from create test is missing");

            var request = new RestRequest($"/api/Story/Delete/{StoryId}", Method.Delete);

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.OK));
            Assert.That(response.Content, Is.Not.Null.And.Not.Empty);
            ApiResponseDTO? apiResponse = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content!);

            Assert.That(apiResponse, Is.Not.Null);

            Assert.That(apiResponse!.Msg, Is.EqualTo("Deleted successfully!"));
        }

        [Test, Order(5)]
        public async Task CreateStorySpoiler_WithoutRequiredFields_ShouldReturnBadRequest()
        {
            var request = new RestRequest("/api/Story/Create", Method.Post);

            request.AddJsonBody(new
            {
                Title = "",
                Description = "",
                Url = (string?)null
            });

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode,
                Is.EqualTo(System.Net.HttpStatusCode.BadRequest));
        }

        [Test, Order(6)]
        public async Task EditNonExistingStorySpoiler_ShouldReturnNotFound()
        {
            string nonExistingStoryId = "999999999";

            var request = new RestRequest($"/api/Story/Edit/{nonExistingStoryId}", Method.Put);

            request.AddJsonBody(new StoryDTO
            {
                Title = "Non-existing story",
                Description = "Trying to edit a story that does not exist",
                Url = null
            });

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode,
                Is.EqualTo(System.Net.HttpStatusCode.NotFound));

            Assert.That(response.Content, Is.Not.Null.And.Not.Empty);

            ApiResponseDTO? apiResponse =
                JsonSerializer.Deserialize<ApiResponseDTO>(response.Content!);

            Assert.That(apiResponse, Is.Not.Null);

            Assert.That(apiResponse!.Msg, Does.Contain("No spoilers"));
        }

        [Test, Order(7)]
        public async Task DeleteNonExistingStorySpoiler_ShouldReturnBadRequest()
        {
            string nonExistingStoryId = "999999999";

            var request = new RestRequest($"/api/Story/Delete/{nonExistingStoryId}", Method.Delete);

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode,
                Is.EqualTo(System.Net.HttpStatusCode.BadRequest));

            Assert.That(response.Content, Is.Not.Null.And.Not.Empty);

            ApiResponseDTO? apiResponse =
                JsonSerializer.Deserialize<ApiResponseDTO>(response.Content!);

            Assert.That(apiResponse, Is.Not.Null);

            Assert.That(apiResponse!.Msg,
                Is.EqualTo("Unable to delete this story spoiler!"));
        }

    }
}
