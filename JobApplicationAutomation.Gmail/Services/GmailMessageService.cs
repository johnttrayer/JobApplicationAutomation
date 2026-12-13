
using Google.Apis.Auth.OAuth2;
using Google.Apis.Gmail.v1;
using Google.Apis.Gmail.v1.Data;
using Google.Apis.Services;
using JobApplicationAutomation.Gmail.Models;
using System.Text;

namespace JobApplicationAutomation.Gmail.Services;

public class GmailMessageService : IGmailMessageService
{
    public async Task<IReadOnlyList<GmailMessageInfo>> GetMessagesAsync(
        GoogleCredential credential,
        IEnumerable<string> labelIds,
        int maxResults = 100,
        CancellationToken cancellationToken = default)
    {
        if (maxResults <= 0)
            return new List<GmailMessageInfo>();

        var selectedLabelIds = labelIds
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct()
            .ToList();

        if (selectedLabelIds.Count == 0)
            return new List<GmailMessageInfo>();

        var gmailService = new GmailService(
            new BaseClientService.Initializer
            {
                HttpClientInitializer = credential,
                ApplicationName = "JobApplicationAutomation"
            });

        var messages = new List<GmailMessageInfo>();
        var processedIds = new HashSet<string>();

        foreach (var labelId in selectedLabelIds)
        {
            string? pageToken = null;

            while (messages.Count < maxResults)
            {
                var request = gmailService.Users.Messages.List("me");

                request.LabelIds = new List<string> { labelId };
                request.MaxResults = Math.Min(
                    100,
                    maxResults - messages.Count);

                request.PageToken = pageToken;

                var response = await request.ExecuteAsync(
                    cancellationToken);

                if (response.Messages == null ||
                    response.Messages.Count == 0)
                    break;

                foreach (var messageReference in response.Messages)
                {
                    if (messages.Count >= maxResults)
                        break;

                    if (!processedIds.Add(messageReference.Id))
                        continue;

                    var message = await gmailService.Users.Messages
                        .Get("me", messageReference.Id)
                        .ExecuteAsync(cancellationToken);

                    messages.Add(MapMessage(message));
                }

                pageToken = response.NextPageToken;

                if (string.IsNullOrEmpty(pageToken))
                    break;
            }

            if (messages.Count >= maxResults)
                break;
        }

        return messages;
    }

    private static GmailMessageInfo MapMessage(Message message)
    {
        var result = new GmailMessageInfo
        {
            Id = message.Id ?? string.Empty,
            ThreadId = message.ThreadId ?? string.Empty,
            Snippet = message.Snippet ?? string.Empty,
            LabelIds = message.LabelIds?.ToList()
                ?? new List<string>()
        };

        if (message.Payload?.Headers != null)
        {
            result.Subject = GetHeader(message, "Subject");
            result.From = GetHeader(message, "From");
            result.To = GetHeader(message, "To");

            var dateHeader = GetHeader(message, "Date");

            if (DateTimeOffset.TryParse(
                dateHeader, out var parsedDate))
            {
                result.Date = parsedDate.UtcDateTime;
            }
        }

        result.Body = ExtractBody(message.Payload);

        return result;
    }

    private static string GetHeader(Message message, string name)
    {
        return message.Payload?.Headers?
            .FirstOrDefault(header =>
                string.Equals(
                    header.Name,
                    name,
                    StringComparison.OrdinalIgnoreCase))
            ?.Value ?? string.Empty;
    }

    private static string ExtractBody(MessagePart? part)
    {
        if (part == null)
            return string.Empty;

        if (part.MimeType == "text/plain" &&
            !string.IsNullOrEmpty(part.Body?.Data))
        {
            return DecodeBase64Url(part.Body.Data);
        }

        if (part.Parts != null)
        {
            foreach (var childPart in part.Parts)
            {
                var body = ExtractBody(childPart);

                if (!string.IsNullOrWhiteSpace(body))
                    return body;
            }
        }

        if (!string.IsNullOrEmpty(part.Body?.Data))
            return DecodeBase64Url(part.Body.Data);

        return string.Empty;
    }

    private static string DecodeBase64Url(string data)
    {
        var base64 = data
            .Replace('-', '+')
            .Replace('_', '/');

        switch (base64.Length % 4)
        {
            case 2:
                base64 += "==";
                break;
            case 3:
                base64 += "=";
                break;
        }

        var bytes = Convert.FromBase64String(base64);

        return Encoding.UTF8.GetString(bytes);
    }
}
