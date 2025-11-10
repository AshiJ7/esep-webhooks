using System.Text;
using Amazon.Lambda.Core;
using Newtonsoft.Json;

// Assembly attribute to enable the Lambda function's JSON input to be converted into a .NET class.
[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace EsepWebhook;

public class Function
{
    /// <summary>
    /// Lambda function that receives a GitHub webhook payload when an issue is created,
    /// extracts the issue URL, and posts it to a Slack channel via the webhook URL stored
    /// in the environment variable SLACK_URL.
    /// </summary>
    /// <param name="input">Webhook JSON payload from GitHub</param>
    /// <param name="context">Lambda execution context for logging</param>
    /// <returns>Slack API response text</returns>
    public string FunctionHandler(object input, ILambdaContext context)
    {
        context.Logger.LogInformation($"FunctionHandler received: {input}");

        try
        {
            dynamic json = JsonConvert.DeserializeObject<dynamic>(input.ToString());

            string issueUrl = json.issue.html_url;
            context.Logger.LogInformation($"Extracted issue URL: {issueUrl}");

            string payload = $"{{\"text\":\"Issue Created: {issueUrl}\"}}";

            //slack webhook URL from environment variable
            string slackUrl = Environment.GetEnvironmentVariable("SLACK_URL");
            if (string.IsNullOrEmpty(slackUrl))
            {
                context.Logger.LogInformation("Missing SLACK_URL environment variable.");
                return "Missing Slack webhook URL.";
            }

            //post request to Slack webhook
            using var client = new HttpClient();
            var webRequest = new HttpRequestMessage(HttpMethod.Post, slackUrl)
            {
                Content = new StringContent(payload, Encoding.UTF8, "application/json")
            };

            var response = client.Send(webRequest);
            using var reader = new StreamReader(response.Content.ReadAsStream());

            string result = reader.ReadToEnd();
            context.Logger.LogInformation($"Slack response: {result}");

            return result;
        }
        catch (Exception ex)
        {
            context.Logger.LogInformation($"Error: {ex.Message}");
            return $"Error posting to Slack: {ex.Message}";
        }
    }
}