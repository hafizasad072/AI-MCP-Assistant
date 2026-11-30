
using ModelContextProtocol.Server;
using System.ComponentModel;
using System.Globalization;

namespace McpServer.Tools;

[McpServerToolType]
public static class DateTimeTools
{
    private static readonly Dictionary<string, string> TimeZones =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["Lahore"] = "Asia/Karachi",
            ["Pakistan"] = "Asia/Karachi",
            ["London"] = "Europe/London",
            ["New York"] = "America/New_York",
            ["Dubai"] = "Asia/Dubai",
            ["Tokyo"] = "Asia/Tokyo",
            ["Sydney"] = "Australia/Sydney",
            ["Singapore"] = "Asia/Singapore"
        };

    [McpServerTool]
    [Description("Gets the current local date and time of the computer running this MCP server, including its time zone.")]
    public static string GetCurrentDateTime()
    {
        var now = DateTimeOffset.Now;

        return $"""
            Current Date: {now.ToString("dddd, dd MMMM yyyy", CultureInfo.InvariantCulture)}
            Current Time: {now.ToString("HH:mm:ss", CultureInfo.InvariantCulture)}
            Time Zone: {TimeZoneInfo.Local.Id}
            UTC Offset: {now:zzz}
            """;
    }

    [McpServerTool]
    [Description("Gets the current UTC date and time.")]
    public static string GetCurrentUtcDateTime()
    {
        return DateTimeOffset.UtcNow.ToString(
            "dddd, dd MMMM yyyy HH:mm:ss 'UTC'",
            CultureInfo.InvariantCulture);
    }

    [McpServerTool]
    [Description("Gets the current date and time for a location. Supported locations include Lahore, Pakistan, London, New York, Dubai, Tokyo, Sydney and Singapore.")]
    public static string GetTimeInLocation(
        [Description("City name, such as Lahore, London, New York or Dubai.")]
        string location)
    {
        if (!TimeZones.TryGetValue(location, out var timeZoneId))
        {
            return $"Location '{location}' is not supported. " +
                   "Use GetAvailableTimeZones to see supported locations.";
        }

        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);

        var localTime = TimeZoneInfo.ConvertTime(
            DateTimeOffset.UtcNow,
            timeZone);

        return $"""
            Location: {location}
            Date: {localTime.ToString("dddd, dd MMMM yyyy", CultureInfo.InvariantCulture)}
            Time: {localTime.ToString("HH:mm:ss", CultureInfo.InvariantCulture)}
            Time Zone: {timeZone.Id}
            UTC Offset: {localTime:zzz}
            """;
    }

    [McpServerTool]
    [Description("Lists the locations supported by the GetTimeInLocation tool.")]
    public static string GetAvailableTimeZones()
    {
        return string.Join(
            Environment.NewLine,
            TimeZones.Keys.OrderBy(x => x));
    }
}
