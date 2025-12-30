using IntegrationGateway.Core.Interfaces;
using IntegrationGateway.Core.Models;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using System.Xml;
using System.Xml.Serialization;

namespace IntegrationGateway.Infrastructure.Services;

public class PayloadTransformer : IPayloadTransformer
{
    private readonly ILogger<PayloadTransformer> _logger;
    private readonly JsonSerializerOptions _jsonOptions;

    public PayloadTransformer(ILogger<PayloadTransformer> logger)
    {
        _logger = logger;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };
    }

    public async Task<string> TransformAsync(object payload, ContentType from, ContentType to, CancellationToken cancellationToken = default)
    {
        try
        {
            if (from == to)
            {
                return payload switch
                {
                    string str => str,
                    _ => JsonSerializer.Serialize(payload, _jsonOptions)
                };
            }

            return (from, to) switch
            {
                (ContentType.Json, ContentType.Xml) => await JsonToXmlAsync(payload),
                (ContentType.Xml, ContentType.Json) => await XmlToJsonAsync(payload.ToString()!),
                (ContentType.Json, ContentType.FormUrlEncoded) => await JsonToFormUrlEncodedAsync(payload),
                (ContentType.FormUrlEncoded, ContentType.Json) => await FormUrlEncodedToJsonAsync(payload.ToString()!),
                _ => throw new NotSupportedException($"Transformation from {from} to {to} is not supported")
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error transforming payload from {From} to {To}", from, to);
            throw;
        }
    }

    public async Task<T?> DeserializeAsync<T>(string content, ContentType contentType, CancellationToken cancellationToken = default)
    {
        try
        {
            return contentType switch
            {
                ContentType.Json => JsonSerializer.Deserialize<T>(content, _jsonOptions),
                ContentType.Xml => DeserializeXml<T>(content),
                _ => throw new NotSupportedException($"Deserialization of {contentType} is not supported")
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deserializing content as {Type} from {ContentType}", typeof(T).Name, contentType);
            throw;
        }
    }

    private async Task<string> JsonToXmlAsync(object payload)
    {
        var json = payload is string str ? str : JsonSerializer.Serialize(payload, _jsonOptions);
        var doc = JsonDocument.Parse(json);
        
        var xmlDoc = new XmlDocument();
        var root = xmlDoc.CreateElement("root");
        xmlDoc.AppendChild(root);
        
        ConvertJsonElementToXml(doc.RootElement, root, xmlDoc);
        
        return await Task.FromResult(xmlDoc.OuterXml);
    }

    private async Task<string> XmlToJsonAsync(string xml)
    {
        var xmlDoc = new XmlDocument();
        xmlDoc.LoadXml(xml);
        
        var jsonObject = ConvertXmlNodeToObject(xmlDoc.DocumentElement!);
        return await Task.FromResult(JsonSerializer.Serialize(jsonObject, _jsonOptions));
    }

    private async Task<string> JsonToFormUrlEncodedAsync(object payload)
    {
        var json = payload is string str ? str : JsonSerializer.Serialize(payload, _jsonOptions);
        var doc = JsonDocument.Parse(json);
        
        var parameters = new List<string>();
        FlattenJsonElement(doc.RootElement, string.Empty, parameters);
        
        return await Task.FromResult(string.Join("&", parameters));
    }

    private async Task<string> FormUrlEncodedToJsonAsync(string formData)
    {
        var parameters = formData.Split('&');
        var jsonObject = new Dictionary<string, object>();
        
        foreach (var param in parameters)
        {
            var parts = param.Split('=', 2);
            if (parts.Length == 2)
            {
                var key = Uri.UnescapeDataString(parts[0]);
                var value = Uri.UnescapeDataString(parts[1]);
                jsonObject[key] = value;
            }
        }
        
        return await Task.FromResult(JsonSerializer.Serialize(jsonObject, _jsonOptions));
    }

    private static void ConvertJsonElementToXml(JsonElement element, XmlNode parent, XmlDocument doc)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var property in element.EnumerateObject())
                {
                    var childElement = doc.CreateElement(property.Name);
                    parent.AppendChild(childElement);
                    ConvertJsonElementToXml(property.Value, childElement, doc);
                }
                break;
            case JsonValueKind.Array:
                foreach (var item in element.EnumerateArray())
                {
                    var itemElement = doc.CreateElement("item");
                    parent.AppendChild(itemElement);
                    ConvertJsonElementToXml(item, itemElement, doc);
                }
                break;
            default:
                parent.InnerText = element.ToString();
                break;
        }
    }

    private static object ConvertXmlNodeToObject(XmlNode node)
    {
        if (node.HasChildNodes && node.ChildNodes.Count == 1 && node.FirstChild!.NodeType == XmlNodeType.Text)
        {
            return node.InnerText;
        }

        var result = new Dictionary<string, object>();
        foreach (XmlNode child in node.ChildNodes)
        {
            if (child.NodeType == XmlNodeType.Element)
            {
                if (result.ContainsKey(child.Name))
                {
                    if (result[child.Name] is not List<object> list)
                    {
                        list = new List<object> { result[child.Name] };
                        result[child.Name] = list;
                    }
                    list.Add(ConvertXmlNodeToObject(child));
                }
                else
                {
                    result[child.Name] = ConvertXmlNodeToObject(child);
                }
            }
        }

        return result;
    }

    private static void FlattenJsonElement(JsonElement element, string prefix, List<string> parameters)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var property in element.EnumerateObject())
                {
                    var key = string.IsNullOrEmpty(prefix) ? property.Name : $"{prefix}.{property.Name}";
                    FlattenJsonElement(property.Value, key, parameters);
                }
                break;
            case JsonValueKind.Array:
                var index = 0;
                foreach (var item in element.EnumerateArray())
                {
                    var key = $"{prefix}[{index}]";
                    FlattenJsonElement(item, key, parameters);
                    index++;
                }
                break;
            default:
                parameters.Add($"{Uri.EscapeDataString(prefix)}={Uri.EscapeDataString(element.ToString())}");
                break;
        }
    }

    private static T? DeserializeXml<T>(string xml)
    {
        var serializer = new XmlSerializer(typeof(T));
        using var reader = new StringReader(xml);
        return (T?)serializer.Deserialize(reader);
    }
}